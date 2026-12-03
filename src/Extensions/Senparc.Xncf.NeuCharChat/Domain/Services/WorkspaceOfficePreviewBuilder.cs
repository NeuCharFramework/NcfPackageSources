/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WorkspaceOfficePreviewBuilder.cs
    File description: Safe server-side Office preview rendering

    Created by: Senparc - 20261202

    Modified by: Senparc - 20261203
    Change description: v1.0.1-preview.3 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.2-preview.4 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using System;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.NeuCharChat.Domain.Services;

/// <summary>
/// Builds a read-only HTML representation of supported Open XML documents.
/// The renderer uses the repository's bounded text extractor and emits escaped
/// text only; it does not execute document content or embed external resources.
/// </summary>
public sealed class WorkspaceOfficePreviewBuilder
{
    public const int MaxSourceBytes = 16 * 1024 * 1024;
    public const int MaxHtmlBytes = 4 * 1024 * 1024;

    private readonly WorkspaceDocumentReader _reader;

    /// <summary>
    /// Initializes the Office preview builder.
    /// </summary>
    /// <param name="reader">The bounded local document reader.</param>
    public WorkspaceOfficePreviewBuilder(WorkspaceDocumentReader reader)
    {
        _reader = reader;
    }

    /// <summary>
    /// Determines whether the path is a supported Open XML Office document.
    /// </summary>
    /// <param name="path">The workspace-relative path.</param>
    /// <returns><see langword="true"/> for DOCX, XLSX, or PPTX.</returns>
    public static bool IsSupported(string path)
    {
        var extension = System.IO.Path.GetExtension(path ?? string.Empty);
        return extension.Equals(".docx", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".xlsx", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".pptx", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Parses an Office Open XML payload and renders its extracted sections as
    /// escaped, read-only HTML.
    /// </summary>
    /// <param name="bytes">The complete document payload.</param>
    /// <param name="path">The source workspace-relative path.</param>
    /// <param name="cancellationToken">Token used to cancel parsing.</param>
    /// <returns>Safe preview HTML and the extraction notice.</returns>
    public async Task<WorkspaceOfficePreview> BuildAsync(
        byte[] bytes,
        string path,
        CancellationToken cancellationToken = default)
    {
        if (bytes == null || bytes.Length == 0)
        {
            throw new InvalidOperationException("Office 文件内容为空。");
        }

        if (bytes.Length > MaxSourceBytes)
        {
            throw new InvalidOperationException("Office 文件超过 16 MB 预览限制，请下载或使用 Workspace/Python 分批处理。");
        }

        var document = await _reader.ParseAsync(
            bytes,
            System.IO.Path.GetExtension(path),
            cancellationToken).ConfigureAwait(false);
        var extension = System.IO.Path.GetExtension(path);
        var html = extension.Equals(".docx", StringComparison.OrdinalIgnoreCase)
            ? DocxHtmlPreviewRenderer.Render(bytes, path)
            : BuildHtml(path, document);
        if (Encoding.UTF8.GetByteCount(html) > MaxHtmlBytes)
        {
            throw new InvalidOperationException("Office 预览内容超过 4 MB，请缩小文档后重试。");
        }

        return new WorkspaceOfficePreview(html, document.Notice, document.Sections.Count);
    }

    private static string BuildHtml(string path, WorkspaceDocument document)
    {
        var builder = new StringBuilder();
        builder.Append("<!doctype html><html><head><meta charset=\"utf-8\"><style>");
        builder.Append("body{font:14px/1.6 -apple-system,BlinkMacSystemFont,\"Segoe UI\",sans-serif;color:#1f2937;background:#fff;margin:24px;}");
        builder.Append("h1{font-size:20px;margin:0 0 8px;}h2{font-size:16px;margin:24px 0 8px;border-bottom:1px solid #e5e7eb;padding-bottom:6px;}");
        builder.Append(".notice{color:#6b7280;background:#f3f4f6;border-left:3px solid #9ca3af;padding:8px 12px;margin:0 0 18px;}");
        builder.Append("pre{white-space:pre-wrap;word-break:break-word;background:#f9fafb;border:1px solid #e5e7eb;padding:12px;border-radius:4px;}");
        builder.Append("table{border-collapse:collapse;width:100%;margin:8px 0 16px;}td{border:1px solid #d1d5db;padding:6px;vertical-align:top;}td small{display:block;color:#6b7280;font-size:11px;}");
        builder.Append("</style></head><body>");
        builder.Append("<h1>").Append(WebUtility.HtmlEncode(System.IO.Path.GetFileName(path))).Append("</h1>");
        builder.Append("<div class=\"notice\">").Append(WebUtility.HtmlEncode(document.Notice)).Append("</div>");

        var extension = System.IO.Path.GetExtension(path);
        var isSpreadsheet = extension.Equals(".xlsx", StringComparison.OrdinalIgnoreCase);
        for (var index = 0; index < document.Sections.Count; index++)
        {
            var section = document.Sections[index];
            builder.Append("<section><h2>")
                .Append(WebUtility.HtmlEncode(section.Title))
                .Append("</h2>");

            if (isSpreadsheet)
            {
                AppendSpreadsheetSection(builder, section.Text);
            }
            else
            {
                builder.Append("<pre>")
                    .Append(WebUtility.HtmlEncode(section.Text))
                    .Append("</pre>");
            }

            builder.Append("</section>");
        }

        builder.Append("</body></html>");
        return builder.ToString();
    }

    private static void AppendSpreadsheetSection(StringBuilder builder, string text)
    {
        var rows = (text ?? string.Empty)
            .Split('\n')
            .Where(row => !string.IsNullOrWhiteSpace(row))
            .ToArray();
        if (rows.Length == 0)
        {
            builder.Append("<p>此工作表没有可预览的文字内容。</p>");
            return;
        }

        builder.Append("<table><tbody>");
        foreach (var row in rows)
        {
            builder.Append("<tr>");
            foreach (var cell in row.Split('\t'))
            {
                var separator = cell.IndexOf('=');
                var address = separator > 0 ? cell[..separator] : string.Empty;
                var value = separator > 0 ? cell[(separator + 1)..] : cell;
                builder.Append("<td>");
                if (address.Length > 0)
                {
                    builder.Append("<small>")
                        .Append(WebUtility.HtmlEncode(address))
                        .Append("</small>");
                }

                builder.Append(WebUtility.HtmlEncode(value))
                    .Append("</td>");
            }

            builder.Append("</tr>");
        }

        builder.Append("</tbody></table>");
    }
}

public sealed record WorkspaceOfficePreview(
    string Html,
    string Notice,
    int SectionCount);

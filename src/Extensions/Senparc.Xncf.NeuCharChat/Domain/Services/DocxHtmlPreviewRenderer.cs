/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: DocxHtmlPreviewRenderer.cs
    File description: Bounded DOCX Open XML to HTML preview renderer

    Created by: Senparc - 20261202

    Modified by: Senparc - 20261203
    Change description: v1.0.1-preview.3 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.2-preview.4 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace Senparc.Xncf.NeuCharChat.Domain.Services;

/// <summary>
/// Renders common WordprocessingML structures into safe, read-only HTML.
/// This is intentionally a preview renderer rather than a complete Word layout engine.
/// </summary>
internal static class DocxHtmlPreviewRenderer
{
    private static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    private static readonly XNamespace A = "http://schemas.openxmlformats.org/drawingml/2006/main";
    private static readonly XNamespace WP = "http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing";
    private static readonly XNamespace R = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

    private const long MaxImageBytes = 4L * 1024 * 1024;

    public static string Render(byte[] bytes, string displayName)
    {
        using var archive = OpenArchive(bytes);
        var documentEntry = archive.GetEntry("word/document.xml")
            ?? throw new InvalidDataException("DOCX 缺少 word/document.xml。");
        var document = LoadXml(documentEntry);
        var relationships = ReadRelationships(archive);
        var builder = new StringBuilder();
        builder.Append("<style>");
        builder.Append(".docx-preview{font:14px/1.7 -apple-system,BlinkMacSystemFont,\"Segoe UI\",sans-serif;color:#1f2937;background:#fff;padding:24px;}");
        builder.Append(".docx-preview h1,.docx-preview h2,.docx-preview h3,.docx-preview h4,.docx-preview h5,.docx-preview h6{margin:16px 0 8px;}");
        builder.Append(".docx-preview p{min-height:1.7em;margin:0 0 8px;white-space:pre-wrap;}");
        builder.Append(".docx-preview table{border-collapse:collapse;width:100%;margin:12px 0;}");
        builder.Append(".docx-preview td{border:1px solid #d1d5db;padding:6px;vertical-align:top;}");
        builder.Append(".docx-preview td p{margin:0;}");
        builder.Append(".docx-preview img{display:block;max-width:100%;height:auto;margin:8px 0;}");
        builder.Append(".docx-preview-notice{color:#6b7280;background:#f3f4f6;border-left:3px solid #9ca3af;padding:8px 12px;margin-bottom:18px;}");
        builder.Append(".docx-list-prefix{display:inline-block;min-width:1.5em;}");
        builder.Append(".docx-page-break{display:block;border-top:1px dashed #d1d5db;margin:18px 0;}");
        builder.Append("</style><article class=\"docx-preview\"><h1>")
            .Append(WebUtility.HtmlEncode(Path.GetFileName(displayName ?? string.Empty)))
            .Append("</h1>");
        builder.Append("<div class=\"docx-preview-notice\">仅渲染常见 Word 内容；复杂版式、浮动对象、页眉页脚、目录和修订记录可能与 Word 不同。</div>");

        var body = document.Root?.Descendants(W + "body").FirstOrDefault();
        if (body == null)
        {
            throw new InvalidDataException("DOCX 缺少正文。");
        }

        foreach (var element in body.Elements())
        {
            if (element.Name == W + "p")
            {
                RenderParagraph(builder, element, archive, relationships);
            }
            else if (element.Name == W + "tbl")
            {
                RenderTable(builder, element, archive, relationships);
            }
        }

        builder.Append("</article>");
        return builder.ToString();
    }

    private static void RenderParagraph(
        StringBuilder builder,
        XElement paragraph,
        ZipArchive archive,
        IReadOnlyDictionary<string, string> relationships)
    {
        var properties = paragraph.Element(W + "pPr");
        var styleId = properties?.Element(W + "pStyle")?.Attribute(W + "val")?.Value ?? string.Empty;
        var headingLevel = GetHeadingLevel(styleId);
        var tag = headingLevel > 0 ? $"h{headingLevel}" : "p";
        var style = BuildParagraphStyle(properties);
        var listPrefix = BuildListPrefix(properties);

        builder.Append('<').Append(tag);
        if (style.Length > 0)
        {
            builder.Append(" style=\"").Append(WebUtility.HtmlEncode(style)).Append('"');
        }

        builder.Append('>');
        if (listPrefix.Length > 0)
        {
            builder.Append("<span class=\"docx-list-prefix\">")
                .Append(WebUtility.HtmlEncode(listPrefix))
                .Append("</span>");
        }

        foreach (var child in paragraph.Elements())
        {
            if (child.Name == W + "r")
            {
                RenderRun(builder, child, archive, relationships);
            }
            else if (child.Name == W + "hyperlink")
            {
                foreach (var run in child.Elements(W + "r"))
                {
                    RenderRun(builder, run, archive, relationships);
                }
            }
        }

        builder.Append("</").Append(tag).Append('>');
    }

    private static void RenderRun(
        StringBuilder builder,
        XElement run,
        ZipArchive archive,
        IReadOnlyDictionary<string, string> relationships)
    {
        var properties = run.Element(W + "rPr");
        var style = BuildRunStyle(properties);
        var bold = IsEnabled(properties?.Element(W + "b"));
        var italic = IsEnabled(properties?.Element(W + "i"));
        var underline = properties?.Element(W + "u")?.Attribute(W + "val")?.Value;
        var strike = IsEnabled(properties?.Element(W + "strike"));
        var openTags = new List<string>();

        if (bold) openTags.Add("<strong>");
        if (italic) openTags.Add("<em>");
        if (!string.IsNullOrWhiteSpace(underline) && !underline.Equals("none", StringComparison.OrdinalIgnoreCase))
            openTags.Add("<u>");
        if (strike) openTags.Add("<s>");
        if (style.Length > 0) openTags.Insert(0, $"<span style=\"{WebUtility.HtmlEncode(style)}\">");
        foreach (var tag in openTags) builder.Append(tag);

        foreach (var child in run.Elements())
        {
            if (child.Name == W + "t")
            {
                builder.Append(WebUtility.HtmlEncode(child.Value));
            }
            else if (child.Name == W + "tab")
            {
                builder.Append("&#9;");
            }
            else if (child.Name == W + "br" || child.Name == W + "cr")
            {
                var type = child.Attribute(W + "type")?.Value;
                if (string.Equals(type, "page", StringComparison.OrdinalIgnoreCase))
                {
                    builder.Append("<span class=\"docx-page-break\"></span>");
                }
                else
                {
                    builder.Append("<br>");
                }
            }
            else if (child.Name == W + "drawing")
            {
                RenderImage(builder, child, archive, relationships);
            }
        }

        for (var index = openTags.Count - 1; index >= 0; index--)
        {
            builder.Append(openTags[index] switch
            {
                "<strong>" => "</strong>",
                "<em>" => "</em>",
                "<u>" => "</u>",
                "<s>" => "</s>",
                _ => "</span>"
            });
        }
    }

    private static void RenderTable(
        StringBuilder builder,
        XElement table,
        ZipArchive archive,
        IReadOnlyDictionary<string, string> relationships)
    {
        builder.Append("<table class=\"docx-table\"><tbody>");
        foreach (var row in table.Elements(W + "tr"))
        {
            builder.Append("<tr>");
            foreach (var cell in row.Elements(W + "tc"))
            {
                var cellProperties = cell.Element(W + "tcPr");
                var span = ParsePositiveInt(cellProperties?.Element(W + "gridSpan")?.Attribute(W + "val")?.Value);
                builder.Append("<td");
                if (span > 1)
                {
                    builder.Append(" colspan=\"").Append(span).Append('"');
                }

                builder.Append('>');
                foreach (var child in cell.Elements())
                {
                    if (child.Name == W + "p")
                    {
                        RenderParagraph(builder, child, archive, relationships);
                    }
                    else if (child.Name == W + "tbl")
                    {
                        RenderTable(builder, child, archive, relationships);
                    }
                }

                builder.Append("</td>");
            }

            builder.Append("</tr>");
        }

        builder.Append("</tbody></table>");
    }

    private static void RenderImage(
        StringBuilder builder,
        XElement drawing,
        ZipArchive archive,
        IReadOnlyDictionary<string, string> relationships)
    {
        var embed = drawing.Descendants(A + "blip")
            .Attributes(R + "embed")
            .Select(attribute => attribute.Value)
            .FirstOrDefault();
        if (string.IsNullOrWhiteSpace(embed) || !relationships.TryGetValue(embed, out var target))
        {
            return;
        }

        var entry = archive.GetEntry(target);
        if (entry == null || entry.Length <= 0 || entry.Length > MaxImageBytes)
        {
            return;
        }

        using var stream = entry.Open();
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        var contentType = GetImageContentType(Path.GetExtension(target));
        if (contentType == null)
        {
            return;
        }

        var extent = drawing.Descendants(WP + "extent").FirstOrDefault();
        var width = ParseEmuPixels(extent?.Attribute("cx")?.Value);
        var height = ParseEmuPixels(extent?.Attribute("cy")?.Value);
        var style = new StringBuilder();
        if (width > 0) style.Append("max-width:").Append(width).Append("px;");
        if (height > 0) style.Append("max-height:").Append(height).Append("px;");

        builder.Append("<img alt=\"Word 文档图片\" src=\"data:")
            .Append(contentType)
            .Append(";base64,")
            .Append(Convert.ToBase64String(memory.ToArray()))
            .Append('"');
        if (style.Length > 0)
        {
            builder.Append(" style=\"").Append(style).Append('"');
        }

        builder.Append('>');
    }

    private static string BuildParagraphStyle(XElement properties)
    {
        if (properties == null) return string.Empty;
        var styles = new List<string>();
        var alignment = properties.Element(W + "jc")?.Attribute(W + "val")?.Value;
        var cssAlignment = alignment switch
        {
            "center" => "center",
            "right" => "right",
            "both" or "distribute" => "justify",
            _ => null
        };
        if (cssAlignment != null) styles.Add($"text-align:{cssAlignment}");

        var indentation = properties.Element(W + "ind");
        AddTwipsStyle(styles, indentation?.Attribute(W + "left")?.Value, "margin-left");
        AddTwipsStyle(styles, indentation?.Attribute(W + "right")?.Value, "margin-right");
        AddTwipsStyle(styles, indentation?.Attribute(W + "firstLine")?.Value, "text-indent");
        AddTwipsStyle(styles, properties.Element(W + "spacing")?.Attribute(W + "before")?.Value, "margin-top");
        AddTwipsStyle(styles, properties.Element(W + "spacing")?.Attribute(W + "after")?.Value, "margin-bottom");
        return string.Join(';', styles);
    }

    private static string BuildRunStyle(XElement properties)
    {
        if (properties == null) return string.Empty;
        var styles = new List<string>();
        var color = properties.Element(W + "color")?.Attribute(W + "val")?.Value;
        if (!string.IsNullOrWhiteSpace(color) && !color.Equals("auto", StringComparison.OrdinalIgnoreCase)
            && color.Length == 6 && color.All(Uri.IsHexDigit))
        {
            styles.Add($"color:#{color}");
        }

        var size = ParsePositiveInt(properties.Element(W + "sz")?.Attribute(W + "val")?.Value);
        if (size > 0) styles.Add($"font-size:{size / 2d:0.##}pt");
        return string.Join(';', styles);
    }

    private static string BuildListPrefix(XElement properties)
    {
        var numProperties = properties?.Element(W + "numPr");
        if (numProperties == null) return string.Empty;
        var level = ParsePositiveInt(numProperties.Element(W + "ilvl")?.Attribute(W + "val")?.Value);
        return level > 0 ? "• " : "• ";
    }

    private static int GetHeadingLevel(string styleId)
    {
        if (string.IsNullOrWhiteSpace(styleId)) return 0;
        var digits = new string(styleId.Where(char.IsDigit).ToArray());
        if (!styleId.Contains("Heading", StringComparison.OrdinalIgnoreCase)
            || !int.TryParse(digits, out var level))
        {
            return 0;
        }

        return Math.Clamp(level, 1, 6);
    }

    private static bool IsEnabled(XElement element)
    {
        if (element == null) return false;
        var value = element.Attribute(W + "val")?.Value;
        return !string.Equals(value, "false", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(value, "0", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(value, "off", StringComparison.OrdinalIgnoreCase);
    }

    private static void AddTwipsStyle(List<string> styles, string value, string property)
    {
        if (int.TryParse(value, out var twips) && twips != 0)
        {
            styles.Add($"{property}:{twips / 20d:0.##}pt");
        }
    }

    private static int ParsePositiveInt(string value) =>
        int.TryParse(value, out var result) && result > 0 ? result : 0;

    private static int ParseEmuPixels(string value)
    {
        if (!long.TryParse(value, out var emu) || emu <= 0) return 0;
        return Math.Clamp((int)Math.Round(emu / 9525d), 1, 2000);
    }

    private static string GetImageContentType(string extension) =>
        extension.ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".gif" => "image/gif",
            ".bmp" => "image/bmp",
            ".tif" or ".tiff" => "image/tiff",
            _ => null
        };

    private static Dictionary<string, string> ReadRelationships(
        ZipArchive archive)
    {
        var entry = archive.GetEntry("word/_rels/document.xml.rels");
        if (entry == null) return new Dictionary<string, string>(StringComparer.Ordinal);
        var document = LoadXml(entry);
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var relationship in document.Descendants().Where(element =>
                     element.Name.LocalName == "Relationship"
                     && !string.Equals(element.Attribute("TargetMode")?.Value, "External", StringComparison.OrdinalIgnoreCase)))
        {
            var id = relationship.Attribute("Id")?.Value;
            var target = relationship.Attribute("Target")?.Value;
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(target)) continue;
            var uri = new Uri(new Uri("https://office.invalid/word/document.xml"), target);
            if (uri.Host != "office.invalid" || uri.Scheme != "https") continue;
            result[id] = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/'));
        }

        return result;
    }

    private static ZipArchive OpenArchive(byte[] bytes)
    {
        var stream = new MemoryStream(bytes, writable: false);
        try
        {
            return new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: false);
        }
        catch
        {
            stream.Dispose();
            throw new InvalidDataException("DOCX 文件结构无效或已损坏。");
        }
    }

    private static XDocument LoadXml(ZipArchiveEntry entry)
    {
        using var stream = entry.Open();
        using var reader = XmlReader.Create(stream, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersFromEntities = 0,
            MaxCharactersInDocument = 8 * 1024 * 1024
        });
        return XDocument.Load(reader, LoadOptions.PreserveWhitespace);
    }
}

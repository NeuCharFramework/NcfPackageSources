/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WorkspaceAssetPreviewBuilder.cs
    File description: WorkspaceAssetPreviewBuilder related definitions and implementation

    Created by: Senparc - 20261024

    Modified by: Senparc - 20261103
    Change description: v0.12.15 add comprehensive unit tests for NeuCharChatWorkspaceAssetService functionality

    Modified by: Senparc - 20261119
    Change description: v0.12.29 Localized administration, chat, and workflow surfaces

    Modified by: Senparc - 20261124
    Change description: v0.12.29 Improved NeuCharChat, system log analysis, workflow commands, and workspace asset operations.

    Modified by: Senparc - 20261127
    Change description: v0.12.30 Added StartChatToolTask for admin-driven chat-tool runs with async task monitoring

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 enhance workspace runtime capabilities in NeuCharChat

    Modified by: Senparc - 20261203
    Change description: v1.0.1-preview.3 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.2-preview.4 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Senparc.Xncf.Workspace.Abstractions;

namespace Senparc.Xncf.NeuCharChat.Domain.Services;

public sealed record WorkspaceHtmlPreview(string Html, string[] Warnings);

public sealed class WorkspaceAssetPreviewBuilder
{
    public const int MaxFileBytes = 2 * 1024 * 1024;
    public const int MaxHtmlBytes = 8 * 1024 * 1024;
    public const string ContentSecurityPolicy =
        "sandbox allow-scripts; default-src 'none'; script-src data:; img-src data:; " +
        "style-src 'unsafe-inline' data:; font-src data:; media-src data:; " +
        "base-uri 'none'; form-action 'none'; connect-src 'none'; frame-src 'none'; " +
        "child-src 'none'; object-src 'none'; worker-src 'none'; navigate-to 'none'; " +
        "frame-ancestors 'none';";

    private static readonly Regex CssUrl = new(
        @"url\(\s*(['""]?)([^'""\)]+)\1\s*\)", RegexOptions.IgnoreCase,
        TimeSpan.FromSeconds(1));
    private static readonly Regex CssImport = new(
        @"@import\s+(?:url\(\s*)?(['""]?)([^'""\s\);]+)\1\s*\)?([^;]*);",
        RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));
    private static readonly IReadOnlyDictionary<string, string> AssetTypes =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".css"] = "text/css", [".png"] = "image/png", [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg", [".gif"] = "image/gif", [".webp"] = "image/webp",
            [".svg"] = "image/svg+xml", [".ico"] = "image/x-icon", [".avif"] = "image/avif",
            [".woff"] = "font/woff", [".woff2"] = "font/woff2", [".ttf"] = "font/ttf",
            [".otf"] = "font/otf", [".js"] = "text/javascript", [".mjs"] = "text/javascript",
            [".cjs"] = "text/javascript"
        };

    /// <summary>
    /// Determines whether a path has an extension supported by the preview asset inliner.
    /// </summary>
    /// <param name="path">The workspace-relative asset path.</param>
    /// <returns><see langword="true"/> when the extension is recognized.</returns>
    public static bool IsPreviewAsset(string path) =>
        AssetTypes.ContainsKey(Path.GetExtension(path))
        || new[] { ".bin", ".gltf", ".glb", ".obj", ".stl", ".ply", ".mtl", ".json" }
            .Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Reads an HTML workspace file, inlines allowed local assets, removes navigation/form
    /// capabilities, and applies a restrictive content-security policy for sandbox preview.
    /// </summary>
    /// <param name="storage">The workspace storage implementation.</param>
    /// <param name="workspaceId">The workspace identifier.</param>
    /// <param name="filePath">The relative HTML file path.</param>
    /// <param name="cancellationToken">Token used to cancel reads and rewriting.</param>
    /// <returns>The sanitized HTML and warnings generated during rewriting.</returns>
    /// <exception cref="ArgumentException">Thrown when the path, resource type, or resource scope is invalid.</exception>
    /// <exception cref="InvalidOperationException">Thrown when resource depth, count, or size limits are exceeded.</exception>
    public async Task<WorkspaceHtmlPreview> BuildAsync(
        IWorkspaceStorage storage, string workspaceId, string filePath,
        CancellationToken cancellationToken = default)
    {
        filePath = NormalizePath(filePath);
        if (!new[] { ".html", ".htm" }.Contains(Path.GetExtension(filePath).ToLowerInvariant()))
            throw new ArgumentException("只能在浏览器中预览或分享 HTML 文件。");

        var source = await storage.ReadFileBytesAsync(workspaceId, filePath, MaxFileBytes, cancellationToken);
        var document = new HtmlParser().ParseDocument(Encoding.UTF8.GetString(source.Content));
        var scope = filePath.Contains('/') ? filePath[..(filePath.LastIndexOf('/') + 1)] : "";
        var warnings = new HashSet<string>(StringComparer.Ordinal);
        var cache = new Dictionary<string, string>(StringComparer.Ordinal);
        var reading = new HashSet<string>(StringComparer.Ordinal);
        long totalBytes = source.Content.Length;
        var resourceCount = 0;

        // Resolve local HTML/CSS assets into data URLs while enforcing workspace,
        // recursion, resource-count, and aggregate-size boundaries.
        async Task<string> AssetAsync(string reference, string sourcePath, int depth = 0)
        {
            if (string.IsNullOrWhiteSpace(reference) || reference.StartsWith('#')) return reference;
            if (reference.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                if (reference.Length > MaxFileBytes * 2) throw new InvalidOperationException("内嵌资源过大。");
                return reference;
            }
            var baseUri = new Uri("https://workspace.invalid/"
                + string.Join("/", sourcePath.Split('/').Select(Uri.EscapeDataString)));
            if (!Uri.TryCreate(baseUri, reference, out var resolved)
                || resolved.Scheme != "https" || resolved.Host != "workspace.invalid"
                || !string.IsNullOrEmpty(resolved.UserInfo) || resolved.Port != 443)
            {
                warnings.Add("已阻止外部资源，页面外观可能与原始页面不同。");
                return "";
            }

            var path = NormalizePath(Uri.UnescapeDataString(resolved.AbsolutePath.TrimStart('/')));
            if (!path.StartsWith(scope, StringComparison.Ordinal))
                throw new ArgumentException("静态资源必须位于 HTML 所在目录或其子目录。");
            if (!AssetTypes.TryGetValue(Path.GetExtension(path), out var type))
                throw new ArgumentException("不支持的静态资源类型。");
            if (cache.TryGetValue(path, out var value)) return value;
            if (depth > 8 || !reading.Add(path))
                throw new InvalidOperationException("样式资源循环引用或嵌套过深。");
            if (++resourceCount > 100) throw new InvalidOperationException("预览最多包含 100 个静态资源。");
            try
            {
                var file = await storage.ReadFileBytesAsync(workspaceId, path, MaxFileBytes, cancellationToken);
                totalBytes += file.Content.Length;
                if (totalBytes > MaxHtmlBytes) throw new InvalidOperationException("预览资源总大小超过 8 MB。");
                var bytes = type == "text/css"
                    ? Encoding.UTF8.GetBytes(await RewriteCssAsync(Encoding.UTF8.GetString(file.Content), path, depth + 1))
                    : file.Content;
                value = $"data:{type};base64,{Convert.ToBase64String(bytes)}";
                cache[path] = value;
                return value;
            }
            finally { reading.Remove(path); }
        }

        // Rewrite @import and url(...) references through the same constrained
        // asset resolver so CSS cannot escape the selected workspace directory.
        async Task<string> RewriteCssAsync(string css, string path, int depth = 0)
        {
            foreach (var match in CssImport.Matches(css).Cast<Match>().ToArray())
            {
                var asset = await AssetAsync(match.Groups[2].Value, path, depth);
                css = css.Replace(match.Value, $"@import url(\"{asset}\"){match.Groups[3].Value};", StringComparison.Ordinal);
            }
            foreach (var match in CssUrl.Matches(css).Cast<Match>().ToArray())
            {
                var asset = await AssetAsync(match.Groups[2].Value, path, depth);
                css = css.Replace(match.Value, $"url(\"{asset}\")", StringComparison.Ordinal);
            }
            return css;
        }

        // Keep executable JavaScript inside the sandbox, but remove elements that can create a second document or submit data.
        foreach (var element in document.QuerySelectorAll("iframe, object, embed, form, base, meta[http-equiv], animate, set, foreignObject"))
            element.Remove();
        foreach (var element in document.All.ToArray())
        {
            cancellationToken.ThrowIfCancellationRequested();
            foreach (var attribute in element.Attributes.ToArray())
            {
                if (attribute.Name.StartsWith("on", StringComparison.OrdinalIgnoreCase)
                    || attribute.Name is "srcset" or "srcdoc" or "action" or "formaction" or "ping"
                    || attribute.Name.Contains(':'))
                    element.RemoveAttribute(attribute.Name);
            }
            if (element.LocalName == "script")
            {
                if (!IsExecutableScriptType(element.GetAttribute("type")))
                {
                    element.Remove();
                    continue;
                }

                if (element.HasAttribute("src"))
                {
                    var script = await AssetAsync(element.GetAttribute("src") ?? "", filePath);
                    if (string.IsNullOrEmpty(script))
                    {
                        element.Remove();
                        continue;
                    }

                    element.SetAttribute("src", script);
                    element.TextContent = string.Empty;
                }
                else
                {
                    element.SetAttribute("src", ToDataUri("text/javascript", element.TextContent));
                    element.TextContent = string.Empty;
                }

                continue;
            }
            if (element.LocalName == "a")
            {
                var href = element.GetAttribute("href");
                if (href != null && !href.StartsWith('#')) element.RemoveAttribute("href");
                element.RemoveAttribute("target");
                element.RemoveAttribute("download");
            }
            else if (element.LocalName == "link")
            {
                if (!string.Equals(element.GetAttribute("rel"), "stylesheet", StringComparison.OrdinalIgnoreCase))
                {
                    element.Remove();
                    continue;
                }
                element.SetAttribute("href", await AssetAsync(element.GetAttribute("href") ?? "", filePath));
            }
            if (element.HasAttribute("src"))
                element.SetAttribute("src", await AssetAsync(element.GetAttribute("src"), filePath));
            if (element.HasAttribute("poster"))
                element.SetAttribute("poster", await AssetAsync(element.GetAttribute("poster"), filePath));
            if (element.HasAttribute("style"))
                element.SetAttribute("style", await RewriteCssAsync(element.GetAttribute("style"), filePath));
            if (element.LocalName == "style")
                element.TextContent = await RewriteCssAsync(element.TextContent, filePath);
        }
        var meta = document.CreateElement("meta");
        meta.SetAttribute("http-equiv", "Content-Security-Policy");
        meta.SetAttribute("content", ContentSecurityPolicy
            .Replace("sandbox allow-scripts; ", "", StringComparison.Ordinal)
            .Replace("frame-ancestors 'none';", "", StringComparison.Ordinal));
        document.Head.InsertBefore(meta, document.Head.FirstChild);
        var html = "<!doctype html>" + document.DocumentElement.OuterHtml;
        if (Encoding.UTF8.GetByteCount(html) > MaxHtmlBytes)
            throw new InvalidOperationException("生成的 HTML 快照超过 8 MB。");
        warnings.Add("隔离预览：脚本仅在无同源权限的沙箱中运行，表单、网络请求、外部资源及页面跳转已禁用。");
        return new WorkspaceHtmlPreview(html, warnings.ToArray());
    }

    /// <summary>
    /// Determines whether a script type is an executable JavaScript variant
    /// permitted inside the isolated preview sandbox.
    /// </summary>
    /// <param name="type">The script MIME/type attribute.</param>
    /// <returns><see langword="true"/> for supported JavaScript or module types.</returns>
    private static bool IsExecutableScriptType(string type)
    {
        var normalized = (type ?? string.Empty).Split(';', 2)[0].Trim();
        return normalized.Length == 0
            || normalized.Equals("module", StringComparison.OrdinalIgnoreCase)
            || normalized.Equals("text/javascript", StringComparison.OrdinalIgnoreCase)
            || normalized.Equals("application/javascript", StringComparison.OrdinalIgnoreCase)
            || normalized.Equals("text/ecmascript", StringComparison.OrdinalIgnoreCase)
            || normalized.Equals("application/ecmascript", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Encodes text content as a UTF-8 base64 data URI.
    /// </summary>
    /// <param name="type">The data URI media type.</param>
    /// <param name="content">The content to encode.</param>
    /// <returns>The generated data URI.</returns>
    private static string ToDataUri(string type, string content) =>
        $"data:{type};base64,{Convert.ToBase64String(Encoding.UTF8.GetBytes(content ?? string.Empty))}";

    /// <summary>
    /// Validates a workspace-relative path and rejects rooted paths, separators,
    /// control characters, empty segments, and parent traversal.
    /// </summary>
    /// <param name="path">The path to normalize.</param>
    /// <param name="allowRoot">Whether an empty path represents the workspace root.</param>
    /// <returns>The validated path unchanged.</returns>
    /// <exception cref="ArgumentException">Thrown when the path violates workspace path rules.</exception>
    public static string NormalizePath(string path, bool allowRoot = false)
    {
        if (path == null || path.Contains('\\') || path.StartsWith('/') || path.Contains(':')
            || path.Any(char.IsControl))
            throw new ArgumentException("必须使用 Workspace 内的相对路径。");
        var parts = path.Split('/');
        if (parts.Any(part => part is "." or "..") || parts.Any(part => part.Length == 0) && path.Length > 0)
            throw new ArgumentException("文件路径不允许包含空段或父目录。");
        if (!allowRoot && path.Length == 0) throw new ArgumentException("文件路径不能为空。");
        return path;
    }
}

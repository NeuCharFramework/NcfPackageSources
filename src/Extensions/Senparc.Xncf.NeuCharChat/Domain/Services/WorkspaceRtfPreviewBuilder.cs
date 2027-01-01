/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WorkspaceRtfPreviewBuilder.cs
    File description: Safe read-only RTF preview rendering

    Created by: Senparc - 20261218

    Modified by: Senparc - 20261218
    Change description: v1.2.0-preview.9 Add safe RTF preview rendering for Workspace documents.

    Modified by: Senparc - 20261227
    Change description: v1.2.0-preview.9 Extend Senparc.Xncf.NeuCharChat capabilities and integration behavior.

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Senparc.Xncf.FileManager.Domain.Services;

namespace Senparc.Xncf.NeuCharChat.Domain.Services;

/// <summary>
/// Builds a bounded, read-only HTML representation of RTF files without
/// executing embedded objects, fields, macros, or external resources.
/// </summary>
public sealed class WorkspaceRtfPreviewBuilder
{
    public const int MaxSourceBytes = 16 * 1024 * 1024;
    public const int MaxCharacters = 1_000_000;
    public const int MaxHtmlBytes = 4 * 1024 * 1024;

    private const string Notice =
        "RTF 仅渲染文字和常见字符格式；未执行嵌入对象、宏、外部资源或字段。";

    private static readonly HashSet<string> IgnoredDestinations =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "colortbl", "fonttbl", "filetbl", "stylesheet", "listtable",
            "listoverridetable", "info", "pict", "object", "header",
            "headerl", "headerr", "headerf", "footer", "footerl", "footerr",
            "footerf", "annotation", "atnauthor", "atnid", "atnref",
            "themedata", "datastore", "xmlnstbl", "generator"
        };

    /// <summary>
    /// Determines whether the path identifies an RTF document.
    /// </summary>
    /// <param name="path">The workspace-relative path.</param>
    /// <returns><see langword="true"/> when the extension is <c>.rtf</c>.</returns>
    public static bool IsSupported(string path) =>
        Path.GetExtension(path ?? string.Empty).Equals(".rtf", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Parses RTF into the common document extraction contract used by Chat
    /// attachments and Workspace tools.
    /// </summary>
    /// <param name="bytes">The complete RTF payload.</param>
    /// <param name="cancellationToken">Token used to cancel parsing.</param>
    /// <returns>The extracted RTF text and an explicit safety notice.</returns>
    public static WorkspaceDocument ParseDocument(
        byte[] bytes,
        CancellationToken cancellationToken = default)
    {
        var parsed = Parse(bytes, cancellationToken);
        var text = parsed.PlainText;
        return new WorkspaceDocument(
            new[] { new NcfFileTextSection("RTF 正文", text) },
            Notice);
    }

    /// <summary>
    /// Parses and renders an RTF file as a safe HTML document.
    /// </summary>
    /// <param name="bytes">The complete RTF payload.</param>
    /// <param name="path">The source workspace-relative path.</param>
    /// <param name="cancellationToken">Token used to cancel parsing.</param>
    /// <returns>Safe preview HTML and extracted-text metadata.</returns>
    public Task<WorkspaceRtfPreview> BuildAsync(
        byte[] bytes,
        string path,
        CancellationToken cancellationToken = default)
    {
        var parsed = Parse(bytes, cancellationToken);
        var html = RenderHtml(parsed, path);
        if (Encoding.UTF8.GetByteCount(html) > MaxHtmlBytes)
        {
            throw new InvalidOperationException("RTF 预览内容超过 4 MB，请缩小文档后重试。");
        }

        return Task.FromResult(new WorkspaceRtfPreview(
            html,
            parsed.PlainText,
            Notice,
            parsed.Paragraphs.Count));
    }

    private static ParsedRtf Parse(byte[] bytes, CancellationToken cancellationToken)
    {
        if (bytes == null || bytes.Length == 0)
        {
            throw new InvalidDataException("RTF 文件内容为空。");
        }

        if (bytes.Length > MaxSourceBytes)
        {
            throw new InvalidDataException("RTF 文件超过 16 MB 预览限制，请下载或使用 Workspace/Python 分批处理。");
        }

        var source = Encoding.Latin1.GetString(bytes);
        if (!source.StartsWith("{\\rtf", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException("RTF 文件头无效。");
        }

        return new RtfParser(source, cancellationToken).Parse();
    }

    private static string RenderHtml(ParsedRtf document, string path)
    {
        var builder = new StringBuilder();
        builder.Append("<!doctype html><html><head><meta charset=\"utf-8\"><style>");
        builder.Append("body{font:14px/1.7 -apple-system,BlinkMacSystemFont,\"Segoe UI\",sans-serif;color:#1f2937;background:#fff;margin:24px;}");
        builder.Append("h1{font-size:20px;margin:0 0 8px;} .notice{color:#6b7280;background:#f3f4f6;border-left:3px solid #9ca3af;padding:8px 12px;margin:0 0 18px;}");
        builder.Append(".rtf-content{white-space:pre-wrap;overflow-wrap:anywhere;}p{margin:0 0 12px;min-height:1.7em;}");
        builder.Append("</style></head><body>");
        builder.Append("<h1>")
            .Append(WebUtility.HtmlEncode(Path.GetFileName(path ?? string.Empty)))
            .Append("</h1><div class=\"notice\">")
            .Append(WebUtility.HtmlEncode(Notice))
            .Append("</div><main class=\"rtf-content\">");

        foreach (var paragraph in document.Paragraphs)
        {
            builder.Append("<p>");
            foreach (var run in paragraph)
            {
                AppendRun(builder, run);
            }

            builder.Append("</p>");
        }

        builder.Append("</main></body></html>");
        return builder.ToString();
    }

    private static void AppendRun(StringBuilder builder, RtfRun run)
    {
        var text = WebUtility.HtmlEncode(run.Text).Replace("\t", "&#9;", StringComparison.Ordinal);
        var open = new StringBuilder();
        var close = new StringBuilder();

        if (run.Bold) AddTag(open, close, "strong");
        if (run.Italic) AddTag(open, close, "em");
        if (run.Underline) AddTag(open, close, "u");
        if (run.Strike) AddTag(open, close, "s");
        if (run.Superscript) AddTag(open, close, "sup");
        if (run.Subscript) AddTag(open, close, "sub");
        if (run.FontSizeHalfPoints is > 0 and <= 288)
        {
            open.Append("<span style=\"font-size:")
            .Append((run.FontSizeHalfPoints / 2d).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture))
                .Append("pt\">");
            close.Insert(0, "</span>");
        }

        builder.Append(open).Append(text).Append(close);
    }

    private static void AddTag(StringBuilder open, StringBuilder close, string tag)
    {
        open.Append('<').Append(tag).Append('>');
        close.Insert(0, "</").Append(tag).Append('>');
    }

    private sealed class RtfParser
    {
        private readonly string _source;
        private readonly CancellationToken _cancellationToken;
        private readonly Stack<RtfState> _states = new();
        private readonly List<List<RtfRun>> _paragraphs = new();
        private List<RtfRun> _currentParagraph = new();
        private RtfState _state = new();
        private int _binaryRemaining;
        private bool _rootClosed;
        private int _characterCount;

        public RtfParser(string source, CancellationToken cancellationToken)
        {
            _source = source;
            _cancellationToken = cancellationToken;
        }

        public ParsedRtf Parse()
        {
            for (var index = 0; index < _source.Length && !_rootClosed;)
            {
                if ((index & 0x3ff) == 0) _cancellationToken.ThrowIfCancellationRequested();
                if (_binaryRemaining > 0)
                {
                    _binaryRemaining--;
                    index++;
                    continue;
                }

                var current = _source[index++];
                switch (current)
                {
                    case '{':
                        _states.Push(_state.Clone());
                        break;
                    case '}':
                        if (_states.Count == 0) throw new InvalidDataException("RTF 分组结构无效。");
                        _state = _states.Pop();
                        if (_states.Count == 0) _rootClosed = true;
                        break;
                    case '\\':
                        ParseControl(ref index);
                        break;
                    case '\r':
                    case '\n':
                        break;
                    default:
                        AppendChar(current);
                        break;
                }
            }

            _cancellationToken.ThrowIfCancellationRequested();
            if (!_rootClosed || _states.Count != 0)
            {
                throw new InvalidDataException("RTF 分组未正确结束。");
            }

            if (_currentParagraph.Count > 0 || _paragraphs.Count == 0)
            {
                _paragraphs.Add(_currentParagraph);
            }

            return new ParsedRtf(_paragraphs, string.Join(
                "\n",
                _paragraphs.Select(paragraph => string.Concat(paragraph.Select(run => run.Text)))));
        }

        private void ParseControl(ref int index)
        {
            if (index >= _source.Length) throw new InvalidDataException("RTF 控制符不完整。");
            var symbol = _source[index];
            if (symbol == '\'')
            {
                if (index + 2 >= _source.Length
                    || !TryHex(_source[index + 1], out var high)
                    || !TryHex(_source[index + 2], out var low))
                {
                    throw new InvalidDataException("RTF 十六进制字符无效。");
                }

                index += 3;
                AppendHex((byte)((high << 4) | low));
                return;
            }

            if (!char.IsLetter(symbol))
            {
                index++;
                HandleSymbol(symbol);
                return;
            }

            var start = index;
            while (index < _source.Length && char.IsLetter(_source[index])) index++;
            var name = _source[start..index];
            var sign = 1;
            if (index < _source.Length && _source[index] is '-' or '+')
            {
                if (_source[index] == '-') sign = -1;
                index++;
            }

            var hasParameter = false;
            var parameter = 0;
            var parameterStart = index;
            while (index < _source.Length && char.IsDigit(_source[index]))
            {
                hasParameter = true;
                index++;
            }

            if (hasParameter)
            {
                if (!int.TryParse(_source[parameterStart..index], out parameter))
                    throw new InvalidDataException("RTF 控制参数无效。");
                parameter *= sign;
            }

            if (index < _source.Length && _source[index] == ' ') index++;
            HandleWord(name, hasParameter, parameter);
        }

        private void HandleWord(string name, bool hasParameter, int parameter)
        {
            if (name.Equals("bin", StringComparison.OrdinalIgnoreCase))
            {
                if (parameter < 0 || parameter > _source.Length)
                    throw new InvalidDataException("RTF 二进制块长度无效。");
                _binaryRemaining = parameter;
                return;
            }

            if (IgnoredDestinations.Contains(name))
            {
                _state.Ignored = true;
                return;
            }

            if (_state.IgnoreNextDestination)
            {
                _state.Ignored = true;
                _state.IgnoreNextDestination = false;
                return;
            }

            if (_state.Ignored) return;

            switch (name.ToLowerInvariant())
            {
                case "uc":
                    _state.UnicodeSkip = Math.Clamp(parameter, 0, 16);
                    break;
                case "u":
                    AppendChar((char)(short)parameter);
                    _state.UnicodeFallbackRemaining = _state.UnicodeSkip;
                    break;
                case "par":
                case "line":
                case "page":
                case "sect":
                    BreakParagraph();
                    break;
                case "tab":
                    AppendChar('\t');
                    break;
                case "emdash":
                    AppendChar('\u2014');
                    break;
                case "endash":
                    AppendChar('\u2013');
                    break;
                case "bullet":
                    AppendChar('\u2022');
                    break;
                case "lquote":
                    AppendChar('\u2018');
                    break;
                case "rquote":
                    AppendChar('\u2019');
                    break;
                case "ldblquote":
                    AppendChar('\u201c');
                    break;
                case "rdblquote":
                    AppendChar('\u201d');
                    break;
                case "b":
                    _state.Bold = !hasParameter || parameter != 0;
                    break;
                case "i":
                    _state.Italic = !hasParameter || parameter != 0;
                    break;
                case "ul":
                    _state.Underline = !hasParameter || parameter != 0;
                    break;
                case "ulnone":
                    _state.Underline = false;
                    break;
                case "strike":
                    _state.Strike = !hasParameter || parameter != 0;
                    break;
                case "super":
                    _state.Superscript = true;
                    _state.Subscript = false;
                    break;
                case "sub":
                    _state.Subscript = true;
                    _state.Superscript = false;
                    break;
                case "nosupersub":
                    _state.Superscript = false;
                    _state.Subscript = false;
                    break;
                case "fs":
                    _state.FontSizeHalfPoints = Math.Clamp(parameter, 0, 288);
                    break;
                case "plain":
                    _state.ResetCharacterFormatting();
                    break;
                case "cell":
                    AppendChar('\t');
                    break;
                case "row":
                    BreakParagraph();
                    break;
                case "pard":
                    _state.ResetParagraphFormatting();
                    break;
            }
        }

        private void HandleSymbol(char symbol)
        {
            if (symbol == '*')
            {
                _state.IgnoreNextDestination = true;
                return;
            }

            if (_state.Ignored) return;
            switch (symbol)
            {
                case '\\':
                case '{':
                case '}':
                    AppendChar(symbol);
                    break;
                case '~':
                    AppendChar('\u00a0');
                    break;
                case '_':
                    AppendChar('\u2011');
                    break;
                case '-':
                    AppendChar('\u00ad');
                    break;
                case '|':
                    AppendChar('\u00a6');
                    break;
            }
        }

        private void AppendHex(byte value)
        {
            if (ConsumeUnicodeFallback()) return;
            AppendCharCore(Encoding.Latin1.GetString(new[] { value })[0]);
        }

        private void AppendChar(char value)
        {
            if (_state.Ignored || ConsumeUnicodeFallback()) return;
            if (value is '\0' or '\r' or '\n') return;
            AppendCharCore(value);
        }

        private void AppendCharCore(char value)
        {
            _characterCount++;
            if (_characterCount > MaxCharacters)
                throw new InvalidDataException("RTF 文字超过本地提取限制。");

            var run = new RtfRun(
                value.ToString(),
                _state.Bold,
                _state.Italic,
                _state.Underline,
                _state.Strike,
                _state.Superscript,
                _state.Subscript,
                _state.FontSizeHalfPoints);
            if (_currentParagraph.Count > 0
                && _currentParagraph[^1].HasSameFormatting(run))
            {
                _currentParagraph[^1] = _currentParagraph[^1] with
                {
                    Text = _currentParagraph[^1].Text + value
                };
            }
            else
            {
                _currentParagraph.Add(run);
            }
        }

        private bool ConsumeUnicodeFallback()
        {
            if (_state.UnicodeFallbackRemaining <= 0) return false;
            _state.UnicodeFallbackRemaining--;
            return true;
        }

        private void BreakParagraph()
        {
            if (_state.Ignored) return;
            _paragraphs.Add(_currentParagraph);
            _currentParagraph = new List<RtfRun>();
        }

        private static bool TryHex(char value, out int result)
        {
            result = value switch
            {
                >= '0' and <= '9' => value - '0',
                >= 'a' and <= 'f' => value - 'a' + 10,
                >= 'A' and <= 'F' => value - 'A' + 10,
                _ => -1
            };
            return result >= 0;
        }
    }

    private sealed class RtfState
    {
        public bool Ignored { get; set; }
        public bool IgnoreNextDestination { get; set; }
        public bool Bold { get; set; }
        public bool Italic { get; set; }
        public bool Underline { get; set; }
        public bool Strike { get; set; }
        public bool Superscript { get; set; }
        public bool Subscript { get; set; }
        public int FontSizeHalfPoints { get; set; } = 24;
        public int UnicodeSkip { get; set; } = 1;
        public int UnicodeFallbackRemaining { get; set; }

        public RtfState Clone() => (RtfState)MemberwiseClone();

        public void ResetCharacterFormatting()
        {
            Bold = false;
            Italic = false;
            Underline = false;
            Strike = false;
            Superscript = false;
            Subscript = false;
            FontSizeHalfPoints = 24;
        }

        public void ResetParagraphFormatting() => ResetCharacterFormatting();
    }

    private sealed record RtfRun(
        string Text,
        bool Bold,
        bool Italic,
        bool Underline,
        bool Strike,
        bool Superscript,
        bool Subscript,
        int FontSizeHalfPoints)
    {
        public bool HasSameFormatting(RtfRun other) =>
            Bold == other.Bold
            && Italic == other.Italic
            && Underline == other.Underline
            && Strike == other.Strike
            && Superscript == other.Superscript
            && Subscript == other.Subscript
            && FontSizeHalfPoints == other.FontSizeHalfPoints;
    }

    private sealed record ParsedRtf(
        IReadOnlyList<List<RtfRun>> Paragraphs,
        string PlainText);
}

public sealed record WorkspaceRtfPreview(
    string Html,
    string PlainText,
    string Notice,
    int SectionCount);

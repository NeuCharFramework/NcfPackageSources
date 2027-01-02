/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: SenMapicContentCompressor.cs
    File description: Extracts compact, de-duplicated text for crawl analysis.

    Created by: Senparc - 20270102

----------------------------------------------------------------*/

using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Senparc.Xncf.SenMapic.Domain.Services
{
    public static class SenMapicContentCompressor
    {
        private const int MaxPageCharacters = 12000;
        private static readonly Regex BoilerplateSelector = new(
            @"(^|[-_\s])(nav|navigation|header|footer|menu|sidebar|breadcrumb|cookie|consent|modal|advert|advertisement|social|share|comment|related|recommend|pagination|subscribe|newsletter|toolbar|widget|banner)([-_\s]|$)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex Whitespace = new(@"\s+", RegexOptions.Compiled);
        private static readonly HashSet<string> IgnoredElements = new(StringComparer.OrdinalIgnoreCase)
        {
            "script", "style", "noscript", "template", "svg", "canvas", "iframe", "object", "embed",
            "nav", "header", "footer", "aside", "form", "button", "dialog", "menu"
        };
        private static readonly HashSet<string> BlockElements = new(StringComparer.OrdinalIgnoreCase)
        {
            "address", "article", "blockquote", "div", "dl", "dt", "dd", "fieldset", "figcaption",
            "figure", "h1", "h2", "h3", "h4", "h5", "h6", "li", "main", "ol", "p", "pre",
            "section", "table", "tr", "td", "th", "ul"
        };

        public static string ExtractPageText(string html)
        {
            if (string.IsNullOrWhiteSpace(html))
            {
                return string.Empty;
            }

            var document = new HtmlParser().ParseDocument(html);
            foreach (var element in document.All.ToArray())
            {
                if (ShouldRemove(element))
                {
                    element.Remove();
                }
            }

            var root = document.QuerySelector("main, article, [role='main']") ?? document.Body;
            if (root == null)
            {
                return string.Empty;
            }

            var builder = new StringBuilder();
            AppendText(root, builder);
            return NormalizeText(builder.ToString());
        }

        public static IReadOnlyList<SenMapicAnalysisPage> Compress(
            IEnumerable<SenMapicContentSource> sources,
            string question,
            int maxPages = 30,
            int maxTotalCharacters = 24000)
        {
            var pages = (sources ?? Array.Empty<SenMapicContentSource>())
                .Where(source => source != null && source.StatusCode >= 200 && source.StatusCode < 400)
                .Select(source => new SenMapicAnalysisPage
                {
                    Url = source.Url,
                    Title = NormalizeText(source.Title),
                    Text = ExtractPageText(source.Html),
                    FallbackText = NormalizeText(source.Markdown)
                })
                .Select(page =>
                {
                    if (string.IsNullOrWhiteSpace(page.Text))
                    {
                        page.Text = StripMarkdown(page.FallbackText);
                    }

                    page.Text = RemoveDuplicateLines(page.Text);
                    page.FallbackText = null;
                    return page;
                })
                .Where(page => !string.IsNullOrWhiteSpace(page.Text))
                .ToList();

            if (pages.Count == 0)
            {
                return Array.Empty<SenMapicAnalysisPage>();
            }

            var commonLines = pages
                .SelectMany(page => GetLines(page.Text).Distinct(StringComparer.OrdinalIgnoreCase))
                .GroupBy(line => line, StringComparer.OrdinalIgnoreCase)
                .Where(group => group.Count() >= Math.Max(2, (int)Math.Ceiling(pages.Count * 0.3)))
                .Select(group => group.Key)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var page in pages)
            {
                page.Text = string.Join("\n", GetLines(page.Text)
                    .Where(line => !commonLines.Contains(line)));
            }

            var terms = Regex.Matches(question ?? string.Empty, @"[\p{L}\p{N}]{2,}")
                .Select(match => match.Value)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
            var selectedPages = pages
                .Select((page, index) => new
                {
                    Page = page,
                    Index = index,
                    Score = terms.Sum(term =>
                        (page.Title?.Contains(term, StringComparison.OrdinalIgnoreCase) == true ? 3 : 0)
                        + (page.Text.Contains(term, StringComparison.OrdinalIgnoreCase) ? 1 : 0))
                })
                .OrderByDescending(item => item.Score)
                .ThenBy(item => item.Index)
                .Take(Math.Clamp(maxPages, 1, 100))
                .ToList();

            var result = new List<SenMapicAnalysisPage>(selectedPages.Count);
            var remaining = Math.Clamp(maxTotalCharacters, 1000, 100000);
            foreach (var item in selectedPages)
            {
                if (remaining <= 0)
                {
                    break;
                }

                var page = item.Page;
                var header = $"URL: {page.Url}\nTitle: {page.Title}\n";
                var pageBudget = Math.Min(MaxPageCharacters, remaining - header.Length);
                if (pageBudget <= 0)
                {
                    break;
                }

                page.Text = TruncateAtWordBoundary(page.Text, pageBudget);
                page.CharacterCount = page.Text.Length;
                remaining -= header.Length + page.Text.Length;
                result.Add(page);
            }

            return result;
        }

        private static bool ShouldRemove(IElement element)
        {
            if (IgnoredElements.Contains(element.LocalName))
            {
                return true;
            }

            if (element.HasAttribute("hidden")
                || string.Equals(element.GetAttribute("aria-hidden"), "true", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            var style = element.GetAttribute("style") ?? string.Empty;
            if (Regex.IsMatch(style, @"display\s*:\s*none|visibility\s*:\s*hidden", RegexOptions.IgnoreCase))
            {
                return true;
            }

            var selectors = $"{element.Id} {element.ClassName}";
            return !string.IsNullOrWhiteSpace(selectors) && BoilerplateSelector.IsMatch(selectors);
        }

        private static void AppendText(INode node, StringBuilder builder)
        {
            if (node is IText text)
            {
                builder.Append(text.Data);
                return;
            }

            if (node is not IElement element)
            {
                foreach (var child in node.ChildNodes)
                {
                    AppendText(child, builder);
                }
                return;
            }

            if (string.Equals(element.LocalName, "img", StringComparison.OrdinalIgnoreCase))
            {
                var alt = NormalizeText(element.GetAttribute("alt") ?? element.GetAttribute("title"));
                if (alt.Length is >= 4 and <= 160
                    && !Regex.IsMatch(alt, @"^(image|photo|picture|logo|icon|图片|图标)$", RegexOptions.IgnoreCase))
                {
                    builder.Append(' ').Append(alt).Append(' ');
                }
                return;
            }

            var isBlock = BlockElements.Contains(element.LocalName);
            if (isBlock)
            {
                builder.Append('\n');
            }

            foreach (var child in element.ChildNodes)
            {
                AppendText(child, builder);
            }

            if (isBlock)
            {
                builder.Append('\n');
            }
        }

        private static string NormalizeText(string value)
        {
            var decoded = WebUtility.HtmlDecode(value ?? string.Empty);
            return string.Join("\n", decoded
                .Replace('\u00a0', ' ')
                .Split('\n')
                .Select(line => Whitespace.Replace(line, " ").Trim())
                .Where(line => line.Length > 1));
        }

        private static string RemoveDuplicateLines(string value)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            return string.Join("\n", GetLines(value).Where(seen.Add));
        }

        private static IEnumerable<string> GetLines(string value)
        {
            return (value ?? string.Empty)
                .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(line => line.Length > 1);
        }

        private static string StripMarkdown(string markdown)
        {
            var text = Regex.Replace(markdown ?? string.Empty, @"!\[[^\]]*\]\([^)]*\)", " ");
            text = Regex.Replace(text, @"\[([^\]]+)\]\([^)]*\)", "$1");
            text = Regex.Replace(text, @"[`*_>#|~]", " ");
            return NormalizeText(text);
        }

        private static string TruncateAtWordBoundary(string text, int maximumCharacters)
        {
            if (text.Length <= maximumCharacters)
            {
                return text;
            }

            var cutoff = text.LastIndexOf(' ', maximumCharacters);
            if (cutoff < maximumCharacters / 2)
            {
                cutoff = maximumCharacters;
            }

            return text[..cutoff].TrimEnd() + "…";
        }
    }

    public sealed class SenMapicContentSource
    {
        public string Url { get; init; }
        public string Title { get; init; }
        public string Html { get; init; }
        public string Markdown { get; init; }
        public int StatusCode { get; init; }
    }

    public sealed class SenMapicAnalysisPage
    {
        public string Url { get; init; }
        public string Title { get; init; }
        public string Text { get; set; }
        public int CharacterCount { get; set; }
        public string FallbackText { get; set; }
    }
}

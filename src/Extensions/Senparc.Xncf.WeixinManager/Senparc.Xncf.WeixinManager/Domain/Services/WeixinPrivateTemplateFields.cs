/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinPrivateTemplateFields.cs
    File description: Extracts official-account template placeholder keys and labels.

    Created by: Senparc - 20261231

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    public sealed record WeixinPrivateTemplateField(string Key, string Label);

    /// <summary>Reads {{keyword.DATA}} placeholders from a private template body.</summary>
    public static class WeixinPrivateTemplateFields
    {
        private static readonly Regex Placeholder = new(
            @"\{\{\s*([A-Za-z_][A-Za-z0-9_]*)\.DATA\s*\}\}",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        public static IReadOnlyList<WeixinPrivateTemplateField> Parse(string content)
        {
            var fields = new List<WeixinPrivateTemplateField>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            if (string.IsNullOrWhiteSpace(content))
            {
                return fields;
            }

            var normalized = content.Replace("\r\n", "\n");
            var lastEnd = 0;
            foreach (Match match in Placeholder.Matches(normalized))
            {
                var key = match.Groups[1].Value;
                var prefix = normalized.Substring(lastEnd, match.Index - lastEnd);
                lastEnd = match.Index + match.Length;
                if (!seen.Add(key))
                {
                    continue;
                }

                var label = prefix.Split('\n').Last().Trim().TrimEnd(':', '：').Trim();
                fields.Add(new WeixinPrivateTemplateField(
                    key,
                    string.IsNullOrWhiteSpace(label) ? key : label));
            }

            return fields;
        }
    }
}

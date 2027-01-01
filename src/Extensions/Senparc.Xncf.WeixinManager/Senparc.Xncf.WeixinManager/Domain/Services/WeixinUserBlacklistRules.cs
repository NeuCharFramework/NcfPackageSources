/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinUserBlacklistRules.cs
    File description: Validation and batching rules for official-account blacklist operations.

    Created by: Senparc - 20261231

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    /// <summary>
    /// Applies the official Weixin limits for blacklist, unblacklist, and OpenId input.
    /// </summary>
    public static class WeixinUserBlacklistRules
    {
        public const int MaxOpenIdsPerRequest = 20;
        public const int MaxOpenIdLength = 64;
        public const int MaxListPageSize = 1000;

        public static IReadOnlyList<string> NormalizeOpenIds(IEnumerable<string> openIds)
        {
            var normalized = (openIds ?? Enumerable.Empty<string>())
                .Where(z => !string.IsNullOrWhiteSpace(z))
                .Select(z => z.Trim())
                .Distinct(StringComparer.Ordinal)
                .ToList();

            if (normalized.Count == 0)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Blacklist.NoSelected", "Select at least one user."));
            }

            if (normalized.Any(z => z.Length > MaxOpenIdLength))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Blacklist.OpenIdInvalid", "OpenId is invalid."));
            }

            return normalized;
        }

        public static IReadOnlyList<IReadOnlyList<string>> ChunkOpenIds(IEnumerable<string> openIds)
        {
            var normalized = NormalizeOpenIds(openIds);
            return normalized
                .Select((openId, index) => new { openId, index })
                .GroupBy(z => z.index / MaxOpenIdsPerRequest)
                .Select(z => (IReadOnlyList<string>)z.Select(item => item.openId).ToList())
                .ToList();
        }

        public static IReadOnlyList<string> ParseOpenIdText(string text)
        {
            var parts = (text ?? string.Empty)
                .Split(new[] { '\r', '\n', ',', ';', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            return NormalizeOpenIds(parts);
        }

        /// <summary>
        /// Continues blacklist paging only after a full WeChat page with a new cursor.
        /// The last page often still returns next_openid, and requesting it again repeats the last user.
        /// </summary>
        /// <summary>
        /// Whether a blacklist list query should apply keyword filtering in memory/EF.
        /// </summary>
        public static bool HasLocalKeywordFilter(string keyword)
            => !string.IsNullOrWhiteSpace(keyword);

        /// <summary>
        /// Matches local blacklist rows against keyword after trimming; empty keyword matches all rows.
        /// </summary>
        public static bool MatchesLocalKeyword(WeixinUser user, string keyword)
        {
            if (user == null || !HasLocalKeywordFilter(keyword))
            {
                return true;
            }

            var queryKeyword = keyword.Trim();
            return user.OpenId.Contains(queryKeyword, StringComparison.OrdinalIgnoreCase)
                || (user.NickName?.Contains(queryKeyword, StringComparison.OrdinalIgnoreCase) ?? false)
                || (user.Remark?.Contains(queryKeyword, StringComparison.OrdinalIgnoreCase) ?? false);
        }

        public static bool ShouldFetchNextBlacklistPage(
            int count,
            string nextOpenId,
            string currentBeginOpenId,
            int fetchedCount = 0,
            int total = 0)
        {
            if (total > 0 && fetchedCount >= total)
            {
                return false;
            }

            if (count < MaxListPageSize || string.IsNullOrWhiteSpace(nextOpenId))
            {
                return false;
            }

            return !string.Equals(nextOpenId.Trim(), currentBeginOpenId?.Trim(), StringComparison.Ordinal);
        }
    }
}

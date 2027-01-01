/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinUserTagRules.cs
    File description: Validation and batching rules for official-account user tags.

    Created by: Senparc - 20261224

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Linq;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    /// <summary>
    /// Applies the business-facing validation rules around Weixin user-tag operations.
    /// </summary>
    public static class WeixinUserTagRules
    {
        public const int MaxTagNameLength = 30;
        public const int MaxOpenIdsPerRequest = 100;

        public static string NormalizeTagName(string name)
        {
            var normalized = (name ?? string.Empty).Trim();
            if (normalized.Length == 0)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "User.TagNameRequired", "Tag name is required."));
            }

            if (normalized.Length > MaxTagNameLength)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "User.TagNameTooLong", $"Tag name cannot exceed {MaxTagNameLength} characters."));
            }

            return normalized;
        }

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
                    "User.NoSelectedUser", "Select at least one followed user."));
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
    }
}

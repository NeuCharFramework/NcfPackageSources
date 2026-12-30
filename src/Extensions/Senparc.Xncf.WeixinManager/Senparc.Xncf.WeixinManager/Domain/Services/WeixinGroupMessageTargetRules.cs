/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinGroupMessageTargetRules.cs
    File description: Business validation for official-account mass-message targets.

    Created by: Senparc - 20261225

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Linq;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    public static class WeixinGroupMessageTargetRules
    {
        public const int MinOpenIdCount = 2;
        public const int MaxOpenIdCount = 10000;
        public const int MaxClientMessageIdLength = 32;

        public static string NormalizeTargetType(string targetType)
        {
            var normalized = (targetType ?? string.Empty).Trim().ToLowerInvariant();
            if (normalized is not ("all" or "tag" or "openid"))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Operations.GroupTargetInvalid", "Select a valid mass-message audience."));
            }

            return normalized;
        }

        public static IReadOnlyList<string> NormalizeOpenIds(string openIds)
        {
            var normalized = (openIds ?? string.Empty)
                .Split(new[] { '\r', '\n', ',', ';', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(z => z.Trim())
                .Where(z => z.Length > 0)
                .Distinct(StringComparer.Ordinal)
                .ToList();
            if (normalized.Count < MinOpenIdCount || normalized.Count > MaxOpenIdCount)
            {
                throw new InvalidOperationException(WeixinManagerResource.Format(
                    "Operations.GroupOpenIdCountInvalid",
                    "OpenID mass messaging requires {0} to {1} unique OpenIDs.",
                    MinOpenIdCount, MaxOpenIdCount));
            }

            return normalized;
        }

        public static string NormalizeClientMessageId(string clientMessageId)
        {
            var normalized = (clientMessageId ?? string.Empty).Trim();
            if (normalized.Length > MaxClientMessageIdLength)
            {
                throw new InvalidOperationException(WeixinManagerResource.Format(
                    "Operations.GroupClientMessageIdTooLong",
                    "clientmsgid cannot exceed {0} characters.",
                    MaxClientMessageIdLength));
            }

            return normalized;
        }

        public static string NormalizeOpenIdsForStorage(IEnumerable<string> openIds)
            => string.Join("\n", (openIds ?? Enumerable.Empty<string>())
                .Where(z => !string.IsNullOrWhiteSpace(z))
                .Select(z => z.Trim())
                .Distinct(StringComparer.Ordinal));
    }
}

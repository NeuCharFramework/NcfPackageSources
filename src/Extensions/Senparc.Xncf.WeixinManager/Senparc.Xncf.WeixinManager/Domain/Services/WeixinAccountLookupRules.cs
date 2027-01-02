/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinAccountLookupRules.cs
    File description: Paging and keyword rules for account-scoped pickers.

    Created by: Senparc - 20261231

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using System;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    /// <summary>Normalizes picker queries so large follower lists stay searchable.</summary>
    public static class WeixinAccountLookupRules
    {
        public const int DefaultPageSize = 20;
        public const int MaxPageSize = 50;

        public static int NormalizePageIndex(int pageIndex) => pageIndex < 1 ? 1 : pageIndex;

        public static int NormalizePageSize(int pageSize)
        {
            if (pageSize <= 0)
            {
                return DefaultPageSize;
            }

            return Math.Min(pageSize, MaxPageSize);
        }

        public static string NormalizeKeyword(string keyword)
        {
            var normalized = (keyword ?? string.Empty).Trim();
            return normalized.Length > 64 ? normalized.Substring(0, 64) : normalized;
        }
    }
}

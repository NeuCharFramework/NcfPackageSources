/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinUserFollowerRules.cs
    File description: Validation and paging rules for official-account follower list sync.

    Created by: Senparc - 20261231

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using System;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    /// <summary>
    /// Applies paging rules for WeChat follower list synchronization.
    /// </summary>
    public static class WeixinUserFollowerRules
    {
        /// <summary>
        /// Maximum number of OpenIds returned by <c>user/get</c> in one request.
        /// </summary>
        public const int MaxListPageSize = 10000;

        /// <summary>
        /// Continues follower paging only after a full WeChat page with a new cursor.
        /// The last page may still return <c>next_openid</c>, and requesting it again repeats data.
        /// </summary>
        public static bool ShouldFetchNextFollowerPage(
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
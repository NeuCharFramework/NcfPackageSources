/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinDraftSyncRules.cs
    File description: Rules for updating an existing WeChat draft.

    Created by: Senparc - 20261231

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Linq;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    /// <summary>
    /// Decides whether a local article group should update an existing WeChat draft.
    /// </summary>
    public static class WeixinDraftSyncRules
    {
        /// <summary>
        /// Returns true when a remote draft media_id is already known.
        /// </summary>
        public static bool ShouldUpdateExistingDraft(string remoteMediaId)
            => !string.IsNullOrWhiteSpace(remoteMediaId);

        /// <summary>
        /// Picks the first non-empty remote media_id from a local article group.
        /// </summary>
        public static string ResolveRemoteMediaId(IEnumerable<string> remoteMediaIds)
            => remoteMediaIds?.Select(value => value?.Trim())
                .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));
    }
}

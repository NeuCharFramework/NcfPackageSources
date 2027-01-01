/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinUserBlacklistService.cs
    File description: Official-account blacklist synchronization and batch operations.

    Created by: Senparc - 20261231

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using Microsoft.EntityFrameworkCore;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Service;
using Senparc.Weixin;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    public sealed record WeixinBlacklistUserItem(
        int Id,
        int MpAccountId,
        string OpenId,
        string NickName,
        string Remark,
        string HeadImgUrl,
        int Subscribe,
        bool LocalRecord);

    public sealed record WeixinBlacklistSyncResult(
        int RemoteCount,
        int Marked,
        int Cleared,
        int MissingLocal);

    public sealed class WeixinUserBlacklistService
    {
        private readonly MpAccountService _accounts;
        private readonly ServiceBase<WeixinUser> _users;
        private readonly WeixinOfficialAccountGateway _gateway;
        private readonly WeixinAuditLogService _audit;

        public WeixinUserBlacklistService(
            MpAccountService accounts,
            ServiceBase<WeixinUser> users,
            WeixinOfficialAccountGateway gateway,
            WeixinAuditLogService audit)
        {
            _accounts = accounts;
            _users = users;
            _gateway = gateway;
            _audit = audit;
        }

        public async Task<(IReadOnlyList<WeixinBlacklistUserItem> Items, int Total)> ListLocalAsync(
            int accountId, string keyword, int pageIndex, int pageSize)
        {
            await RequireAccountAsync(accountId).ConfigureAwait(false);
            pageIndex = Math.Max(1, pageIndex);
            pageSize = Math.Clamp(pageSize, 1, 100);
            var queryKeyword = keyword?.Trim();
            var hasKeyword = WeixinUserBlacklistRules.HasLocalKeywordFilter(queryKeyword);
            var page = hasKeyword
                ? await _users.GetObjectListAsync(
                        pageIndex,
                        pageSize,
                        user => user.MpAccountId == accountId
                            && user.IsBlacklisted
                            && (user.OpenId.Contains(queryKeyword)
                                || user.NickName.Contains(queryKeyword)
                                || (user.Remark != null && user.Remark.Contains(queryKeyword))),
                        user => user.Id,
                        OrderingType.Descending)
                    .ConfigureAwait(false)
                : await _users.GetObjectListAsync(
                        pageIndex,
                        pageSize,
                        user => user.MpAccountId == accountId && user.IsBlacklisted,
                        user => user.Id,
                        OrderingType.Descending)
                    .ConfigureAwait(false);

            return (page.Select(ToItem).ToList(), page.TotalCount);
        }

        public async Task<WeixinBlacklistSyncResult> SyncAsync(int accountId, string operatorName)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            var remote = new HashSet<string>(StringComparer.Ordinal);
            await foreach (var batch in _gateway.GetBlacklistBatchesAsync(account).ConfigureAwait(false))
            {
                foreach (var openId in batch)
                {
                    remote.Add(openId);
                }
            }

            var localUsers = (await _users.GetFullListAsync(
                    user => user.MpAccountId == accountId,
                    user => user.Id,
                    OrderingType.Ascending)
                .ConfigureAwait(false)).ToList();
            var changed = new List<WeixinUser>();
            var marked = 0;
            var cleared = 0;
            foreach (var user in localUsers)
            {
                var shouldBlacklist = remote.Contains(user.OpenId);
                if (user.IsBlacklisted == shouldBlacklist)
                {
                    continue;
                }

                user.SetBlacklisted(shouldBlacklist);
                changed.Add(user);
                if (shouldBlacklist) marked++;
                else cleared++;
            }

            if (changed.Count > 0)
            {
                await _users.SaveObjectListAsync(changed).ConfigureAwait(false);
            }

            var localOpenIds = new HashSet<string>(
                localUsers.Select(user => user.OpenId).Where(id => !string.IsNullOrWhiteSpace(id)),
                StringComparer.Ordinal);
            var missing = remote.Count(openId => !localOpenIds.Contains(openId));
            await _audit.RecordAsync(accountId, PlatformType.MP, operatorName, "followers.blacklist.sync",
                true, $"remote:{remote.Count};marked:{marked};cleared:{cleared};missing:{missing}")
                .ConfigureAwait(false);
            return new WeixinBlacklistSyncResult(remote.Count, marked, cleared, missing);
        }

        public async Task<IReadOnlyList<WeixinBlacklistUserItem>> ListRemoteAsync(int accountId, string keyword)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            var remote = new List<string>();
            await foreach (var batch in _gateway.GetBlacklistBatchesAsync(account).ConfigureAwait(false))
            {
                remote.AddRange(batch);
            }

            var queryKeyword = keyword?.Trim();
            var local = new Dictionary<string, WeixinUser>(StringComparer.Ordinal);
            foreach (var batch in remote.Chunk(WeixinUserBlacklistRules.MaxListPageSize))
            {
                var ids = batch.ToArray();
                var users = await _users.GetFullListAsync(
                        user => user.MpAccountId == accountId && ids.Contains(user.OpenId))
                    .ConfigureAwait(false);
                foreach (var user in users)
                {
                    local[user.OpenId] = user;
                }
            }

            return remote
                .Where(openId => string.IsNullOrWhiteSpace(queryKeyword)
                    || openId.Contains(queryKeyword, StringComparison.OrdinalIgnoreCase)
                    || (local.TryGetValue(openId, out var user)
                        && ((user.NickName?.Contains(queryKeyword, StringComparison.OrdinalIgnoreCase) ?? false)
                            || (user.Remark?.Contains(queryKeyword, StringComparison.OrdinalIgnoreCase) ?? false))))
                .Select(openId => local.TryGetValue(openId, out var user)
                    ? ToItem(user)
                    : new WeixinBlacklistUserItem(0, accountId, openId, openId, null, null, 0, false))
                .ToList();
        }

        public async Task<int> ApplyAsync(
            int accountId,
            IEnumerable<int> userIds,
            IEnumerable<string> openIds,
            bool remove,
            string operatorName)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            var selectedIds = (userIds ?? Array.Empty<int>()).Where(id => id > 0).Distinct().ToArray();
            var selectedOpenIds = new List<string>();
            List<WeixinUser> selectedUsers = null;
            if (selectedIds.Length > 0)
            {
                if (selectedIds.Length == 1)
                {
                    var selectedId = selectedIds[0];
                    var user = await _users.GetObjectAsync(
                            item => item.MpAccountId == accountId && item.Id == selectedId,
                            items => items.Include(item => item.UserTags_WeixinUsers))
                        .ConfigureAwait(false);
                    selectedUsers = user == null ? new List<WeixinUser>() : new List<WeixinUser> { user };
                }
                else
                {
                    var idBatch = selectedIds;
                    selectedUsers = (await _users.GetFullListAsync(
                            user => user.MpAccountId == accountId && idBatch.Contains(user.Id),
                            users => users.Include(item => item.UserTags_WeixinUsers),
                            null)
                        .ConfigureAwait(false)).ToList();
                }

                if (selectedUsers.Count != selectedIds.Length)
                {
                    throw new InvalidOperationException(WeixinManagerResource.Get(
                        "User.LoadFailed", "User selection changed."));
                }

                selectedOpenIds.AddRange(selectedUsers.Select(user => user.OpenId));
            }

            if (openIds != null)
            {
                selectedOpenIds.AddRange(openIds);
            }

            var normalized = WeixinUserBlacklistRules.NormalizeOpenIds(selectedOpenIds);
            var result = await _gateway.BatchBlacklistUsersAsync(account, normalized, remove)
                .ConfigureAwait(false);
            var action = remove ? "followers.unblacklist" : "followers.blacklist";
            if (!result.Success)
            {
                await _audit.RecordAsync(accountId, PlatformType.MP, operatorName, action, false,
                    $"count:{normalized.Count}", result.ErrorCode).ConfigureAwait(false);
                throw new InvalidOperationException(result.ErrorMessage ?? WeixinManagerResource.Get(
                    "Blacklist.OperationFailed", "Blacklist operation failed."));
            }

            var openIdBatch = normalized.ToArray();
            var localUsers = openIds == null && selectedUsers != null
                ? selectedUsers
                : (await _users.GetFullListAsync(
                        user => user.MpAccountId == accountId && openIdBatch.Contains(user.OpenId),
                        user => user.Include(item => item.UserTags_WeixinUsers),
                        null)
                    .ConfigureAwait(false)).ToList();
            foreach (var user in localUsers)
            {
                user.SetBlacklisted(!remove);
            }

            if (localUsers.Count > 0)
            {
                await _users.SaveObjectListAsync(localUsers).ConfigureAwait(false);
            }

            await _audit.RecordAsync(accountId, PlatformType.MP, operatorName, action, true,
                $"count:{normalized.Count};local:{localUsers.Count}").ConfigureAwait(false);
            return normalized.Count;
        }

        public async Task RefreshProfileAsync(int accountId, int userId, string operatorName)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            var user = await _users.GetObjectAsync(item => item.Id == userId && item.MpAccountId == accountId)
                .ConfigureAwait(false);
            if (user == null || string.IsNullOrWhiteSpace(user.OpenId))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get("User.LoadFailed", "User not found."));
            }

            var profile = await _gateway.GetFollowerProfileAsync(account, user.OpenId).ConfigureAwait(false);
            var dto = _users.Mapper.Map<Domain.Models.DatabaseModel.Dto.WeixinUser_UpdateFromApiDto>(profile);
            dto.MpAccountId = accountId;
            if (string.IsNullOrWhiteSpace(dto.NickName))
            {
                dto.NickName = user.NickName ?? profile.openid;
            }

            if (string.IsNullOrWhiteSpace(dto.UnionId))
            {
                dto.UnionId = user.UnionId;
            }

            user = _users.Mapper.Map(dto, user);
            user.UpdateTime();
            await _users.SaveObjectAsync(user).ConfigureAwait(false);
            await _audit.RecordAsync(accountId, PlatformType.MP, operatorName, "followers.profile.refresh",
                true, $"user:{userId}").ConfigureAwait(false);
        }

        private async Task<MpAccount> RequireAccountAsync(int accountId)
        {
            var account = await _accounts.GetObjectAsync(item => item.Id == accountId && item.Enabled)
                .ConfigureAwait(false);
            if (account == null)
            {
                throw new InvalidOperationException(WeixinManagerResource.Format(
                    "Account.ConfigurationNotFound",
                    "Official account configuration was not found: {0}",
                    accountId));
            }

            return account;
        }

        private static WeixinBlacklistUserItem ToItem(WeixinUser user)
            => new(user.Id, user.MpAccountId, user.OpenId, user.NickName, user.Remark,
                user.HeadImgUrl, user.Subscribe, true);
    }
}

/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinUnifiedUserService.cs
    File description: UnionId-oriented cross-account user view.

    Created by: Senparc - 20261227

    Modified by: Senparc - 20261227
    Change description: v1.1.0-preview.9 Expand WeixinManager platform administration and operational workflows.

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Repository;
using Senparc.Ncf.Service;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    public sealed class WeixinUnifiedUserService
        : ServiceBase<WeixinUser>, IServiceBase<WeixinUser>
    {
        public WeixinUnifiedUserService(
            IRepositoryBase<WeixinUser> repo,
            IServiceProvider serviceProvider)
            : base(repo, serviceProvider)
        {
        }

        public async Task<IReadOnlyList<WeixinUnifiedUserGroup>> SearchAsync(
            string keyword,
            int maximum = 200, int? userId = null)
        {
            keyword = keyword?.Trim();
            var source = userId.HasValue ? await GetObjectAsync(z => z.Id == userId.Value) : null;
            if (userId.HasValue && source == null)
                throw new InvalidOperationException(WeixinManagerResource.Get("User.LoadFailed", "User not found."));
            var unionId = source?.UnionId?.Trim();
            var users = await GetObjectListAsync(1, Math.Clamp(maximum, 1, 500),
                z => userId.HasValue
                    ? (string.IsNullOrWhiteSpace(unionId) ? z.Id == userId : z.UnionId == unionId)
                    : string.IsNullOrWhiteSpace(keyword)
                    ? !string.IsNullOrWhiteSpace(z.UnionId)
                    : z.UnionId.Contains(keyword)
                      || z.OpenId.Contains(keyword)
                      || z.Remark.Contains(keyword)
                      || z.NickName.Contains(keyword),
                z => z.Id,
                OrderingType.Descending,
                "MpAccount",
                "UserTags_WeixinUsers.UserTag").ConfigureAwait(false);

            return users
                .Where(z => !userId.HasValue || z.Id == userId ||
                    (!string.IsNullOrWhiteSpace(unionId) && string.Equals(z.UnionId, unionId, StringComparison.Ordinal)))
                .GroupBy(z => string.IsNullOrWhiteSpace(z.UnionId)
                    ? $"open-id:{z.MpAccountId}:{z.OpenId}"
                    : z.UnionId.Trim(), StringComparer.Ordinal)
                .Select(group => new WeixinUnifiedUserGroup(
                    group.Key.StartsWith("open-id:", StringComparison.Ordinal)
                        ? null
                        : group.Key,
                    group.Select(ToProfile).ToList()))
                .ToList();
        }

        private static WeixinUnifiedUserProfile ToProfile(WeixinUser user)
            => new(
                user.Id,
                user.MpAccountId,
                user.MpAccount?.Name,
                user.OpenId,
                user.NickName,
                user.Subscribe == 1,
                user.Subscribe_Time,
                user.City,
                user.Province,
                user.Country,
                user.Remark,
                user.UserTags_WeixinUsers?
                    .Where(z => z.UserTag != null)
                    .Select(z => z.UserTag.Name)
                    .Where(z => !string.IsNullOrWhiteSpace(z))
                    .Distinct(StringComparer.Ordinal)
                    .ToArray() ?? Array.Empty<string>());
    }

    public sealed record WeixinUnifiedUserGroup(
        string UnionId,
        IReadOnlyList<WeixinUnifiedUserProfile> Profiles);

    public sealed record WeixinUnifiedUserProfile(
        int UserId,
        int MpAccountId,
        string AccountName,
        string OpenId,
        string NickName,
        bool Subscribed,
        long SubscribeTime,
        string City,
        string Province,
        string Country,
        string Remark,
        IReadOnlyList<string> Tags);
}

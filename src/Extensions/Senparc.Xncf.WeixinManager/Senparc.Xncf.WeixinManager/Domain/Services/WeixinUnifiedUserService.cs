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
            int maximum = 200)
        {
            keyword = keyword?.Trim();
            var users = await GetFullListAsync(
                z => string.IsNullOrWhiteSpace(keyword)
                    ? !string.IsNullOrWhiteSpace(z.UnionId)
                    : z.UnionId.Contains(keyword)
                      || z.OpenId.Contains(keyword)
                      || z.NickName.Contains(keyword),
                z => z.Id,
                OrderingType.Descending,
                "MpAccount",
                "UserTags_WeixinUsers.UserTag").ConfigureAwait(false);

            return users
                .Take(Math.Max(1, Math.Min(maximum, 500)))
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

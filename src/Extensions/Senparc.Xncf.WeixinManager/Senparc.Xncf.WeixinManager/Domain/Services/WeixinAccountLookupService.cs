/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinAccountLookupService.cs
    File description: Account-scoped searchable lookups for users, tags, and media.

    Created by: Senparc - 20261231

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Service;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    public sealed record WeixinUserLookupItem(
        int Id,
        string OpenId,
        string NickName,
        string Remark,
        int Subscribe);

    public sealed record WeixinUserLookupPage(
        int PageIndex,
        int PageSize,
        int TotalCount,
        IReadOnlyList<WeixinUserLookupItem> Items);

    public sealed record WeixinTagLookupItem(int TagId, string Name, int Count);

    /// <summary>
    /// Loads account-scoped picker data from local follower records, tags,
    /// drafts, articles, and the media library.
    /// </summary>
    public sealed class WeixinAccountLookupService
    {
        private readonly MpAccountService _accounts;
        private readonly WeixinOfficialAccountGateway _gateway;
        private readonly ServiceBase<WeixinUser> _users;
        private readonly ServiceBase<UserTag> _tags;
        private readonly ServiceBase<WeixinMediaAsset> _assets;
        private readonly ServiceBase<WeixinArticle> _articles;

        public WeixinAccountLookupService(
            MpAccountService accounts,
            WeixinOfficialAccountGateway gateway,
            ServiceBase<WeixinUser> users,
            ServiceBase<UserTag> tags,
            ServiceBase<WeixinMediaAsset> assets,
            ServiceBase<WeixinArticle> articles)
        {
            _accounts = accounts;
            _gateway = gateway;
            _users = users;
            _tags = tags;
            _assets = assets;
            _articles = articles;
        }

        public async Task<WeixinUserLookupPage> SearchUsersAsync(
            int accountId, string keyword, int pageIndex, int pageSize, bool subscribedOnly = true)
        {
            pageIndex = WeixinAccountLookupRules.NormalizePageIndex(pageIndex);
            pageSize = WeixinAccountLookupRules.NormalizePageSize(pageSize);
            keyword = WeixinAccountLookupRules.NormalizeKeyword(keyword);

            var page = await _users.GetObjectListAsync(
                pageIndex,
                pageSize,
                z => z.MpAccountId == accountId
                    && (!subscribedOnly || z.Subscribe == 1)
                    && (keyword.Length == 0
                        || z.OpenId.Contains(keyword)
                        || z.NickName.Contains(keyword)
                        || (z.Remark != null && z.Remark.Contains(keyword))),
                z => z.Id,
                OrderingType.Descending).ConfigureAwait(false);

            return new WeixinUserLookupPage(
                page.PageIndex,
                pageSize,
                page.TotalCount,
                page.Select(z => new WeixinUserLookupItem(
                    z.Id, z.OpenId, z.NickName, z.Remark, z.Subscribe)).ToList());
        }

        public async Task<IReadOnlyList<WeixinTagLookupItem>> ListTagsAsync(int accountId)
        {
            var local = await _tags.GetFullListAsync(z => z.MpAccountId == accountId)
                .ConfigureAwait(false);
            if (local.Count > 0)
            {
                return local
                    .OrderBy(z => z.Name)
                    .Select(z => new WeixinTagLookupItem(z.TagId, z.Name, z.Count))
                    .ToList();
            }

            var account = await _accounts.GetObjectAsync(z => z.Id == accountId).ConfigureAwait(false);
            if (account == null)
            {
                return Array.Empty<WeixinTagLookupItem>();
            }

            var remote = await _gateway.GetUserTagsAsync(account).ConfigureAwait(false);
            return remote
                .Select(z => new WeixinTagLookupItem(z.Id, z.Name, z.Count))
                .ToList();
        }

        public async Task<IReadOnlyList<WeixinGroupMessageMediaOption>> ListMassMessageMediaAsync(
            int accountId, string uid)
        {
            var assets = await _assets.GetObjectListAsync(1, 200,
                z => z.MpAccountId == accountId && z.Status == "active",
                z => z.AddTime, OrderingType.Descending).ConfigureAwait(false);
            var articles = await _articles.GetObjectListAsync(1, 100,
                z => z.MpAccountId == accountId,
                z => z.AddTime, OrderingType.Descending).ConfigureAwait(false);

            var local = assets.Select(WeixinGroupMessageMediaPicker.FromAsset)
                .Concat(articles.Select(WeixinGroupMessageMediaPicker.FromArticle))
                .Where(z => z != null)
                .Select(z => z with
                {
                    PreviewUrl = string.IsNullOrWhiteSpace(z.PreviewUrl)
                        ? BuildPreviewUrl(uid, accountId, z)
                        : z.PreviewUrl
                })
                .ToList();

            var drafts = new List<WeixinGroupMessageMediaOption>();
            var account = await _accounts.GetObjectAsync(z => z.Id == accountId).ConfigureAwait(false);
            if (account != null)
            {
                try
                {
                    for (var offset = 0; offset < 60; offset += 20)
                    {
                        var page = await _gateway.GetDraftListAsync(account, offset, 20)
                            .ConfigureAwait(false);
                        drafts.AddRange(page.Select(WeixinGroupMessageMediaPicker.FromDraft)
                            .Where(z => z != null));
                        if (page.Count < 20)
                        {
                            break;
                        }
                    }
                }
                catch (Exception)
                {
                    // Keep local drafts and media when the remote draft list is unavailable.
                }
            }

            return WeixinGroupMessageMediaPicker.Merge(local, drafts);
        }

        public async Task<IReadOnlyList<WeixinGroupMessageMediaOption>> ListMenuMediaAsync(
            int accountId, string uid)
        {
            var assets = await _assets.GetObjectListAsync(1, 200,
                z => z.MpAccountId == accountId && z.Status == "active",
                z => z.AddTime, OrderingType.Descending).ConfigureAwait(false);

            return assets.Select(WeixinGroupMessageMediaPicker.FromAsset)
                .Where(z => z != null)
                .Select(z => z with
                {
                    PreviewUrl = string.IsNullOrWhiteSpace(z.PreviewUrl)
                        ? BuildPreviewUrl(uid, accountId, z)
                        : z.PreviewUrl
                })
                .ToList();
        }

        private static string BuildPreviewUrl(
            string uid, int accountId, WeixinGroupMessageMediaOption option)
        {
            if (option.MessageType != "image" && option.Source != "image")
            {
                return option.PreviewUrl;
            }

            return "/Admin/WeixinManager/Media?handler=Preview&uid=" + Uri.EscapeDataString(uid ?? string.Empty)
                + "&accountId=" + accountId
                + "&mediaId=" + Uri.EscapeDataString(option.MediaId);
        }
    }
}

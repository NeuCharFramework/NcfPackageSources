/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: Index.cshtml.cs
    File description: Official-account media inventory administration.

    Created by: Senparc - 20261224

    Modified by: Senparc - 20261227
    Change description: Use real MP permanent-media inventory APIs with paging,
    counts, audited deletion, and account-token validation.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Service;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager.Media
{
    public class IndexModel : BaseAdminWeixinManagerModel
    {
        private readonly MpAccountService _accounts;
        private readonly WeixinArticleService _articles;
        private readonly WeixinMediaInventoryService _inventory;

        public IReadOnlyList<MpAccount> Accounts { get; private set; } = Array.Empty<MpAccount>();
        public int AccountId { get; private set; }

        public IndexModel(Lazy<XncfModuleService> xncfModuleService,
            MpAccountService accounts, WeixinArticleService articles,
            WeixinMediaInventoryService inventory)
            : base(xncfModuleService)
        {
            _accounts = accounts;
            _articles = articles;
            _inventory = inventory;
        }

        public async Task OnGetAsync(int accountId = 0)
        {
            Accounts = await _accounts.GetObjectListAsync(0, 0, z => z.Enabled, z => z.Id, OrderingType.Descending)
                .ConfigureAwait(false);
            AccountId = accountId > 0 ? accountId : (Accounts.Count > 0 ? Accounts[0].Id : 0);
        }

        public async Task<IActionResult> OnGetAjaxAsync(
            int accountId, string mediaType = "image", int page = 1, int pageSize = 20)
        {
            try
            {
                var result = await _inventory.ListAsync(
                    accountId, mediaType, page, pageSize, User?.Identity?.Name)
                    .ConfigureAwait(false);
                var response = new
                {
                    items = result.Items.Select(z => new
                    {
                        mediaId = z.MediaId,
                        mediaType = z.MediaType,
                        name = z.Name,
                        url = z.Url,
                        updateTime = z.UpdateTime
                    }).ToList(),
                    mediaType = result.MediaType,
                    page = result.Page,
                    pageSize = result.PageSize,
                    total = result.TotalCount,
                    itemCount = result.ItemCount,
                    hasMore = result.HasMore,
                    counts = new
                    {
                        image = result.Counts.ImageCount,
                        voice = result.Counts.VoiceCount,
                        video = result.Counts.VideoCount,
                        thumb = result.Counts.ThumbCount,
                        news = result.Counts.NewsCount
                    }
                };
                return result.Success
                    ? Ok(response)
                    : Ok(response, false, result.ErrorMessage);
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostUploadAjaxAsync(
            [FromForm] int accountId, [FromForm] IFormFile file)
        {
            if (file == null)
            {
                return Ok(new { }, false, WeixinManagerResource.Get(
                    "Media.UploadFailed", "Media upload failed."));
            }

            try
            {
                await using var stream = file.OpenReadStream();
                var asset = await _articles.UploadCoverImageAsync(
                    accountId, stream, file.FileName, file.ContentType, file.Length, "image").ConfigureAwait(false);
                return Ok(new
                {
                    id = asset.Id,
                    mediaId = asset.RemoteMediaId,
                    url = asset.RemoteUrl
                });
            }
            catch (InvalidOperationException ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostDeleteAjaxAsync(
            [FromBody] DeleteRequest request)
        {
            if (request == null)
            {
                return Ok(new { }, false, "素材删除参数不完整。");
            }

            try
            {
                var result = await _inventory.DeleteAsync(
                    request.AccountId,
                    request.MediaId,
                    request.Confirm,
                    User?.Identity?.Name).ConfigureAwait(false);
                return result.Success
                    ? Ok(new { mediaId = result.MediaId })
                    : Ok(new { mediaId = result.MediaId }, false, result.ErrorMessage);
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public sealed class DeleteRequest
        {
            public int AccountId { get; set; }
            public string MediaId { get; set; }
            public bool Confirm { get; set; }
        }
    }
}

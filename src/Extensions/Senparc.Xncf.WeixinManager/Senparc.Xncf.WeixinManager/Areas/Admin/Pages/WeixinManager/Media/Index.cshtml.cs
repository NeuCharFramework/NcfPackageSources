/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Index.cshtml.cs
    File description: Official-account media inventory administration.

    Created by: Senparc - 20261224

    Modified by: Senparc - 20261227
    Change description: Use real MP permanent-media inventory APIs with paging,
    counts, audited deletion, and account-token validation.

    Modified by: Senparc - 20261231
    Change description: Compare local and remote media, and preview cached files.

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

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
        private readonly WeixinMediaSyncService _sync;
        private readonly WeixinOperationsService _operations;

        public IReadOnlyList<MpAccount> Accounts { get; private set; } = Array.Empty<MpAccount>();
        public int AccountId { get; private set; }

        public IndexModel(Lazy<XncfModuleService> xncfModuleService,
            MpAccountService accounts, WeixinArticleService articles,
            WeixinMediaInventoryService inventory, WeixinMediaSyncService sync,
            WeixinOperationsService operations)
            : base(xncfModuleService)
        {
            _accounts = accounts;
            _articles = articles;
            _inventory = inventory;
            _sync = sync;
            _operations = operations;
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
                var result = await _sync.ListComparedAsync(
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
                        updateTime = z.UpdateTime,
                        syncState = z.SyncState,
                        localId = z.LocalId,
                        hasLocalFile = z.HasLocalFile,
                        canPreview = z.CanPreview
                    }).ToList(),
                    mediaType = result.MediaType,
                    page = result.Page,
                    pageSize = result.PageSize,
                    total = result.TotalCount,
                    hasMore = result.HasMore,
                    remoteAvailable = result.RemoteAvailable,
                    remoteError = result.ErrorMessage,
                    localOnlyIncluded = result.LocalOnlyIncluded,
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

        public async Task<IActionResult> OnGetPreviewAsync(
            int accountId, string mediaId = null, int localId = 0)
        {
            try
            {
                var result = localId > 0
                    ? await _sync.GetLocalPreviewAsync(accountId, localId).ConfigureAwait(false)
                    : await _sync.GetPreviewAsync(accountId, mediaId, User?.Identity?.Name)
                        .ConfigureAwait(false);
                if (!result.Success)
                {
                    return NotFound(result.ErrorMessage);
                }

                Response.Headers.CacheControl = "private, max-age=300";
                return File(result.Content, result.ContentType ?? "application/octet-stream");
            }
            catch (Exception ex)
            {
                return NotFound(ex.Message);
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

        public async Task<IActionResult> OnPostUploadTemporaryAjaxAsync(
            [FromForm] int accountId, [FromForm] string mediaType, [FromForm] IFormFile file)
        {
            if (file == null)
            {
                return Ok(new { }, false, WeixinManagerResource.Get(
                    "Media.TemporaryInvalid", "Choose a temporary media file."));
            }

            try
            {
                await using var stream = file.OpenReadStream();
                var mediaId = await _operations.UploadTemporaryMediaAsync(
                    accountId, mediaType, stream, file.FileName, file.Length, User?.Identity?.Name).ConfigureAwait(false);
                return Ok(new { mediaId });
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnGetDownloadTemporaryAjaxAsync(int accountId, string mediaId)
        {
            try
            {
                var result = await _operations.DownloadTemporaryMediaAsync(
                    accountId, mediaId, User?.Identity?.Name).ConfigureAwait(false);
                Response.Headers.CacheControl = "private, max-age=60";
                return File(result.Content, result.ContentType ?? "application/octet-stream",
                    WeixinTemporaryMediaRules.RequireMediaId(mediaId));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return NotFound(ex.Message);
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
                if (result.Success)
                {
                    await _sync.MarkRemoteDeletedAsync(request.AccountId, request.MediaId)
                        .ConfigureAwait(false);
                }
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

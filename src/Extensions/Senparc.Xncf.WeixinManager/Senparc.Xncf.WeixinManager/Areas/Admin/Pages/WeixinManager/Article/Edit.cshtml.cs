/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Edit.cshtml.cs
    File description: Official-account article editor administration.

    Created by: Senparc - 20261224

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Service;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager.Article
{
    public class EditModel : BaseAdminWeixinManagerModel
    {
        private readonly MpAccountService _accounts;
        private readonly WeixinArticleService _articles;
        private readonly ServiceBase<WeixinMediaAsset> _assets;

        [BindProperty]
        public WeixinArticleEditDto Article { get; set; } = new();

        public IReadOnlyList<MpAccount> Accounts { get; private set; } = Array.Empty<MpAccount>();
        public IReadOnlyList<WeixinArticleEditDto> GroupArticles { get; private set; } = Array.Empty<WeixinArticleEditDto>();
        public int AccountId { get; private set; }
        public bool IsEdit => Article.Id > 0;

        public EditModel(
            Lazy<XncfModuleService> xncfModuleService,
            MpAccountService accounts,
            WeixinArticleService articles,
            ServiceBase<WeixinMediaAsset> assets) : base(xncfModuleService)
        {
            _accounts = accounts;
            _articles = articles;
            _assets = assets;
        }

        public async Task<IActionResult> OnGetAsync(int accountId = 0, int id = 0)
        {
            await LoadAccountsAsync(accountId).ConfigureAwait(false);
            if (id > 0)
            {
                Article = await _articles.GetEditDtoAsync(AccountId, id).ConfigureAwait(false);
                if (Article == null)
                {
                    return RenderError(WeixinManagerResource.Get("Article.Error.NotFound", "The article was not found."));
                }
                GroupArticles = await _articles.GetGroupEditDtosAsync(AccountId, id).ConfigureAwait(false);
            }
            else
            {
                Article.AccountId = AccountId;
                Article.GroupKey = Guid.NewGuid().ToString("N");
                GroupArticles = new[] { Article };
            }

            return Page();
        }

        public async Task<IActionResult> OnGetAjaxAsync(int accountId, int id = 0)
        {
            var article = id > 0
                ? await _articles.GetEditDtoAsync(accountId, id).ConfigureAwait(false)
                : new WeixinArticleEditDto { AccountId = accountId };
            if (article == null)
            {
                return Ok(new { article = (WeixinArticleEditDto)null }, false,
                    WeixinManagerResource.Get("Article.Error.NotFound", "The article was not found."));
            }

            return Ok(new { article });
        }

        public async Task<IActionResult> OnGetMaterialsAjaxAsync(int accountId)
        {
            var assets = await _assets.GetObjectListAsync(1, 200,
                z => z.MpAccountId == accountId && z.Status == "active",
                z => z.AddTime, Ncf.Core.Enums.OrderingType.Descending).ConfigureAwait(false);
            return Ok(new
            {
                items = assets.Select(z => new
                {
                    id = z.Id,
                    name = z.Name,
                    type = z.MediaType,
                    mediaId = z.RemoteMediaId,
                    url = z.RemoteUrl,
                    localId = z.Id,
                    previewUrl = $"/Admin/WeixinManager/Media?handler=Preview&uid={Uid}&accountId={accountId}&localId={z.Id}"
                        + (string.IsNullOrWhiteSpace(z.RemoteMediaId) ? string.Empty : "&mediaId=" + Uri.EscapeDataString(z.RemoteMediaId)),
                    contentType = z.ContentType
                }).ToList()
            });
        }

        public async Task<IActionResult> OnPostSaveAjaxAsync([FromBody] WeixinArticleEditDto dto)
        {
            try
            {
                var article = await _articles.SaveAsync(dto, User?.Identity?.Name).ConfigureAwait(false);
                return Ok(new
                {
                    articleId = article.Id,
                    message = WeixinManagerResource.Get("Article.Saved", "Local version saved.")
                });
            }
            catch (InvalidOperationException ex)
            {
                return Ok(new { articleId = 0 }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostUploadImageAjaxAsync(
            [FromForm] int accountId, [FromForm] IFormFile file)
        {
            if (file == null)
            {
                return Ok(new { asset = (object)null }, false,
                    WeixinManagerResource.Get("Article.UploadImageFailed", "Image upload failed."));
            }

            try
            {
                await using var stream = file.OpenReadStream();
                var asset = await _articles.UploadArticleImageAsync(
                    accountId, stream, file.FileName, file.ContentType, file.Length).ConfigureAwait(false);
                return Ok(new { asset = new { asset.Id, asset.RemoteUrl, asset.Name } });
            }
            catch (InvalidOperationException ex)
            {
                return Ok(new { asset = (object)null }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostUploadCoverAjaxAsync(
            [FromForm] int accountId, [FromForm] IFormFile file)
        {
            if (file == null)
            {
                return Ok(new { mediaId = string.Empty }, false,
                    WeixinManagerResource.Get("Article.UploadImageFailed", "Image upload failed."));
            }

            try
            {
                await using var stream = file.OpenReadStream();
                var asset = await _articles.UploadCoverImageAsync(
                    accountId, stream, file.FileName, file.ContentType, file.Length).ConfigureAwait(false);
                return Ok(new { mediaId = asset.RemoteMediaId, name = asset.Name });
            }
            catch (InvalidOperationException ex)
            {
                return Ok(new { mediaId = string.Empty }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostSaveDraftAjaxAsync([FromBody] DraftRequest request)
        {
            if (request == null)
            {
                return Ok(new { record = (object)null }, false,
                    WeixinManagerResource.Get("Article.Error.Invalid", "Article parameters are incomplete."));
            }

            try
            {
                var record = await _articles.SaveDraftAsync(
                    request.AccountId, request.ArticleId, User?.Identity?.Name).ConfigureAwait(false);
                return Ok(new
                {
                    recordId = record.Id,
                    mediaId = record.RemoteMediaId,
                    message = WeixinManagerResource.Get("Article.DraftSaved", "Saved to WeChat drafts.")
                });
            }
            catch (InvalidOperationException ex)
            {
                return Ok(new { recordId = 0 }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostPublishAjaxAsync([FromBody] DraftRequest request)
        {
            if (request == null)
            {
                return Ok(new { recordId = 0 }, false,
                    WeixinManagerResource.Get("Article.Error.Invalid", "Article parameters are incomplete."));
            }

            try
            {
                var record = await _articles.SubmitPublishAsync(
                    request.AccountId, request.ArticleId, User?.Identity?.Name).ConfigureAwait(false);
                return Ok(new
                {
                    recordId = record.Id,
                    publishId = record.RemotePublishId,
                    message = WeixinManagerResource.Get("Article.PublishSubmitted", "Publish task submitted.")
                });
            }
            catch (InvalidOperationException ex)
            {
                return Ok(new { recordId = 0 }, false, ex.Message);
            }
            catch (Exception ex)
            {
                return Ok(new { recordId = 0 }, false, ex.Message);
            }
        }

        private async Task LoadAccountsAsync(int accountId)
        {
            Accounts = await _accounts.GetObjectListAsync(0, 0, z => z.Enabled, z => z.Id, OrderingType.Descending)
                .ConfigureAwait(false);
            AccountId = accountId > 0 ? accountId : (Accounts.Count > 0 ? Accounts[0].Id : 0);
        }

        public sealed class DraftRequest
        {
            public int AccountId { get; set; }
            public int ArticleId { get; set; }
        }
    }
}

/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Draft.cshtml.cs
    File description: Handles Weixin draft administration requests.

    Created by: Senparc - 20261217

    Modified by: Senparc - 20261218
    Change description: v1.1.0-preview.8 Add Weixin menu and page navigation management.

    Modified by: Senparc - 20261224
    Change description: Add shared AJAX handlers for draft list and draft operations.

    Modified by: Senparc - 20261224
    Change description: Handle non-string values in draft list responses.

    Modified by: Senparc - 20261231
    Change description: Auto-load remote drafts and open an existing draft in the article editor.

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.CO2NET.Trace;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Service;
using Senparc.Weixin.MP.AdvancedAPIs.Draft;
using Senparc.Weixin.MP.AdvancedAPIs.Draft.DraftJson;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager
{
    public class DraftModel : BaseAdminWeixinManagerModel
    {
        private readonly MpAccountService _accounts;
        private readonly WeixinArticleService _articles;

        [BindProperty] public int AccountId { get; set; }
        [BindProperty] public string MediaId { get; set; }
        [BindProperty] public DraftModelValue Draft { get; set; } = new();
        public IReadOnlyList<MpAccount> Accounts { get; private set; } = Array.Empty<MpAccount>();
        public IReadOnlyList<JsonElement> Items { get; private set; } = Array.Empty<JsonElement>();
        public string Error { get; private set; }
        public string Message { get; private set; }

        public class DraftModelValue
        {
            public string title { get; set; }
            public string author { get; set; }
            public string digest { get; set; }
            public string content { get; set; }
            public string content_source_url { get; set; }
            public string thumb_media_id { get; set; }
            public string show_cover_pic { get; set; } = "1";
        }

        public DraftModel(
            Lazy<XncfModuleService> xncfModuleService,
            MpAccountService accounts,
            WeixinOfficialAccountGateway gateway,
            WeixinArticleService articles) : base(xncfModuleService)
        {
            _accounts = accounts;
            _gateway = gateway;
            _articles = articles;
        }

        private readonly WeixinOfficialAccountGateway _gateway;

        public async Task OnGetAsync(int accountId = 0) => await LoadAsync(accountId);

        public async Task<IActionResult> OnGetLoadAjaxAsync(int accountId)
        {
            try
            {
                var account = await GetAccountAsync(accountId);
                if (account == null)
                {
                    return Ok(new { items = Array.Empty<JsonElement>() }, false,
                        WeixinManagerResource.Get("Mp.Draft.AccountMissing", "The official account was not found."));
                }

                await EnsureAccountRegisteredAsync(account);
                var items = await GetDraftsAsync(account);
                SenparcTrace.SendCustomLog("WeixinManager.Draft",
                    $"loaded {items.Count} drafts for account {account.Id}");
                return Ok(new { items });
            }
            catch (Exception ex)
            {
                SenparcTrace.BaseExceptionLog(ex);
                return Ok(new { items = Array.Empty<JsonElement>() }, false, $"{ex.GetType().Name}: {ex.Message}");
            }
        }

        public async Task<IActionResult> OnPostOpenEditAjaxAsync([FromBody] DraftDeleteRequest request)
        {
            if (request == null || request.AccountId <= 0 || string.IsNullOrWhiteSpace(request.MediaId))
            {
                return Ok(new { articleId = 0 }, false,
                    WeixinManagerResource.Get("Mp.Draft.MediaIdRequired", "Draft parameters are incomplete."));
            }

            try
            {
                var articleId = await _articles.OpenRemoteDraftAsync(
                    request.AccountId, request.MediaId, User?.Identity?.Name).ConfigureAwait(false);
                SenparcTrace.SendCustomLog("WeixinManager.Draft",
                    $"open editor article {articleId} for media {request.MediaId}");
                return Ok(new { articleId });
            }
            catch (Exception ex)
            {
                SenparcTrace.BaseExceptionLog(ex);
                return Ok(new { articleId = 0 }, false,
                    ex.Message ?? WeixinManagerResource.Get("Mp.Draft.EditFailed", "Failed to open the draft editor."));
            }
        }

        public async Task<IActionResult> OnPostCreateAjaxAsync([FromBody] DraftAjaxRequest request)
        {
            if (request == null || request.AccountId <= 0)
            {
                return Ok(new { items = Array.Empty<JsonElement>() }, false, "公众号配置不存在。");
            }

            var account = await GetAccountAsync(request.AccountId);
            if (account == null)
            {
                return Ok(new { items = Array.Empty<JsonElement>() }, false, "公众号配置不存在。");
            }

            if (request.Draft == null
                || string.IsNullOrWhiteSpace(request.Draft.title)
                || string.IsNullOrWhiteSpace(request.Draft.content)
                || string.IsNullOrWhiteSpace(request.Draft.thumb_media_id))
            {
                return Ok(new { items = Array.Empty<JsonElement>() }, false, "标题、正文和缩略图 media_id 为必填项。");
            }

            try
            {
                await EnsureAccountRegisteredAsync(account);
                var result = await DraftApi.AddDraftAsync(account.AppId, draft: ToSdkDraft(request.Draft));
                if (string.IsNullOrEmpty(result.media_id))
                {
                    return Ok(new { items = await GetDraftsAsync(account) }, false, result.errmsg);
                }

                return Ok(new
                {
                    items = await GetDraftsAsync(account),
                    message = "草稿新增成功：" + result.media_id
                });
            }
            catch (Exception ex)
            {
                return Ok(new { items = Array.Empty<JsonElement>() }, false, $"{ex.GetType().Name}: {ex.Message}");
            }
        }

        public async Task<IActionResult> OnPostDeleteAjaxAsync([FromBody] DraftDeleteRequest request)
        {
            if (request == null || request.AccountId <= 0 || string.IsNullOrWhiteSpace(request.MediaId))
            {
                return Ok(new { items = Array.Empty<JsonElement>() }, false,
                    WeixinManagerResource.Get("Mp.Draft.MediaIdRequired", "Draft parameters are incomplete."));
            }

            var account = await GetAccountAsync(request.AccountId);
            if (account == null)
            {
                return Ok(new { items = Array.Empty<JsonElement>() }, false,
                    WeixinManagerResource.Get("Mp.Draft.AccountMissing", "The official account was not found."));
            }

            try
            {
                await EnsureAccountRegisteredAsync(account);
                var result = await DraftApi.DeleteDraftAsync(account.AppId, request.MediaId);
                if (!string.Equals(result.errmsg, "ok", StringComparison.OrdinalIgnoreCase))
                {
                    return Ok(new { items = await GetDraftsAsync(account) }, false, result.errmsg);
                }

                return Ok(new
                {
                    items = await GetDraftsAsync(account),
                    message = WeixinManagerResource.Get("Mp.Draft.Deleted", "Draft deleted.")
                });
            }
            catch (Exception ex)
            {
                return Ok(new { items = Array.Empty<JsonElement>() }, false, $"{ex.GetType().Name}: {ex.Message}");
            }
        }

        public async Task<IActionResult> OnPostLoadAsync()
        {
            await LoadAsync(AccountId);
            await LoadDraftsAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostCreateAsync()
        {
            await LoadAsync(AccountId);
            var account = await _accounts.GetObjectAsync(z => z.Id == AccountId);
            if (account == null) { Error = "公众号配置不存在。"; return Page(); }
            if (string.IsNullOrWhiteSpace(Draft.title) || string.IsNullOrWhiteSpace(Draft.content) || string.IsNullOrWhiteSpace(Draft.thumb_media_id))
            {
                Error = "标题、正文和缩略图 media_id 为必填项。";
                await LoadDraftsAsync();
                return Page();
            }
            try
            {
                var draft = new Senparc.Weixin.MP.AdvancedAPIs.Draft.DraftJson.DraftModel
                {
                    title = Draft.title,
                    author = Draft.author,
                    digest = Draft.digest,
                    content = Draft.content,
                    content_source_url = Draft.content_source_url,
                    thumb_media_id = Draft.thumb_media_id,
                    show_cover_pic = Draft.show_cover_pic
                };
                var result = await DraftApi.AddDraftAsync(account.AppId, draft: draft);
                Message = string.IsNullOrEmpty(result.media_id) ? result.errmsg : "草稿新增成功：" + result.media_id;
            }
            catch (Exception ex)
            {
                Error = ex.GetType().Name;
            }
            await LoadDraftsAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostDeleteAsync()
        {
            await LoadAsync(AccountId);
            var account = await _accounts.GetObjectAsync(z => z.Id == AccountId);
            if (account == null) { Error = "公众号配置不存在。"; return Page(); }
            try
            {
                var result = await DraftApi.DeleteDraftAsync(account.AppId, MediaId);
                Message = result.errmsg == "ok" ? "草稿删除成功。" : result.errmsg;
            }
            catch (Exception ex)
            {
                Error = ex.GetType().Name;
            }
            await LoadDraftsAsync();
            return Page();
        }

        public string FormatTime(long unixSeconds)
            => unixSeconds <= 0 ? "" : DateTimeOffset.FromUnixTimeSeconds(unixSeconds).ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");

        private static Senparc.Weixin.MP.AdvancedAPIs.Draft.DraftJson.DraftModel ToSdkDraft(DraftModelValue draft)
            => new()
            {
                title = draft.title,
                author = draft.author,
                digest = draft.digest,
                content = draft.content,
                content_source_url = draft.content_source_url,
                thumb_media_id = draft.thumb_media_id,
                show_cover_pic = draft.show_cover_pic
            };

        private async Task<MpAccount> GetAccountAsync(int accountId)
            => await _accounts.GetObjectAsync(z => z.Id == accountId);

        private async Task<IReadOnlyList<JsonElement>> GetDraftsAsync(MpAccount account)
        {
            return await _gateway.GetDraftListAsync(account, 0, 20).ConfigureAwait(false);
        }

        private async Task EnsureAccountRegisteredAsync(MpAccount account)
        {
            if (!await Senparc.Weixin.MP.Containers.AccessTokenContainer.CheckRegisteredAsync(account.AppId).ConfigureAwait(false))
            {
                await _accounts.RegisterAccessTokenAsync(account).ConfigureAwait(false);
            }
        }

        private async Task LoadAsync(int accountId)
        {
            Accounts = await _accounts.GetObjectListAsync(0, 0, z => true, z => z.Id, OrderingType.Descending);
            if (AccountId == 0) AccountId = accountId > 0 ? accountId : (Accounts.Count > 0 ? Accounts[0].Id : 0);
        }

        private async Task LoadDraftsAsync()
        {
            var account = await _accounts.GetObjectAsync(z => z.Id == AccountId);
            if (account == null) return;
            try
            {
                await EnsureAccountRegisteredAsync(account);
                Items = await GetDraftsAsync(account);
            }
            catch (Exception ex)
            {
                Error = ex.GetType().Name;
            }
        }

        public sealed class DraftAjaxRequest
        {
            public int AccountId { get; set; }
            public DraftModelValue Draft { get; set; }
        }

        public sealed class DraftDeleteRequest
        {
            public int AccountId { get; set; }
            public string MediaId { get; set; }
        }
    }
}

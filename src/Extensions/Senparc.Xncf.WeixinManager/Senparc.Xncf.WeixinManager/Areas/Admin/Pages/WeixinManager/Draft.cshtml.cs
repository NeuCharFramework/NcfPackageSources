/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: Draft.cshtml.cs
    File description: Handles Weixin draft administration requests.

    Created by: Senparc - 20261217

    Modified by: Senparc - 20261218
    Change description: v1.1.0-preview.8 Add Weixin menu and page navigation management.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Service;
using Senparc.Weixin.MP.AdvancedAPIs;
using Senparc.Weixin.MP.AdvancedAPIs.Draft;
using Senparc.Weixin.MP.AdvancedAPIs.Draft.DraftJson;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager
{
    public class DraftModel : BaseAdminWeixinManagerModel
    {
        private readonly ServiceBase<MpAccount> _accounts;

        [BindProperty] public int AccountId { get; set; }
        [BindProperty] public string MediaId { get; set; }
        [BindProperty] public DraftModelValue Draft { get; set; } = new();
        public IReadOnlyList<MpAccount> Accounts { get; private set; } = Array.Empty<MpAccount>();
        public IReadOnlyList<DraftList_Item> Items { get; private set; } = Array.Empty<DraftList_Item>();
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

        public DraftModel(Lazy<XncfModuleService> xncfModuleService, ServiceBase<MpAccount> accounts) : base(xncfModuleService)
        {
            _accounts = accounts;
        }

        public async Task OnGetAsync(int accountId = 0) => await LoadAsync(accountId);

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
                var result = await DraftApi.GetDraftListAsync(account.AppId, 0, 20);
                Items = result?.item == null
                    ? Array.Empty<DraftList_Item>()
                    : result.item;
            }
            catch (Exception ex)
            {
                Error = ex.GetType().Name;
            }
        }
    }
}

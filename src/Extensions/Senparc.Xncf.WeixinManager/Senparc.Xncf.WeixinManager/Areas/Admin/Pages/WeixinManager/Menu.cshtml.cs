/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: Menu.cshtml.cs
    File description: Handles Weixin custom menu administration requests.

    Created by: Senparc - 20261217

    Modified by: Senparc - 20261218
    Change description: v1.1.0-preview.8 Add Weixin menu and page navigation management.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Service;
using Senparc.Weixin.MP.CommonAPIs;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager
{
    public class MenuModel : BaseAdminWeixinManagerModel
    {
        private readonly ServiceBase<MpAccount> _accounts;

        [BindProperty] public int AccountId { get; set; }
        [BindProperty] public string MenuJson { get; set; }
        public IReadOnlyList<MpAccount> Accounts { get; private set; } = Array.Empty<MpAccount>();
        public string Error { get; private set; }
        public string Message { get; private set; }

        public MenuModel(Lazy<XncfModuleService> xncfModuleService, ServiceBase<MpAccount> accounts) : base(xncfModuleService)
        {
            _accounts = accounts;
        }

        public async Task OnGetAsync(int accountId = 0) => await LoadAsync(accountId);

        public async Task<IActionResult> OnPostLoadAsync()
        {
            await LoadAsync(AccountId);
            var account = await _accounts.GetObjectAsync(z => z.Id == AccountId);
            if (account == null) { Error = "公众号配置不存在。"; return Page(); }
            try
            {
                var menu = CommonApi.GetMenu(account.AppId);
                MenuJson = menu == null ? "{}" : JsonConvert.SerializeObject(menu, Formatting.Indented);
            }
            catch (Exception ex)
            {
                Error = ex.GetType().Name;
            }
            return Page();
        }

        public async Task<IActionResult> OnPostSaveAsync()
        {
            await LoadAsync(AccountId);
            var account = await _accounts.GetObjectAsync(z => z.Id == AccountId);
            if (account == null) { Error = "公众号配置不存在。"; return Page(); }
            if (string.IsNullOrWhiteSpace(MenuJson)) { Error = "请输入菜单 JSON。"; return Page(); }
            try
            {
                var menu = JsonConvert.DeserializeObject<object>(MenuJson);
                var result = CommonApi.CreateMenu(account.AppId, menu);
                Message = result.errmsg == "ok" ? "菜单发布成功。" : result.errmsg;
            }
            catch (Exception ex)
            {
                Error = ex.GetType().Name;
            }
            return Page();
        }

        public async Task<IActionResult> OnPostDeleteAsync()
        {
            await LoadAsync(AccountId);
            var account = await _accounts.GetObjectAsync(z => z.Id == AccountId);
            if (account == null) { Error = "公众号配置不存在。"; return Page(); }
            try
            {
                var result = CommonApi.DeleteMenu(account.AppId);
                Message = result.errmsg == "ok" ? "菜单删除成功。" : result.errmsg;
            }
            catch (Exception ex)
            {
                Error = ex.GetType().Name;
            }
            return Page();
        }

        private async Task LoadAsync(int accountId)
        {
            Accounts = await _accounts.GetObjectListAsync(0, 0, z => true, z => z.Id, OrderingType.Descending);
            if (AccountId == 0) AccountId = accountId > 0 ? accountId : (Accounts.Count > 0 ? Accounts[0].Id : 0);
        }
    }
}

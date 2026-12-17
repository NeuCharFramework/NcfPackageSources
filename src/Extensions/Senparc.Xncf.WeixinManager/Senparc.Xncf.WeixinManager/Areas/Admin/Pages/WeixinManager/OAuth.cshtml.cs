/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: OAuth.cshtml.cs
    File description: Handles Weixin OAuth administration requests.

    Created by: Senparc - 20261217

    Modified by: Senparc - 20261218
    Change description: v1.1.0-preview.8 Add Weixin menu and page navigation management.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Service;
using Senparc.Weixin.MP;
using Senparc.Weixin.MP.AdvancedAPIs;
using Senparc.Weixin.MP.AdvancedAPIs.OAuth;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager
{
    public class OAuthModel : BaseAdminWeixinManagerModel
    {
        private readonly ServiceBase<MpAccount> _accounts;

        [BindProperty] public int AccountId { get; set; }
        [BindProperty] public string RedirectUrl { get; set; }
        [BindProperty] public string Scope { get; set; } = "snsapi_base";
        [BindProperty] public string Code { get; set; }
        public IReadOnlyList<MpAccount> Accounts { get; private set; } = Array.Empty<MpAccount>();
        public string AuthorizeUrl { get; private set; }
        public OAuthUserInfo OAuthUser { get; private set; }
        public string Error { get; private set; }

        public OAuthModel(Lazy<XncfModuleService> xncfModuleService, ServiceBase<MpAccount> accounts) : base(xncfModuleService)
        {
            _accounts = accounts;
        }

        public async Task OnGetAsync(int accountId = 0)
        {
            await LoadAsync(accountId);
        }

        public async Task<IActionResult> OnPostBuildAsync()
        {
            await LoadAsync(AccountId);
            var account = await _accounts.GetObjectAsync(z => z.Id == AccountId);
            if (account == null) { Error = "公众号配置不存在。"; return Page(); }
            if (string.IsNullOrWhiteSpace(RedirectUrl)) { Error = "请填写回调地址。"; return Page(); }

            var scope = Scope == "snsapi_userinfo" ? OAuthScope.snsapi_userinfo : OAuthScope.snsapi_base;
            AuthorizeUrl = OAuthApi.GetAuthorizeUrl(account.AppId, RedirectUrl, $"ncf-{AccountId}-{Guid.NewGuid():N}", scope);
            return Page();
        }

        public async Task<IActionResult> OnPostExchangeAsync()
        {
            await LoadAsync(AccountId);
            if (string.IsNullOrWhiteSpace(Code)) { Error = "请填写回调 code。"; return Page(); }
            var account = await _accounts.GetObjectAsync(z => z.Id == AccountId);
            if (account == null) { Error = "公众号配置不存在。"; return Page(); }

            try
            {
                var token = await OAuthApi.GetAccessTokenAsync(account.AppId, account.AppSecret, Code);
                if (Scope == "snsapi_userinfo" && !string.IsNullOrEmpty(token?.openid))
                {
                    OAuthUser = await OAuthApi.GetUserInfoAsync(token.access_token, token.openid);
                }
                else
                {
                    OAuthUser = new OAuthUserInfo { openid = token?.openid };
                }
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

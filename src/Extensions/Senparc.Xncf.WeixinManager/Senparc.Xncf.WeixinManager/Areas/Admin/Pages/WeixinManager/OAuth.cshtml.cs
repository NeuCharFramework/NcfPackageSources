/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: OAuth.cshtml.cs
    File description: Handles Weixin OAuth administration requests.

    Created by: Senparc - 20261217

    Modified by: Senparc - 20261218
    Change description: v1.1.0-preview.8 Add Weixin menu and page navigation management.

    Modified by: Senparc - 20261224
    Change description: Add shared AJAX handlers for OAuth URL generation and code exchange.

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Service;
using Senparc.Weixin.MP;
using Senparc.Weixin.MP.AdvancedAPIs;
using Senparc.Weixin.MP.AdvancedAPIs.OAuth;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager
{
    public class OAuthModel : BaseAdminWeixinManagerModel
    {
        private readonly MpAccountService _accounts;
        private readonly WeixinOfficialAccountGateway _gateway;

        [BindProperty] public int AccountId { get; set; }
        [BindProperty] public string RedirectUrl { get; set; }
        [BindProperty] public string Scope { get; set; } = "snsapi_base";
        [BindProperty] public string Code { get; set; }
        public IReadOnlyList<MpAccount> Accounts { get; private set; } = Array.Empty<MpAccount>();
        public string AuthorizeUrl { get; private set; }
        public OAuthUserInfo OAuthUser { get; private set; }
        public string Error { get; private set; }

        public OAuthModel(Lazy<XncfModuleService> xncfModuleService, MpAccountService accounts, WeixinOfficialAccountGateway gateway) : base(xncfModuleService)
        {
            _accounts = accounts;
            _gateway = gateway;
        }

        public async Task<IActionResult> OnPostShortUrlAjaxAsync([FromBody] ShortUrlRequest request)
        {
            if (request == null || request.AccountId <= 0 || string.IsNullOrWhiteSpace(request.LongUrl))
            {
                return Ok(new { shortUrl = string.Empty }, false, WeixinManagerResource.Get("OAuth.LongUrlRequired", "Enter a long URL."));
            }

            var account = await _accounts.GetObjectAsync(z => z.Id == request.AccountId && z.Enabled);
            if (account == null)
            {
                return Ok(new { shortUrl = string.Empty }, false, WeixinManagerResource.Format(
                    "Account.ConfigurationNotFound",
                    "Official account configuration was not found: {0}",
                    request.AccountId));
            }

            try
            {
                var result = await _gateway.ShortenUrlAsync(account, request.LongUrl.Trim()).ConfigureAwait(false);
                if (!result.Success)
                {
                    return Ok(new { shortUrl = string.Empty }, false, result.ErrorMessage ?? WeixinManagerResource.Get("OAuth.ShortUrlFailed", "Failed to shorten the URL."));
                }

                return Ok(new { shortUrl = result.Value });
            }
            catch (Exception ex)
            {
                return Ok(new { shortUrl = string.Empty }, false, ex.Message);
            }
        }

        public sealed class ShortUrlRequest
        {
            public int AccountId { get; set; }
            public string LongUrl { get; set; }
        }

        public async Task OnGetAsync(int accountId = 0)
        {
            await LoadAsync(accountId);
        }

        public async Task<IActionResult> OnPostBuildAjaxAsync([FromBody] OAuthBuildRequest request)
        {
            if (request == null || request.AccountId <= 0)
            {
                return Ok(new { authorizeUrl = string.Empty }, false, "公众号配置不存在。");
            }

            var account = await _accounts.GetObjectAsync(z => z.Id == request.AccountId);
            if (account == null)
            {
                return Ok(new { authorizeUrl = string.Empty }, false, "公众号配置不存在。");
            }

            if (string.IsNullOrWhiteSpace(request.RedirectUrl))
            {
                return Ok(new { authorizeUrl = string.Empty }, false, "请填写回调地址。");
            }

            try
            {
                var scope = request.Scope == "snsapi_userinfo" ? OAuthScope.snsapi_userinfo : OAuthScope.snsapi_base;
                var authorizeUrl = OAuthApi.GetAuthorizeUrl(account.AppId, request.RedirectUrl,
                    $"ncf-{request.AccountId}-{Guid.NewGuid():N}", scope);
                return Ok(new { authorizeUrl });
            }
            catch (Exception ex)
            {
                return Ok(new { authorizeUrl = string.Empty }, false, $"{ex.GetType().Name}: {ex.Message}");
            }
        }

        public async Task<IActionResult> OnPostExchangeAjaxAsync([FromBody] OAuthExchangeRequest request)
        {
            if (request == null || request.AccountId <= 0)
            {
                return Ok(new { user = (OAuthUserInfo)null }, false, "公众号配置不存在。");
            }

            if (string.IsNullOrWhiteSpace(request.Code))
            {
                return Ok(new { user = (OAuthUserInfo)null }, false, "请填写回调 code。");
            }

            var account = await _accounts.GetObjectAsync(z => z.Id == request.AccountId);
            if (account == null)
            {
                return Ok(new { user = (OAuthUserInfo)null }, false, "公众号配置不存在。");
            }

            try
            {
                var credentials = _accounts.GetCredentials(account);
                var token = await OAuthApi.GetAccessTokenAsync(credentials.AppId, credentials.AppSecret, request.Code);
                OAuthUserInfo user;
                if (request.Scope == "snsapi_userinfo" && !string.IsNullOrEmpty(token?.openid))
                {
                    user = await OAuthApi.GetUserInfoAsync(token.access_token, token.openid);
                }
                else
                {
                    user = new OAuthUserInfo { openid = token?.openid };
                }

                return Ok(new { user });
            }
            catch (Exception ex)
            {
                return Ok(new { user = (OAuthUserInfo)null }, false, $"{ex.GetType().Name}: {ex.Message}");
            }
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
                var credentials = _accounts.GetCredentials(account);
                var token = await OAuthApi.GetAccessTokenAsync(credentials.AppId, credentials.AppSecret, Code);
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

        public sealed class OAuthBuildRequest
        {
            public int AccountId { get; set; }
            public string RedirectUrl { get; set; }
            public string Scope { get; set; }
        }

        public sealed class OAuthExchangeRequest
        {
            public int AccountId { get; set; }
            public string Code { get; set; }
            public string Scope { get; set; }
        }
    }
}

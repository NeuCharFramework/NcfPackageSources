/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: Authorization.cshtml.cs
    File description: Open Platform operator authorization page model.

    Created by: Senparc - 20261226

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Service;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager.OpenPlatform
{
    public sealed class AuthorizationModel : BaseAdminWeixinManagerModel
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinOpenPlatformService _openPlatform;
        private readonly WeixinOpenPlatformAuthorizerService _openPlatformAuthorizers;

        public AuthorizationModel(
            Lazy<XncfModuleService> xncfModuleService,
            WeixinPlatformAccountService accounts,
            WeixinOpenPlatformService openPlatform,
            WeixinOpenPlatformAuthorizerService openPlatformAuthorizers) : base(xncfModuleService)
        {
            _accounts = accounts;
            _openPlatform = openPlatform;
            _openPlatformAuthorizers = openPlatformAuthorizers;
        }

        public IReadOnlyList<WeixinPlatformAccountDto> Accounts { get; private set; } =
            Array.Empty<WeixinPlatformAccountDto>();

        public int AccountId { get; private set; }
        public IReadOnlyList<WeixinOpenPlatformAuthorizer> Authorizers { get; private set; } =
            Array.Empty<WeixinOpenPlatformAuthorizer>();

        public async Task OnGetAsync(int accountId = 0)
        {
            Accounts = (await _accounts.GetDtosAsync().ConfigureAwait(false))
                .Where(z => z.PlatformType == Senparc.Weixin.PlatformType.Open)
                .ToList();
            AccountId = accountId > 0
                ? accountId
                : Accounts.FirstOrDefault()?.Id ?? 0;
            if (AccountId > 0)
            {
                Authorizers = await _openPlatformAuthorizers
                    .GetEnabledAsync(AccountId).ConfigureAwait(false);
            }
        }

        public async Task<IActionResult> OnPostBuildPreAuthAjaxAsync(
            [FromBody] BuildAuthorizationRequest request)
        {
            if (request == null || request.AccountId <= 0)
            {
                return Ok(new { }, false, "A configured Open Platform account is required.");
            }

            try
            {
                var result = await _openPlatform.CreateAuthorizationUrlAsync(
                    request.AccountId,
                    request.ComponentVerifyTicket,
                    request.RedirectUrl,
                    User?.Identity?.Name).ConfigureAwait(false);
                return Ok(new
                {
                    accountId = result.AccountId,
                    accountName = result.AccountName,
                    componentAppId = result.ComponentAppId,
                    authorizationUrl = result.AuthorizationUrl,
                    createdAt = result.CreatedAt
                });
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostImportAuthorizerAjaxAsync(
            [FromBody] ImportAuthorizerRequest request)
        {
            if (request == null || request.AccountId <= 0)
            {
                return Ok(new { }, false, "A configured Open Platform account is required.");
            }

            try
            {
                var result = await _openPlatform.CompleteAuthorizationAsync(
                    request.AccountId,
                    request.ComponentVerifyTicket,
                    request.AuthorizationCode,
                    User?.Identity?.Name).ConfigureAwait(false);
                return Ok(new
                {
                    id = result.Id,
                    authorizerAppId = result.AuthorizerAppId,
                    nickName = result.NickName,
                    lastSyncedAt = result.LastSyncedAt
                });
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public sealed class BuildAuthorizationRequest
        {
            public int AccountId { get; set; }
            public string ComponentVerifyTicket { get; set; }
            public string RedirectUrl { get; set; }
        }

        public sealed class ImportAuthorizerRequest
        {
            public int AccountId { get; set; }
            public string ComponentVerifyTicket { get; set; }
            public string AuthorizationCode { get; set; }
        }
    }
}

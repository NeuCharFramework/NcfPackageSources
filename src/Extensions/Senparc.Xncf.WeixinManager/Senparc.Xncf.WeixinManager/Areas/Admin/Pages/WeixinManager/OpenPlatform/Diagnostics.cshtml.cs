/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Diagnostics.cshtml.cs
    File description: Open Platform authorized-app domain diagnostics page model.

    Created by: Senparc - 20261227

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Service;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using Senparc.Xncf.WeixinManager.Domain.Services;
using Senparc.Xncf.WeixinManager.Domain.Services.OpenPlatform;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager.OpenPlatform
{
    public sealed class DiagnosticsModel : BaseAdminWeixinManagerModel
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinOpenPlatformAuthorizerService _authorizers;
        private readonly WeixinOpenPlatformDiagnosticsService _diagnostics;

        public DiagnosticsModel(
            Lazy<XncfModuleService> xncfModuleService,
            WeixinPlatformAccountService accounts,
            WeixinOpenPlatformAuthorizerService authorizers,
            WeixinOpenPlatformDiagnosticsService diagnostics)
            : base(xncfModuleService)
        {
            _accounts = accounts;
            _authorizers = authorizers;
            _diagnostics = diagnostics;
        }

        public IReadOnlyList<WeixinPlatformAccountDto> Accounts { get; private set; } =
            Array.Empty<WeixinPlatformAccountDto>();

        public IReadOnlyList<WeixinOpenPlatformAuthorizer> Authorizers { get; private set; } =
            Array.Empty<WeixinOpenPlatformAuthorizer>();

        public int AccountId { get; private set; }
        public int AuthorizerId { get; private set; }

        public async Task OnGetAsync(int accountId = 0, int authorizerId = 0)
        {
            Accounts = (await _accounts.GetDtosAsync().ConfigureAwait(false))
                .Where(z => z.PlatformType == Senparc.Weixin.PlatformType.Open && z.Enabled)
                .ToList();
            AccountId = Accounts.Any(z => z.Id == accountId)
                ? accountId
                : Accounts.FirstOrDefault()?.Id ?? 0;
            if (AccountId <= 0)
            {
                return;
            }

            Authorizers = (await _authorizers.GetEnabledPageAsync(
                    AccountId,
                    1,
                    100)
                .ConfigureAwait(false)).ToList();
            AuthorizerId = Authorizers.Any(z => z.Id == authorizerId)
                ? authorizerId
                : Authorizers.FirstOrDefault()?.Id ?? 0;
        }

        public async Task<IActionResult> OnGetAjaxAsync(
            int accountId,
            int authorizerId)
        {
            if (accountId <= 0 || authorizerId <= 0)
            {
                return Ok(new { }, false,
                    "A configured Open Platform account and authorized app are required.");
            }

            try
            {
                var result = await _diagnostics.GetDomainDiagnosticsAsync(
                        accountId,
                        authorizerId,
                        User?.Identity?.Name)
                    .ConfigureAwait(false);
                return Ok(new
                {
                    accountId = result.AccountId,
                    accountName = result.AccountName,
                    authorizerId = result.AuthorizerId,
                    authorizerAppId = result.AuthorizerAppId,
                    authorizerName = result.AuthorizerName,
                    principalName = result.PrincipalName,
                    accessTokenExpiresAt = result.AccessTokenExpiresAt,
                    accessTokenRefreshed = result.AccessTokenRefreshed,
                    requestDomains = result.RequestDomains,
                    webSocketDomains = result.WebSocketDomains,
                    uploadDomains = result.UploadDomains,
                    downloadDomains = result.DownloadDomains,
                    udpDomains = result.UdpDomains,
                    tcpDomains = result.TcpDomains,
                    webViewDomains = result.WebViewDomains,
                    icpStatus = result.IcpStatus,
                    icpAvailable = result.IcpAvailable,
                    icpSmsVerifyStatus = result.IcpSmsVerifyStatus,
                    icpIsCanceling = result.IcpIsCanceling,
                    icpAuditCount = result.IcpAuditCount,
                    icpOrderAppletCount = result.IcpOrderAppletCount,
                    icpOrderAppletNames = result.IcpOrderAppletNames,
                    icpBlockers = result.IcpBlockers,
                    apiEvidence = result.ApiEvidence,
                    retrievedAt = result.RetrievedAt
                });
            }
            catch (Exception)
            {
                return Ok(new { }, false,
                    "Open Platform domain/ICP diagnostics failed. See the audit entry for the safe failure code.");
            }
        }
    }
}

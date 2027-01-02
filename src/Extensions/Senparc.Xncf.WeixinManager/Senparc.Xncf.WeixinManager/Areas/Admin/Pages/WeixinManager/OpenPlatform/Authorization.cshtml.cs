/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Authorization.cshtml.cs
    File description: Open Platform operator authorization page model.

    Created by: Senparc - 20261226

    Modified by: Senparc - 20261227
    Change description: Use verified callback credentials and refresh persisted authorizers.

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
        public const int DefaultAuthorizerPageSize = 25;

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
        public int PageIndex { get; private set; } = 1;
        public int PageSize { get; private set; } = DefaultAuthorizerPageSize;
        public int PageCount { get; private set; }
        public int TotalCount { get; private set; }
        public IReadOnlyList<WeixinOpenPlatformAuthorizer> Authorizers { get; private set; } =
            Array.Empty<WeixinOpenPlatformAuthorizer>();

        public async Task OnGetAsync(int accountId = 0, int pageIndex = 1)
        {
            Accounts = (await _accounts.GetDtosAsync().ConfigureAwait(false))
                .Where(z => z.PlatformType == Senparc.Weixin.PlatformType.Open)
                .ToList();
            AccountId = Accounts.Any(z => z.Id == accountId)
                ? accountId
                : Accounts.FirstOrDefault()?.Id ?? 0;
            if (AccountId > 0)
            {
                var page = await _openPlatformAuthorizers.GetEnabledPageAsync(
                    AccountId,
                    pageIndex,
                    PageSize).ConfigureAwait(false);
                PageIndex = page.PageIndex;
                PageCount = page.PageCount;
                TotalCount = page.TotalCount;
                Authorizers = page.ToList();
            }
        }

        public async Task<IActionResult> OnGetAuthorizersAjaxAsync(
            int accountId,
            int pageIndex = 1,
            int pageSize = DefaultAuthorizerPageSize)
        {
            if (accountId <= 0)
            {
                return Ok(new { }, false, "A configured Open Platform account is required.");
            }

            try
            {
                var account = await _accounts.GetObjectAsync(
                    z => z.Id == accountId
                         && z.PlatformType == Senparc.Weixin.PlatformType.Open)
                    .ConfigureAwait(false);
                if (account == null)
                {
                    return Ok(new { }, false, "The Open Platform account was not found.");
                }

                var page = await _openPlatformAuthorizers.GetEnabledPageAsync(
                    accountId,
                    pageIndex,
                    pageSize).ConfigureAwait(false);
                return Ok(new
                {
                    items = page.Select(ToClientItem).ToList(),
                    pageIndex = page.PageIndex,
                    pageCount = page.PageCount,
                    totalCount = page.TotalCount,
                    pageSize = Math.Clamp(pageSize, 1, 100)
                });
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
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

        public async Task<IActionResult> OnPostRefreshAuthorizersAjaxAsync(
            [FromBody] RefreshAuthorizersRequest request)
        {
            if (request == null || request.AccountId <= 0)
            {
                return Ok(new { }, false, "A configured Open Platform account is required.");
            }

            try
            {
                var result = await _openPlatform.RefreshAuthorizersAsync(
                    request.AccountId,
                    User?.Identity?.Name).ConfigureAwait(false);
                return Ok(new
                {
                    listedCount = result.ListedCount,
                    refreshedCount = result.RefreshedCount,
                    completedAt = result.CompletedAt
                });
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostAuthorizerInfoAjaxAsync(
            [FromBody] AuthorizerRequest request)
        {
            if (request == null || request.AccountId <= 0 || request.AuthorizerId <= 0)
            {
                return Ok(new { }, false, "A valid Open Platform account and authorized app are required.");
            }

            try
            {
                var result = await _openPlatform.GetAuthorizerInfoAsync(
                    request.AccountId,
                    request.AuthorizerId,
                    User?.Identity?.Name).ConfigureAwait(false);
                return Ok(new
                {
                    id = result.Id,
                    authorizerAppId = result.AuthorizerAppId,
                    nickName = result.NickName,
                    principalName = result.PrincipalName,
                    serviceTypeInfo = result.ServiceTypeInfo,
                    funcInfoJson = result.FuncInfoJson,
                    accessTokenExpiresAt = result.AccessTokenExpiresAt,
                    lastSyncedAt = result.LastSyncedAt
                });
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostRefreshAuthorizerAjaxAsync(
            [FromBody] AuthorizerRequest request)
        {
            if (request == null || request.AccountId <= 0 || request.AuthorizerId <= 0)
            {
                return Ok(new { }, false, "A valid Open Platform account and authorized app are required.");
            }

            try
            {
                var result = await _openPlatform.RefreshAuthorizerAsync(
                    request.AccountId,
                    request.AuthorizerId,
                    User?.Identity?.Name).ConfigureAwait(false);
                return Ok(new
                {
                    id = result.Id,
                    authorizerAppId = result.AuthorizerAppId,
                    nickName = result.NickName,
                    accessTokenExpiresAt = result.AccessTokenExpiresAt,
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
            public string RedirectUrl { get; set; }
        }

        public sealed class ImportAuthorizerRequest
        {
            public int AccountId { get; set; }
            public string AuthorizationCode { get; set; }
        }

        public sealed class RefreshAuthorizersRequest
        {
            public int AccountId { get; set; }
        }

        public sealed class AuthorizerRequest
        {
            public int AccountId { get; set; }
            public int AuthorizerId { get; set; }
        }

        private static object ToClientItem(WeixinOpenPlatformAuthorizer item)
            => new
            {
                id = item.Id,
                authorizerAppId = item.AuthorizerAppId,
                nickName = item.NickName,
                principalName = item.PrincipalName,
                serviceTypeInfo = item.ServiceTypeInfo,
                accessTokenExpiresAt = item.AccessTokenExpiresAt,
                lastSyncedAt = item.LastSyncedAt
            };
    }
}

/*----------------------------------------------------------------
    Copyright (C) 2027 Senparc
    File name: Cloud.cshtml.cs
    File description: Open Platform CloudBase query page.
    Created by: Senparc - 20261231

    Modified by: Senparc - 20261231
    Change description: v1.1.2-preview.12 Add the Open Platform cloud query page.

    Modified by: Senparc - 20270101
    Change description: v1.1.2-preview.13 Reload authorized Mini Programs when changing accounts.

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Service;
using Senparc.Weixin;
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
    public sealed class CloudModel : BaseAdminWeixinManagerModel
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinOpenPlatformAuthorizerService _authorizers;
        private readonly WeixinOpenPlatformCloudService _cloud;

        public IReadOnlyList<WeixinPlatformAccountDto> Accounts { get; private set; } =
            Array.Empty<WeixinPlatformAccountDto>();
        public IReadOnlyList<WeixinOpenPlatformAuthorizer> Authorizers { get; private set; } =
            Array.Empty<WeixinOpenPlatformAuthorizer>();
        public int AccountId { get; private set; }
        public int AuthorizerId { get; private set; }
        public IReadOnlyList<OpenPlatformCloudOperation> Operations =>
            WeixinOpenPlatformCloudService.Operations;

        public CloudModel(
            Lazy<XncfModuleService> xncfModuleService,
            WeixinPlatformAccountService accounts,
            WeixinOpenPlatformAuthorizerService authorizers,
            WeixinOpenPlatformCloudService cloud)
            : base(xncfModuleService)
        {
            _accounts = accounts;
            _authorizers = authorizers;
            _cloud = cloud;
        }

        public async Task OnGetAsync(int accountId = 0, int authorizerId = 0)
        {
            Accounts = (await _accounts.GetDtosAsync().ConfigureAwait(false))
                .Where(z => z.PlatformType == PlatformType.Open && z.Enabled)
                .ToList();
            AccountId = Accounts.Any(z => z.Id == accountId)
                ? accountId
                : Accounts.FirstOrDefault()?.Id ?? 0;
            if (AccountId <= 0) return;
            Authorizers = (await _authorizers.GetEnabledPageAsync(AccountId, 1, 100)
                .ConfigureAwait(false)).ToList();
            AuthorizerId = Authorizers.Any(z => z.Id == authorizerId)
                ? authorizerId
                : Authorizers.FirstOrDefault()?.Id ?? 0;
        }

        public async Task<IActionResult> OnGetAuthorizersAjaxAsync(int accountId)
        {
            if (accountId <= 0) return Ok(new { }, false, WeixinManagerResource.Get("OpenPlatform.CloudInvalid"));
            var account = await _accounts.GetObjectAsync(
                    item => item.Id == accountId && item.PlatformType == PlatformType.Open && item.Enabled)
                .ConfigureAwait(false);
            if (account == null) return Ok(new { }, false, WeixinManagerResource.Get("OpenPlatform.CloudInvalid"));

            var authorizers = await _authorizers.GetEnabledPageAsync(accountId, 1, 100).ConfigureAwait(false);
            return Ok(new
            {
                items = authorizers.Select(item => new
                {
                    id = item.Id,
                    authorizerAppId = item.AuthorizerAppId,
                    nickName = item.NickName
                }).ToArray()
            });
        }

        public async Task<IActionResult> OnPostQueryAjaxAsync([FromBody] OpenPlatformCloudQuery request)
        {
            var identity = User?.Identity;
            if (identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(identity.Name)
                || XncfRegister is not Register)
            {
                return Forbid();
            }

            if (request == null)
            {
                return Ok(new { }, false, WeixinManagerResource.Get("OpenPlatform.CloudInvalid"));
            }

            var result = await _cloud.QueryAsync(request, identity.Name).ConfigureAwait(false);
            return result.ErrorCode == null
                ? Ok(new { summary = result.Summary })
                : Ok(new { errorCode = result.ErrorCode }, false,
                    WeixinManagerResource.Get("OpenPlatform.CloudFailed") + " (" + result.ErrorCode + ")");
        }
    }
}

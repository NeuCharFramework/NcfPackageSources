/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Diagnostics.cshtml.cs
    File description: Mini Program operator diagnostics page.

    Created by: Senparc - 20261226

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Service;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.WeixinManager.Domain.Services;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager.MiniProgram
{
    public sealed class DiagnosticsModel : BaseAdminWeixinManagerModel
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinMiniProgramService _miniPrograms;

        public IReadOnlyList<WeixinPlatformAccountDto> Accounts { get; private set; } =
            Array.Empty<WeixinPlatformAccountDto>();
        public int AccountId { get; private set; }

        public DiagnosticsModel(
            Lazy<XncfModuleService> xncfModuleService,
            WeixinPlatformAccountService accounts,
            WeixinMiniProgramService miniPrograms) : base(xncfModuleService)
        {
            _accounts = accounts;
            _miniPrograms = miniPrograms;
        }

        public async Task OnGetAsync(int accountId = 0)
        {
            Accounts = (await _accounts.GetDtosAsync().ConfigureAwait(false))
                .Where(z => z.PlatformType == Senparc.Weixin.PlatformType.WxOpen)
                .ToList();
            AccountId = accountId > 0
                ? accountId
                : Accounts.FirstOrDefault()?.Id ?? 0;
        }

        public async Task<IActionResult> OnGetAjaxAsync(int accountId)
        {
            try
            {
                var result = await _miniPrograms.GetDiagnosticsAsync(
                    accountId, User?.Identity?.Name).ConfigureAwait(false);
                return Ok(new
                {
                    accountId = result.AccountId,
                    accountName = result.AccountName,
                    appId = result.AppId,
                    versionData = result.VersionData,
                    domainData = result.DomainData,
                    checkedAt = result.CheckedAt
                });
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }
    }
}

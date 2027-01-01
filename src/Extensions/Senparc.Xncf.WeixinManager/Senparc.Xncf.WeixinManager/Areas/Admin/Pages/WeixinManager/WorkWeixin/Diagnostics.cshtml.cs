/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Diagnostics.cshtml.cs
    File description: Administrative WeCom directory diagnostics page.

    Created by: Senparc - 20261226

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Service;
using Senparc.Weixin;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager.WorkWeixin
{
    public sealed class DiagnosticsModel : BaseAdminWeixinManagerModel
    {
        private readonly WeixinWorkDiagnosticsService _diagnostics;
        private readonly WeixinPlatformAccountService _accounts;

        public WeixinPlatformAccountDto[] Accounts { get; private set; } =
            Array.Empty<WeixinPlatformAccountDto>();
        public int AccountId { get; private set; }

        public DiagnosticsModel(
            Lazy<XncfModuleService> xncfModuleService,
            WeixinPlatformAccountService accounts,
            WeixinWorkDiagnosticsService diagnostics) : base(xncfModuleService)
        {
            _accounts = accounts;
            _diagnostics = diagnostics;
        }

        public async Task OnGetAsync(int accountId = 0)
        {
            Accounts = (await _accounts.GetDtosAsync().ConfigureAwait(false))
                .Where(z => z.PlatformType == PlatformType.Work)
                .ToArray();
            AccountId = accountId > 0
                ? accountId
                : Accounts.FirstOrDefault()?.Id ?? 0;
        }

        public async Task<IActionResult> OnGetAjaxAsync(int accountId)
        {
            try
            {
                var result = await _diagnostics.GetDiagnosticsAsync(
                    accountId, User?.Identity?.Name).ConfigureAwait(false);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }
    }
}

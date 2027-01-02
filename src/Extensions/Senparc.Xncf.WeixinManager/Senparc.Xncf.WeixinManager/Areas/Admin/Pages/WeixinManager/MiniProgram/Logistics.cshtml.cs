/*----------------------------------------------------------------
    Copyright (C) 2027 Senparc
    File name: Logistics.cshtml.cs
    File description: Mini Program logistics query page.
    Created by: Senparc - 20261231

    Modified by: Senparc - 20261231
    Change description: v1.1.2-preview.12 Add the Mini Program logistics query page.

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Service;
using Senparc.Weixin;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager.MiniProgram
{
    public sealed class LogisticsModel : BaseAdminWeixinManagerModel
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinMiniProgramLogisticsService _logistics;

        public IReadOnlyList<WeixinPlatformAccountDto> Accounts { get; private set; } =
            Array.Empty<WeixinPlatformAccountDto>();
        public int AccountId { get; private set; }
        public IReadOnlyList<MiniProgramLogisticsOperation> Operations =>
            WeixinMiniProgramLogisticsService.Operations;

        public LogisticsModel(
            Lazy<XncfModuleService> xncfModuleService,
            WeixinPlatformAccountService accounts,
            WeixinMiniProgramLogisticsService logistics)
            : base(xncfModuleService)
        {
            _accounts = accounts;
            _logistics = logistics;
        }

        public async Task OnGetAsync(int accountId = 0)
        {
            Accounts = (await _accounts.GetDtosAsync().ConfigureAwait(false))
                .Where(z => z.PlatformType == PlatformType.WxOpen && z.Enabled)
                .ToList();
            AccountId = Accounts.Any(z => z.Id == accountId)
                ? accountId
                : Accounts.FirstOrDefault()?.Id ?? 0;
        }

        public async Task<IActionResult> OnPostQueryAjaxAsync([FromBody] MiniProgramLogisticsQuery request)
        {
            var identity = User?.Identity;
            if (identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(identity.Name)
                || XncfRegister is not Register)
            {
                return Forbid();
            }

            if (request == null)
            {
                return Ok(new { }, false, WeixinManagerResource.Get("MiniProgram.LogisticsInvalid"));
            }

            var result = await _logistics.QueryAsync(request, identity.Name).ConfigureAwait(false);
            return result.ErrorCode == null
                ? Ok(new { summary = result.Summary })
                : Ok(new { errorCode = result.ErrorCode }, false,
                    WeixinManagerResource.Get("MiniProgram.LogisticsFailed") + " (" + result.ErrorCode + ")");
        }
    }
}

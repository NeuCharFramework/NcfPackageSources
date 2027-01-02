/*----------------------------------------------------------------
    Copyright (C) 2027 Senparc
    File name: MpCommerce.cshtml.cs
    File description: Official-account card, invoice and merchant query page.
    Created by: Senparc - 20261231

    Modified by: Senparc - 20261231
    Change description: v1.1.2-preview.12 Add the official-account commerce query page.

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Service;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager
{
    public sealed class MpCommerceModel : BaseAdminWeixinManagerModel
    {
        private readonly MpAccountService _accounts;
        private readonly WeixinMpCommerceService _commerce;

        public IReadOnlyList<MpAccount> Accounts { get; private set; } = Array.Empty<MpAccount>();
        public int AccountId { get; private set; }
        public IReadOnlyList<MpCommerceOperation> Operations => WeixinMpCommerceService.Operations;

        public MpCommerceModel(
            Lazy<XncfModuleService> xncfModuleService,
            MpAccountService accounts,
            WeixinMpCommerceService commerce)
            : base(xncfModuleService)
        {
            _accounts = accounts;
            _commerce = commerce;
        }

        public async Task OnGetAsync(int accountId = 0)
        {
            Accounts = await _accounts.GetObjectListAsync(
                    0, 0, account => account.Enabled, account => account.Id, OrderingType.Descending)
                .ConfigureAwait(false);
            AccountId = accountId > 0 ? accountId : Accounts.FirstOrDefault()?.Id ?? 0;
        }

        public async Task<IActionResult> OnPostQueryAjaxAsync([FromBody] MpCommerceQuery request)
        {
            var identity = User?.Identity;
            if (identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(identity.Name)
                || XncfRegister is not Register)
            {
                return Forbid();
            }

            if (request == null)
            {
                return Ok(new { }, false, WeixinManagerResource.Get("MpCommerce.Invalid"));
            }

            var result = await _commerce.QueryAsync(request, identity.Name).ConfigureAwait(false);
            return result.ErrorCode == null
                ? Ok(new { summary = result.Summary })
                : Ok(new { errorCode = result.ErrorCode }, false,
                    WeixinManagerResource.Get("MpCommerce.Failed") + " (" + result.ErrorCode + ")");
        }
    }
}

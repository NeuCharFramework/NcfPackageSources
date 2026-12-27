/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: Bills.cshtml.cs
    File description: Administrative WeChat Pay trade and fundflow bill downloads.

    Created by: Senparc - 20261227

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

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager.Payment
{
    public sealed class BillsModel : BaseAdminWeixinManagerModel
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinPaymentBillService _bills;

        public WeixinPlatformAccountDto[] Accounts { get; private set; }
            = Array.Empty<WeixinPlatformAccountDto>();

        public int AccountId { get; private set; }

        public BillsModel(
            Lazy<XncfModuleService> xncfModuleService,
            WeixinPlatformAccountService accounts,
            WeixinPaymentBillService bills)
            : base(xncfModuleService)
        {
            _accounts = accounts;
            _bills = bills;
        }

        public async Task OnGetAsync(int accountId = 0)
        {
            Accounts = (await _accounts.GetDtosAsync().ConfigureAwait(false))
                .Where(z => z.PlatformType == PlatformType.TenPayV3 && z.Enabled)
                .ToArray();
            AccountId = Accounts.Any(z => z.Id == accountId)
                ? accountId
                : Accounts.FirstOrDefault()?.Id ?? 0;
        }

        public async Task<IActionResult> OnGetDownloadAsync(
            int accountId,
            string billDate,
            string billKind,
            string billType)
        {
            try
            {
                var result = await _bills.DownloadAsync(
                    accountId,
                    billDate,
                    billKind,
                    billType,
                    User?.Identity?.Name).ConfigureAwait(false);
                if (!result.Success)
                {
                    return BadRequest(result.ErrorMessage);
                }

                return File(result.Content, result.ContentType, result.FileName);
            }
            catch (Exception)
            {
                return BadRequest(
                    "WeChat Pay bill download could not be completed.");
            }
        }
    }
}

/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: Refunds.cshtml.cs
    File description: Administrative WeChat Pay refund request and query operations.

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

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager.Payment
{
    public sealed class RefundsModel : BaseAdminWeixinManagerModel
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinPaymentOrderService _payments;

        public WeixinPlatformAccountDto[] Accounts { get; private set; }
            = Array.Empty<WeixinPlatformAccountDto>();

        public int AccountId { get; private set; }

        public RefundsModel(
            Lazy<XncfModuleService> xncfModuleService,
            WeixinPlatformAccountService accounts,
            WeixinPaymentOrderService payments)
            : base(xncfModuleService)
        {
            _accounts = accounts;
            _payments = payments;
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

        public async Task<IActionResult> OnPostRefundAjaxAsync(
            [FromBody] RefundRequest request)
        {
            if (request == null)
            {
                return Ok(new { }, false, "Refund parameters are incomplete.");
            }

            try
            {
                var result = await _payments.RefundAsync(
                    request.AccountId,
                    request.TransactionId,
                    request.OutTradeNo,
                    request.OutRefundNo,
                    request.TotalFee,
                    request.RefundFee,
                    request.RefundDescription,
                    User?.Identity?.Name).ConfigureAwait(false);
                return result.Success
                    ? Ok(result)
                    : Ok(result, false, result.ErrorMessage);
            }
            catch (Exception)
            {
                return Ok(new { }, false,
                    "WeChat Pay refund could not be completed.");
            }
        }

        public async Task<IActionResult> OnPostQueryAjaxAsync(
            [FromBody] RefundQueryRequest request)
        {
            if (request == null)
            {
                return Ok(new { }, false, "Refund query parameters are incomplete.");
            }

            try
            {
                var result = await _payments.QueryRefundAsync(
                    request.AccountId,
                    request.TransactionId,
                    request.OutTradeNo,
                    request.OutRefundNo,
                    request.RefundId,
                    User?.Identity?.Name).ConfigureAwait(false);
                return result.Success
                    ? Ok(result)
                    : Ok(result, false, result.ErrorMessage);
            }
            catch (Exception)
            {
                return Ok(new { }, false,
                    "WeChat Pay refund query could not be completed.");
            }
        }

        public sealed class RefundRequest
        {
            public int AccountId { get; set; }
            public string TransactionId { get; set; }
            public string OutTradeNo { get; set; }
            public string OutRefundNo { get; set; }
            public int TotalFee { get; set; }
            public int RefundFee { get; set; }
            public string RefundDescription { get; set; }
        }

        public sealed class RefundQueryRequest
        {
            public int AccountId { get; set; }
            public string TransactionId { get; set; }
            public string OutTradeNo { get; set; }
            public string OutRefundNo { get; set; }
            public string RefundId { get; set; }
        }
    }
}

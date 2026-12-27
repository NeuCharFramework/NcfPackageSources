/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: ApiV3.cshtml.cs
    File description: Administrative modern WeChat Pay API v3 operations.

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
    public sealed class ApiV3Model : BaseAdminWeixinManagerModel
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinTenPayV3Service _payments;

        public WeixinPlatformAccountDto[] Accounts { get; private set; }
            = Array.Empty<WeixinPlatformAccountDto>();

        public int AccountId { get; private set; }

        public ApiV3Model(
            Lazy<XncfModuleService> xncfModuleService,
            WeixinPlatformAccountService accounts,
            WeixinTenPayV3Service payments)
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

        public async Task<IActionResult> OnPostQueryOrderAjaxAsync(
            [FromBody] OrderQueryRequest request)
        {
            if (request == null)
            {
                return Ok(new { }, false, "Order query parameters are incomplete.");
            }

            try
            {
                var result = await _payments.QueryOrderAsync(
                    request.AccountId,
                    request.TransactionId,
                    request.OutTradeNo,
                    User?.Identity?.Name).ConfigureAwait(false);
                return result.Success
                    ? Ok(result)
                    : Ok(result, false, result.ErrorMessage);
            }
            catch (Exception)
            {
                return Ok(new { }, false,
                    "WeChat Pay API v3 order query could not be completed.");
            }
        }

        public async Task<IActionResult> OnPostCloseOrderAjaxAsync(
            [FromBody] CloseOrderRequest request)
        {
            if (request == null)
            {
                return Ok(new { }, false, "Close-order parameters are incomplete.");
            }

            try
            {
                var result = await _payments.CloseOrderAsync(
                    request.AccountId,
                    request.OutTradeNo,
                    User?.Identity?.Name).ConfigureAwait(false);
                return result.Success
                    ? Ok(result)
                    : Ok(result, false, result.ErrorMessage);
            }
            catch (Exception)
            {
                return Ok(new { }, false,
                    "WeChat Pay API v3 close order could not be completed.");
            }
        }

        public async Task<IActionResult> OnPostQueryRefundAjaxAsync(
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
                    request.OutRefundNo,
                    User?.Identity?.Name).ConfigureAwait(false);
                return result.Success
                    ? Ok(result)
                    : Ok(result, false, result.ErrorMessage);
            }
            catch (Exception)
            {
                return Ok(new { }, false,
                    "WeChat Pay API v3 refund query could not be completed.");
            }
        }

        public async Task<IActionResult> OnPostRequestRefundAjaxAsync(
            [FromBody] RefundRequest request)
        {
            if (request == null)
            {
                return Ok(new { }, false, "Refund parameters are incomplete.");
            }

            try
            {
                var result = await _payments.RequestRefundAsync(
                    request.AccountId,
                    request.TransactionId,
                    request.OutTradeNo,
                    request.OutRefundNo,
                    request.TotalFee,
                    request.RefundFee,
                    request.Reason,
                    User?.Identity?.Name).ConfigureAwait(false);
                return result.Success
                    ? Ok(result)
                    : Ok(result, false, result.ErrorMessage);
            }
            catch (Exception)
            {
                return Ok(new { }, false,
                    "WeChat Pay API v3 refund request could not be completed.");
            }
        }

        public sealed class OrderQueryRequest
        {
            public int AccountId { get; set; }
            public string TransactionId { get; set; }
            public string OutTradeNo { get; set; }
        }

        public sealed class CloseOrderRequest
        {
            public int AccountId { get; set; }
            public string OutTradeNo { get; set; }
        }

        public sealed class RefundQueryRequest
        {
            public int AccountId { get; set; }
            public string OutRefundNo { get; set; }
        }

        public sealed class RefundRequest
        {
            public int AccountId { get; set; }
            public string TransactionId { get; set; }
            public string OutTradeNo { get; set; }
            public string OutRefundNo { get; set; }
            public int TotalFee { get; set; }
            public int RefundFee { get; set; }
            public string Reason { get; set; }
        }
    }
}

/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: ApiV3.cshtml.cs
    File description: Administrative modern WeChat Pay API v3 operations.

    Created by: Senparc - 20261227

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Senparc.Ncf.Core.Enums;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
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
        private readonly ServiceBase<WeixinPaymentRecord> _records;

        public WeixinPlatformAccountDto[] Accounts { get; private set; }
            = Array.Empty<WeixinPlatformAccountDto>();

        public int AccountId { get; private set; }

        public ApiV3Model(
            Lazy<XncfModuleService> xncfModuleService,
            WeixinPlatformAccountService accounts,
            WeixinTenPayV3Service payments,
            ServiceBase<WeixinPaymentRecord> records)
            : base(xncfModuleService)
        {
            _accounts = accounts;
            _payments = payments;
            _records = records;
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

        public async Task<IActionResult> OnGetHistoryAjaxAsync(int accountId, string number, int page = 1)
        {
            if (!ModelState.IsValid || page < 1 || page > 100000 || number?.Length > 64)
                return BadRequest();
            var account = await _accounts.GetObjectAsync(x => x.Id == accountId && x.Enabled &&
                x.PlatformType == PlatformType.TenPayV3);
            if (account == null || string.IsNullOrWhiteSpace(account.TenPayV3MchId))
                return Ok(new { }, false, WeixinManagerResource.Get("Payment.NoMerchantAccounts", "Configure a merchant first."));

            number = number?.Trim();
            var sub = string.IsNullOrWhiteSpace(account.TenPayV3SubMchId) ? null : account.TenPayV3SubMchId;
            var records = await _records.GetObjectListAsync(page, 10,
                x => x.AccountId == accountId && x.MerchantId == account.TenPayV3MchId && x.SubMerchantId == sub &&
                    (string.IsNullOrEmpty(number) || x.OutTradeNo == number || x.TransactionId == number ||
                        x.OutRefundNo == number || x.RefundId == number),
                x => x.Id, OrderingType.Descending);
            return Ok(new { records.TotalCount, items = records.Select(x => new
            {
                x.AddTime, x.Operation, x.TransactionId, x.OutTradeNo, x.OutRefundNo, x.RefundId,
                x.State, x.TotalFee, x.RefundFee, x.Currency
            }) });
        }

        private async Task<IActionResult> SaveResultAsync(object result, WeixinPaymentRecord record)
        {
            try
            {
                await _records.SaveObjectAsync(record);
                return Ok(result);
            }
            catch (Exception ex) when (ex is DbUpdateException || ex is InvalidOperationException ||
                ex is System.Data.Common.DbException || ex is TimeoutException)
            {
                Senparc.CO2NET.Trace.SenparcTrace.BaseExceptionLog(ex);
                return Ok(result, false, WeixinManagerResource.Get("Payment.HistoryFailed",
                    "WeChat accepted the operation but local history was not saved. Query the original number; do not submit again."));
            }
        }

        private Task<IActionResult> SaveRefundAsync(WeixinTenPayV3RefundResult result, string operation, string outRefundNo)
            => SaveResultAsync(result, new WeixinPaymentRecord(result.AccountId, result.MerchantId,
                result.SubMerchantId, operation, result.TransactionId, result.OutTradeNo,
                string.IsNullOrWhiteSpace(result.OutRefundNo) ? outRefundNo.Trim() : result.OutRefundNo,
                result.RefundId, result.Status, result.TotalFee, result.RefundFee, result.Currency));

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
                    ? await SaveResultAsync(result, new WeixinPaymentRecord(result.AccountId, result.MerchantId,
                        result.SubMerchantId, "QueryOrder", result.TransactionId ?? request.TransactionId,
                        result.OutTradeNo ?? request.OutTradeNo, null, null, result.TradeState, result.TotalFee, null, result.Currency))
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
                    ? await SaveResultAsync(result, new WeixinPaymentRecord(result.AccountId, result.MerchantId,
                        result.SubMerchantId, "CloseOrder", null, request.OutTradeNo.Trim(), null, null,
                        "CLOSED", null, null, null))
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
                    ? await SaveRefundAsync(result, "QueryRefund", request.OutRefundNo)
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
                    ? await SaveRefundAsync(result, "RequestRefund", request.OutRefundNo)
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

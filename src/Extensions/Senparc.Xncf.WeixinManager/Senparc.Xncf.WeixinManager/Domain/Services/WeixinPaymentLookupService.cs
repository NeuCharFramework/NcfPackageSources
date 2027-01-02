/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinPaymentLookupService.cs
    File description: Searchable local payment-record lookup for merchant pages.

    Created by: Senparc - 20261231

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Service;
using Senparc.Weixin;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    public sealed record WeixinPaymentLookupItem(
        int Id,
        DateTime AddTime,
        string Operation,
        string TransactionId,
        string OutTradeNo,
        string OutRefundNo,
        string RefundId,
        string State,
        int? TotalFee,
        int? RefundFee,
        string Currency);

    public sealed record WeixinPaymentLookupPage(
        int PageIndex,
        int PageSize,
        int TotalCount,
        IReadOnlyList<WeixinPaymentLookupItem> Items);

    /// <summary>Loads merchant-scoped payment history for searchable pickers.</summary>
    public sealed class WeixinPaymentLookupService
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly ServiceBase<WeixinPaymentRecord> _records;

        public WeixinPaymentLookupService(
            WeixinPlatformAccountService accounts,
            ServiceBase<WeixinPaymentRecord> records)
        {
            _accounts = accounts;
            _records = records;
        }

        public async Task<WeixinPaymentLookupPage> SearchAsync(
            int accountId, string keyword, int pageIndex, int pageSize)
        {
            pageIndex = WeixinAccountLookupRules.NormalizePageIndex(pageIndex);
            pageSize = WeixinAccountLookupRules.NormalizePageSize(pageSize);
            keyword = WeixinAccountLookupRules.NormalizeKeyword(keyword);

            var account = await _accounts.GetObjectAsync(z =>
                    z.Id == accountId
                    && z.Enabled
                    && z.PlatformType == PlatformType.TenPayV3)
                .ConfigureAwait(false);
            if (account == null || string.IsNullOrWhiteSpace(account.TenPayV3MchId))
            {
                return new WeixinPaymentLookupPage(pageIndex, pageSize, 0, Array.Empty<WeixinPaymentLookupItem>());
            }

            var merchantId = account.TenPayV3MchId;
            var subMerchantId = string.IsNullOrWhiteSpace(account.TenPayV3SubMchId)
                ? null
                : account.TenPayV3SubMchId;

            var page = await _records.GetObjectListAsync(
                pageIndex,
                pageSize,
                z => z.AccountId == accountId
                    && z.MerchantId == merchantId
                    && z.SubMerchantId == subMerchantId
                    && (keyword.Length == 0
                        || (z.TransactionId != null && z.TransactionId.Contains(keyword))
                        || (z.OutTradeNo != null && z.OutTradeNo.Contains(keyword))
                        || (z.OutRefundNo != null && z.OutRefundNo.Contains(keyword))
                        || (z.RefundId != null && z.RefundId.Contains(keyword))),
                z => z.Id,
                OrderingType.Descending).ConfigureAwait(false);

            return new WeixinPaymentLookupPage(
                page.PageIndex,
                pageSize,
                page.TotalCount,
                page.Select(z => new WeixinPaymentLookupItem(
                    z.Id,
                    z.AddTime,
                    z.Operation,
                    z.TransactionId,
                    z.OutTradeNo,
                    z.OutRefundNo,
                    z.RefundId,
                    z.State,
                    z.TotalFee,
                    z.RefundFee,
                    z.Currency)).ToList());
        }
    }
}

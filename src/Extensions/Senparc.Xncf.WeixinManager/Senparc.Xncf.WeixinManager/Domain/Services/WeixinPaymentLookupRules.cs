/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinPaymentLookupRules.cs
    File description: Keyword matching for local payment-record pickers.

    Created by: Senparc - 20261231

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using System;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    /// <summary>Matches payment history rows by trade, refund, or transaction numbers.</summary>
    public static class WeixinPaymentLookupRules
    {
        public static bool MatchesKeyword(
            string transactionId,
            string outTradeNo,
            string outRefundNo,
            string refundId,
            string keyword)
        {
            var normalized = WeixinAccountLookupRules.NormalizeKeyword(keyword);
            if (normalized.Length == 0)
            {
                return true;
            }

            return Contains(transactionId, normalized)
                || Contains(outTradeNo, normalized)
                || Contains(outRefundNo, normalized)
                || Contains(refundId, normalized);
        }

        private static bool Contains(string value, string keyword)
            => !string.IsNullOrWhiteSpace(value)
                && value.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}

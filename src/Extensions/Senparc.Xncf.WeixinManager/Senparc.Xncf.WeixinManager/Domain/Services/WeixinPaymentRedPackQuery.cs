/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinPaymentRedPackQuery.cs
    File description: Read-only red packet records for direct merchants.

    Created by: Senparc - 20261231

    Modified by: Senparc - 20261231
    Change description: v1.1.2-preview.12 Add gated read-only red packet queries.

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using Senparc.Weixin.TenPay.V3;
using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    public sealed partial class WeixinPaymentReadOnlyService
    {
        public const string RedPackSetting = "WeixinManager:Payment:EnableRedPackQueries";
        public bool RedPackQueriesEnabled { get; }
        private readonly IWeixinPaymentRedPackSdk _redPackSdk;

        public async Task<PaymentRedPackSummary> QueryRedPackAsync(
            int accountId, string billNo, bool work, string operatorName,
            CancellationToken cancellationToken = default)
        {
            var action = work ? "payment.work-red-pack-query" : "payment.red-pack-query";
            async Task<PaymentRedPackSummary> Fail(string code)
            {
                await RecordAuditSafelyAsync(accountId, operatorName, action, false, "query-failed", code)
                    .ConfigureAwait(false);
                return new PaymentRedPackSummary(false, code);
            }

            if (string.IsNullOrWhiteSpace(operatorName))
                return await Fail("OPERATOR_REQUIRED");
            if (!RedPackQueriesEnabled)
                return await Fail("RED_PACK_DISABLED");
            if (accountId <= 0)
                return await Fail("ACCOUNT_REQUIRED");
            if (string.IsNullOrEmpty(billNo) || billNo.Length > 32 || !billNo.All(char.IsAsciiLetterOrDigit))
                return await Fail("INVALID_BILL_NO");

            WeixinPaymentOrderService.WeixinPaymentMerchantConfiguration merchant;
            try
            {
                merchant = await GetConfigurationAsync(accountId).ConfigureAwait(false);
            }
            catch (PaymentConfigurationException ex)
            {
                return await Fail(ex.ErrorCode);
            }
            catch (Exception)
            {
                return await Fail("CONFIGURATION_ERROR");
            }

            // Neither SDK method accepts a sub-merchant or a custom P12 password.
            if (merchant.AccountId != accountId || !string.IsNullOrWhiteSpace(merchant.SubMerchantId)
                || string.IsNullOrWhiteSpace(merchant.CertificatePath))
                return await Fail("DIRECT_MERCHANT_CERTIFICATE_REQUIRED");

            SearchRedPackResult result;
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                result = await _redPackSdk.QueryAsync(work, merchant.AppId, merchant.MerchantId,
                    merchant.Key, merchant.CertificatePath, billNo, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return await Fail("QUERY_CANCELLED");
            }
            catch (Exception)
            {
                return await Fail("SDK_ERROR");
            }

            if (result == null || !result.return_code || !result.result_code)
                return await Fail("PROVIDER_ERROR");
            if (result.mch_id != merchant.MerchantId || result.mch_billno != billNo
                || result.status is not ("SENDING" or "SENT" or "FAILED" or "RECEIVED" or "REFUND" or "RFUND_ING" or "REFUND_ING")
                || !int.TryParse(result.total_amount, NumberStyles.None, CultureInfo.InvariantCulture, out var amount)
                || amount <= 0)
                return await Fail("INVALID_RESPONSE");

            await RecordAuditSafelyAsync(accountId, operatorName, action, true, "query-completed", null)
                .ConfigureAwait(false);
            return new PaymentRedPackSummary(true, null, result.status, amount);
        }
    }

    public sealed record PaymentRedPackSummary(
        bool Success, string ErrorCode, string Status = null, int? AmountFen = null);

    public interface IWeixinPaymentRedPackSdk
    {
        Task<SearchRedPackResult> QueryAsync(bool work, string appId, string merchantId,
            string key, string certificatePath, string billNo, CancellationToken cancellationToken);
    }

    internal sealed class LegacyRedPackSdk : IWeixinPaymentRedPackSdk
    {
        public Task<SearchRedPackResult> QueryAsync(bool work, string appId, string merchantId,
            string key, string certificatePath, string billNo, CancellationToken cancellationToken)
        {
            if (!System.IO.File.Exists(certificatePath))
                throw new InvalidOperationException("Missing merchant certificate.");

            // The public-account SDK exposes only a synchronous search in 1.21.0.
            return work
                ? WorkRedPackApi.SearchRedPackAsync(appId, merchantId, key, certificatePath, billNo, cancellationToken)
                : Task.Run(() => RedPackApi.SearchRedPack(appId, merchantId, key, certificatePath, billNo),
                    cancellationToken);
        }
    }
}

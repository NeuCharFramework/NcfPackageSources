/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinPaymentOrderService.cs
    File description: Merchant order query and close-order operations for legacy WeChat Pay.

    Created by: Senparc - 20261226

----------------------------------------------------------------*/

using Senparc.Weixin;
using Senparc.Weixin.TenPay.V3;
using System;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    /// <summary>
    /// Provides the deliberately small set of legacy WeChat Pay operations exposed by the
    /// administration area. This service does not create, refund, or otherwise mutate orders
    /// beyond the SDK close-order operation.
    /// </summary>
    public sealed class WeixinPaymentOrderService
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinAuditLogService _audit;
        private readonly IWeixinPaymentSdk _sdk;

        public WeixinPaymentOrderService(
            WeixinPlatformAccountService accounts,
            WeixinAuditLogService audit,
            IWeixinPaymentSdk sdk = null)
        {
            _accounts = accounts ?? throw new ArgumentNullException(nameof(accounts));
            _audit = audit ?? throw new ArgumentNullException(nameof(audit));
            _sdk = sdk ?? new LegacyTenPayV3Sdk();
        }

        public async Task<WeixinPaymentOrderQueryResult> QueryAsync(
            int accountId,
            string transactionId,
            string outTradeNo,
            string operatorName)
        {
            var validation = ValidateOrderQuery(transactionId, outTradeNo);
            if (!validation.IsValid)
            {
                await RecordAuditSafelyAsync(accountId, operatorName, "payment.order-query",
                    false, "invalid-input", validation.ErrorCode).ConfigureAwait(false);
                return WeixinPaymentOrderQueryResult.Failure(
                    accountId, validation.ErrorCode, validation.ErrorMessage);
            }

            try
            {
                var configuration = await GetConfigurationAsync(accountId).ConfigureAwait(false);
                var request = configuration.CreateOrderQueryRequest(
                    transactionId?.Trim(), outTradeNo?.Trim());

                OrderQueryResult response;
                try
                {
                    response = await _sdk.OrderQueryAsync(request).ConfigureAwait(false);
                }
                catch (Exception)
                {
                    await RecordAuditSafelyAsync(accountId, operatorName, "payment.order-query",
                        false, "sdk-call-failed", "SDK_ERROR").ConfigureAwait(false);
                    return WeixinPaymentOrderQueryResult.Failure(
                        accountId, "SDK_ERROR",
                        "WeChat Pay order query could not be completed.");
                }

                var success = response.IsReturnCodeSuccess() && response.IsResultCodeSuccess();
                var errorCode = success ? null : GetErrorCode(response);
                var errorMessage = success
                    ? null
                    : "WeChat Pay did not return a successful order query.";
                await RecordAuditSafelyAsync(accountId, operatorName, "payment.order-query",
                    success, success ? "query-completed" : "provider-rejected", errorCode)
                    .ConfigureAwait(false);

                return new WeixinPaymentOrderQueryResult(
                    accountId,
                    configuration.AccountName,
                    configuration.MerchantId,
                    success,
                    errorCode,
                    errorMessage,
                    response.transaction_id,
                    response.out_trade_no,
                    response.trade_state,
                    response.trade_state_desc,
                    response.trade_type,
                    response.total_fee,
                    response.fee_type,
                    response.time_end);
            }
            catch (PaymentConfigurationException ex)
            {
                await RecordAuditSafelyAsync(accountId, operatorName, "payment.order-query",
                    false, "configuration-invalid", ex.ErrorCode).ConfigureAwait(false);
                return WeixinPaymentOrderQueryResult.Failure(
                    accountId, ex.ErrorCode, ex.Message);
            }
            catch (Exception)
            {
                await RecordAuditSafelyAsync(accountId, operatorName, "payment.order-query",
                    false, "operation-failed", "CONFIGURATION_ERROR").ConfigureAwait(false);
                return WeixinPaymentOrderQueryResult.Failure(
                    accountId, "CONFIGURATION_ERROR",
                    "WeChat Pay order query could not be started.");
            }
        }

        public async Task<WeixinPaymentOrderCloseResult> CloseAsync(
            int accountId,
            string outTradeNo,
            string operatorName)
        {
            var validation = ValidateCloseOrder(outTradeNo);
            if (!validation.IsValid)
            {
                await RecordAuditSafelyAsync(accountId, operatorName, "payment.order-close",
                    false, "invalid-input", validation.ErrorCode).ConfigureAwait(false);
                return WeixinPaymentOrderCloseResult.Failure(
                    accountId, validation.ErrorCode, validation.ErrorMessage);
            }

            try
            {
                var configuration = await GetConfigurationAsync(accountId).ConfigureAwait(false);
                var request = configuration.CreateCloseOrderRequest(outTradeNo.Trim());

                CloseOrderResult response;
                try
                {
                    response = await _sdk.CloseOrderAsync(request).ConfigureAwait(false);
                }
                catch (Exception)
                {
                    await RecordAuditSafelyAsync(accountId, operatorName, "payment.order-close",
                        false, "sdk-call-failed", "SDK_ERROR").ConfigureAwait(false);
                    return WeixinPaymentOrderCloseResult.Failure(
                        accountId, "SDK_ERROR",
                        "WeChat Pay close order could not be completed.");
                }

                var success = response.IsReturnCodeSuccess() && response.IsResultCodeSuccess();
                var errorCode = success ? null : GetErrorCode(response);
                var errorMessage = success
                    ? null
                    : "WeChat Pay did not return a successful close-order result.";
                await RecordAuditSafelyAsync(accountId, operatorName, "payment.order-close",
                    success, success ? "close-completed" : "provider-rejected", errorCode)
                    .ConfigureAwait(false);

                return new WeixinPaymentOrderCloseResult(
                    accountId,
                    configuration.AccountName,
                    configuration.MerchantId,
                    success,
                    errorCode,
                    errorMessage,
                    response.result_msg);
            }
            catch (PaymentConfigurationException ex)
            {
                await RecordAuditSafelyAsync(accountId, operatorName, "payment.order-close",
                    false, "configuration-invalid", ex.ErrorCode).ConfigureAwait(false);
                return WeixinPaymentOrderCloseResult.Failure(
                    accountId, ex.ErrorCode, ex.Message);
            }
            catch (Exception)
            {
                await RecordAuditSafelyAsync(accountId, operatorName, "payment.order-close",
                    false, "operation-failed", "CONFIGURATION_ERROR").ConfigureAwait(false);
                return WeixinPaymentOrderCloseResult.Failure(
                    accountId, "CONFIGURATION_ERROR",
                    "WeChat Pay close order could not be started.");
            }
        }

        public static WeixinPaymentInputValidation ValidateOrderQuery(
            string transactionId, string outTradeNo)
        {
            var hasTransactionId = !string.IsNullOrWhiteSpace(transactionId);
            var hasOutTradeNo = !string.IsNullOrWhiteSpace(outTradeNo);
            if (hasTransactionId == hasOutTradeNo)
            {
                return WeixinPaymentInputValidation.Invalid(
                    "ORDER_IDENTIFIER_REQUIRED",
                    "Provide exactly one transaction ID or merchant order number.");
            }

            var value = (hasTransactionId ? transactionId : outTradeNo).Trim();
            if (value.Length > 64)
            {
                return WeixinPaymentInputValidation.Invalid(
                    "ORDER_IDENTIFIER_TOO_LONG",
                    "The order identifier is too long.");
            }

            return WeixinPaymentInputValidation.Valid();
        }

        public static WeixinPaymentInputValidation ValidateCloseOrder(string outTradeNo)
        {
            if (string.IsNullOrWhiteSpace(outTradeNo))
            {
                return WeixinPaymentInputValidation.Invalid(
                    "MERCHANT_ORDER_REQUIRED",
                    "Provide a merchant order number.");
            }

            if (outTradeNo.Trim().Length > 64)
            {
                return WeixinPaymentInputValidation.Invalid(
                    "MERCHANT_ORDER_TOO_LONG",
                    "The merchant order number is too long.");
            }

            return WeixinPaymentInputValidation.Valid();
        }

        private async Task<PaymentConfiguration> GetConfigurationAsync(int accountId)
        {
            var account = await _accounts.GetObjectAsync(
                z => z.Id == accountId && z.PlatformType == PlatformType.TenPayV3)
                .ConfigureAwait(false);
            if (account == null)
            {
                throw new PaymentConfigurationException(
                    "NO_CONFIGURATION",
                    "No WeChat Pay merchant configuration was found.");
            }

            if (!account.Enabled)
            {
                throw new PaymentConfigurationException(
                    "ACCOUNT_DISABLED",
                    "The selected WeChat Pay merchant configuration is disabled.");
            }

            if (string.IsNullOrWhiteSpace(account.TenPayV3AppId)
                || string.IsNullOrWhiteSpace(account.TenPayV3MchId)
                || string.IsNullOrWhiteSpace(account.TenPayV3KeyProtected))
            {
                throw new PaymentConfigurationException(
                    "CONFIGURATION_INCOMPLETE",
                    "The merchant AppId, merchant ID, and legacy payment key are required.");
            }

            var hasSubAppId = !string.IsNullOrWhiteSpace(account.TenPayV3SubAppId);
            var hasSubMchId = !string.IsNullOrWhiteSpace(account.TenPayV3SubMchId);
            if (hasSubAppId != hasSubMchId)
            {
                throw new PaymentConfigurationException(
                    "SUB_MERCHANT_CONFIGURATION_INVALID",
                    "Both sub-merchant AppId and sub-merchant ID are required together.");
            }

            string key;
            try
            {
                key = _accounts.Unprotect(account.TenPayV3KeyProtected);
            }
            catch (Exception)
            {
                throw new PaymentConfigurationException(
                    "CONFIGURATION_UNREADABLE",
                    "The legacy payment key could not be read from secure storage.");
            }

            if (string.IsNullOrWhiteSpace(key))
            {
                throw new PaymentConfigurationException(
                    "CONFIGURATION_INCOMPLETE",
                    "The legacy payment key is required for this operation.");
            }

            return new PaymentConfiguration(
                account.Name,
                account.TenPayV3AppId.Trim(),
                account.TenPayV3MchId.Trim(),
                key,
                hasSubAppId ? account.TenPayV3SubAppId.Trim() : null,
                hasSubMchId ? account.TenPayV3SubMchId.Trim() : null);
        }

        private async Task RecordAuditSafelyAsync(
            int accountId, string operatorName, string action, bool success,
            string detail, string errorCode)
        {
            await _audit.RecordAsync(accountId, PlatformType.TenPayV3, operatorName,
                action, success, detail, errorCode).ConfigureAwait(false);
        }

        private static string GetErrorCode(Result response)
        {
            if (!string.IsNullOrWhiteSpace(response.err_code))
            {
                return response.err_code;
            }

            if (!string.IsNullOrWhiteSpace(response.result_code))
            {
                return response.result_code;
            }

            return response.return_code ?? "WECHAT_PAY_ERROR";
        }

        private sealed class PaymentConfigurationException : Exception
        {
            public string ErrorCode { get; }

            public PaymentConfigurationException(string errorCode, string message)
                : base(message)
            {
                ErrorCode = errorCode;
            }
        }

        private sealed class PaymentConfiguration
        {
            public string AccountName { get; }
            public string AppId { get; }
            public string MerchantId { get; }
            public string Key { get; }
            public string SubAppId { get; }
            public string SubMerchantId { get; }

            public PaymentConfiguration(
                string accountName, string appId, string merchantId, string key,
                string subAppId, string subMerchantId)
            {
                AccountName = accountName;
                AppId = appId;
                MerchantId = merchantId;
                Key = key;
                SubAppId = subAppId;
                SubMerchantId = subMerchantId;
            }

            public TenPayV3OrderQueryRequestData CreateOrderQueryRequest(
                string transactionId, string outTradeNo)
            {
                return SubMerchantId == null
                    ? new TenPayV3OrderQueryRequestData(
                        AppId, MerchantId, transactionId, Guid.NewGuid().ToString("N"),
                        outTradeNo, Key, "MD5")
                    : new TenPayV3OrderQueryRequestData(
                        AppId, SubAppId, MerchantId, SubMerchantId, transactionId,
                        Guid.NewGuid().ToString("N"), outTradeNo, Key, "MD5");
            }

            public TenPayV3CloseOrderRequestData CreateCloseOrderRequest(string outTradeNo)
            {
                return SubMerchantId == null
                    ? new TenPayV3CloseOrderRequestData(
                        AppId, MerchantId, outTradeNo, Key,
                        Guid.NewGuid().ToString("N"), "MD5")
                    : new TenPayV3CloseOrderRequestData(
                        AppId, MerchantId, SubAppId, SubMerchantId, outTradeNo,
                        Key, Guid.NewGuid().ToString("N"), "MD5");
            }
        }
    }

    public interface IWeixinPaymentSdk
    {
        Task<OrderQueryResult> OrderQueryAsync(TenPayV3OrderQueryRequestData request);
        Task<CloseOrderResult> CloseOrderAsync(TenPayV3CloseOrderRequestData request);
    }

    public sealed class LegacyTenPayV3Sdk : IWeixinPaymentSdk
    {
        public Task<OrderQueryResult> OrderQueryAsync(TenPayV3OrderQueryRequestData request)
            => TenPayV3.OrderQueryAsync(request);

        public Task<CloseOrderResult> CloseOrderAsync(TenPayV3CloseOrderRequestData request)
            => TenPayV3.CloseOrderAsync(request);
    }

    public sealed record WeixinPaymentInputValidation(
        bool IsValid, string ErrorCode, string ErrorMessage)
    {
        public static WeixinPaymentInputValidation Valid()
            => new(true, null, null);

        public static WeixinPaymentInputValidation Invalid(
            string errorCode, string errorMessage)
            => new(false, errorCode, errorMessage);
    }

    public sealed record WeixinPaymentOrderQueryResult(
        int AccountId,
        string AccountName,
        string MerchantId,
        bool Success,
        string ErrorCode,
        string ErrorMessage,
        string TransactionId,
        string OutTradeNo,
        string TradeState,
        string TradeStateDescription,
        string TradeType,
        string TotalFee,
        string FeeType,
        string TimeEnd)
    {
        public static WeixinPaymentOrderQueryResult Failure(
            int accountId, string errorCode, string errorMessage)
            => new(accountId, null, null, false, errorCode, errorMessage,
                null, null, null, null, null, null, null, null);
    }

    public sealed record WeixinPaymentOrderCloseResult(
        int AccountId,
        string AccountName,
        string MerchantId,
        bool Success,
        string ErrorCode,
        string ErrorMessage,
        string ResultMessage)
    {
        public static WeixinPaymentOrderCloseResult Failure(
            int accountId, string errorCode, string errorMessage)
            => new(accountId, null, null, false, errorCode, errorMessage, null);
    }
}

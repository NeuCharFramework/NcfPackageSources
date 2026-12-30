/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinPaymentOrderService.cs
    File description: Merchant order and refund operations for legacy WeChat Pay.

    Created by: Senparc - 20261226

    Modified by: Senparc - 20261226
    Change description: Add certificate-backed refund request and query operations with audit logging.

    Modified by: Senparc - 20261227
    Change description: Expose validated merchant configuration for payment notifications.

----------------------------------------------------------------*/

using Senparc.Weixin;
using Senparc.Weixin.Helpers;
using Senparc.Weixin.TenPay.V3;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    /// <summary>
    /// Provides the deliberately small set of legacy WeChat Pay operations exposed by the
    /// administration area. Refund requests require the configured merchant certificate and
    /// always report the provider response rather than assuming success.
    /// </summary>
    public sealed class WeixinPaymentOrderService
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinAuditLogService _audit;
        private readonly IWeixinPaymentSdk _sdk;
        private readonly IWeixinPaymentRefundSdk _refundSdk;
        private readonly IWeixinPaymentMerchantConfigurationSource _configurationSource;
        private readonly IWeixinPaymentAuditSink _auditSink;
        private readonly IServiceProvider _serviceProvider;

        public WeixinPaymentOrderService(
            WeixinPlatformAccountService accounts,
            WeixinAuditLogService audit,
            IWeixinPaymentSdk sdk = null,
            IWeixinPaymentRefundSdk refundSdk = null,
            IServiceProvider serviceProvider = null,
            IWeixinPaymentMerchantConfigurationSource configurationSource = null,
            IWeixinPaymentAuditSink auditSink = null)
        {
            if (accounts == null && configurationSource == null)
            {
                throw new ArgumentNullException(nameof(accounts));
            }

            if (audit == null && auditSink == null)
            {
                throw new ArgumentNullException(nameof(audit));
            }

            _accounts = accounts;
            _audit = audit;
            _sdk = sdk ?? new LegacyTenPayV3Sdk();
            _refundSdk = refundSdk ?? sdk as IWeixinPaymentRefundSdk
                ?? new LegacyTenPayV3Sdk();
            _configurationSource = configurationSource;
            _auditSink = auditSink;
            _serviceProvider = serviceProvider;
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

        public async Task<WeixinPaymentRefundResult> RefundAsync(
            int accountId,
            string transactionId,
            string outTradeNo,
            string outRefundNo,
            int totalFee,
            int refundFee,
            string refundDescription,
            string operatorName)
        {
            var validation = ValidateRefundRequest(
                transactionId, outTradeNo, outRefundNo, totalFee, refundFee,
                refundDescription);
            if (!validation.IsValid)
            {
                await RecordAuditSafelyAsync(accountId, operatorName, "payment.refund-request",
                    false, "invalid-input", validation.ErrorCode).ConfigureAwait(false);
                return WeixinPaymentRefundResult.Failure(
                    accountId, validation.ErrorCode, validation.ErrorMessage);
            }

            try
            {
                var configuration = await GetConfigurationAsync(
                    accountId, requiresCertificate: true).ConfigureAwait(false);
                var request = configuration.CreateRefundRequest(
                    transactionId?.Trim(),
                    outTradeNo?.Trim(),
                    outRefundNo.Trim(),
                    totalFee,
                    refundFee,
                    refundDescription?.Trim());

                RefundResult response;
                try
                {
                    response = await _refundSdk.RefundAsync(
                        _serviceProvider, request, configuration).ConfigureAwait(false);
                }
                catch (Exception)
                {
                    await RecordAuditSafelyAsync(accountId, operatorName,
                        "payment.refund-request", false, "sdk-call-failed", "SDK_ERROR")
                        .ConfigureAwait(false);
                    return WeixinPaymentRefundResult.Failure(
                        accountId, "SDK_ERROR",
                        "WeChat Pay refund could not be completed.");
                }

                if (response == null)
                {
                    await RecordAuditSafelyAsync(accountId, operatorName,
                        "payment.refund-request", false,
                        "sdk-empty-response", "SDK_ERROR").ConfigureAwait(false);
                    return WeixinPaymentRefundResult.Failure(
                        accountId, "SDK_ERROR",
                        "WeChat Pay refund returned no response.");
                }

                var success = response.IsReturnCodeSuccess()
                    && response.IsResultCodeSuccess()
                    && !string.IsNullOrWhiteSpace(response.refund_id);
                var errorCode = success ? null : GetErrorCode(response);
                if (!success && response.IsReturnCodeSuccess()
                    && response.IsResultCodeSuccess())
                {
                    errorCode = "INCOMPLETE_RESPONSE";
                }

                var errorMessage = success
                    ? null
                    : "WeChat Pay did not return a successful refund result.";
                await RecordAuditSafelyAsync(accountId, operatorName,
                    "payment.refund-request", success,
                    success ? "refund-request-completed" : "provider-rejected",
                    errorCode).ConfigureAwait(false);

                return new WeixinPaymentRefundResult(
                    accountId,
                    configuration.AccountName,
                    configuration.MerchantId,
                    success,
                    errorCode,
                    errorMessage,
                    response.transaction_id,
                    response.out_trade_no,
                    response.out_refund_no,
                    response.refund_id,
                    response.total_fee,
                    response.refund_fee,
                    response.settlement_refund_fee,
                    response.fee_type,
                    response.cash_refund_fee);
            }
            catch (PaymentConfigurationException ex)
            {
                await RecordAuditSafelyAsync(accountId, operatorName,
                    "payment.refund-request", false, "configuration-invalid",
                    ex.ErrorCode).ConfigureAwait(false);
                return WeixinPaymentRefundResult.Failure(
                    accountId, ex.ErrorCode, ex.Message);
            }
            catch (Exception)
            {
                await RecordAuditSafelyAsync(accountId, operatorName,
                    "payment.refund-request", false, "operation-failed",
                    "CONFIGURATION_ERROR").ConfigureAwait(false);
                return WeixinPaymentRefundResult.Failure(
                    accountId, "CONFIGURATION_ERROR",
                    "WeChat Pay refund could not be started.");
            }
        }

        public async Task<WeixinPaymentRefundQueryResult> QueryRefundAsync(
            int accountId,
            string transactionId,
            string outTradeNo,
            string outRefundNo,
            string refundId,
            string operatorName)
        {
            var validation = ValidateRefundQuery(
                transactionId, outTradeNo, outRefundNo, refundId);
            if (!validation.IsValid)
            {
                await RecordAuditSafelyAsync(accountId, operatorName, "payment.refund-query",
                    false, "invalid-input", validation.ErrorCode).ConfigureAwait(false);
                return WeixinPaymentRefundQueryResult.Failure(
                    accountId, validation.ErrorCode, validation.ErrorMessage);
            }

            try
            {
                var configuration = await GetConfigurationAsync(accountId)
                    .ConfigureAwait(false);
                var request = configuration.CreateRefundQueryRequest(
                    transactionId?.Trim(),
                    outTradeNo?.Trim(),
                    outRefundNo?.Trim(),
                    refundId?.Trim());

                RefundQueryResult response;
                try
                {
                    response = await _refundSdk.RefundQueryAsync(request)
                        .ConfigureAwait(false);
                }
                catch (Exception)
                {
                    await RecordAuditSafelyAsync(accountId, operatorName,
                        "payment.refund-query", false, "sdk-call-failed", "SDK_ERROR")
                        .ConfigureAwait(false);
                    return WeixinPaymentRefundQueryResult.Failure(
                        accountId, "SDK_ERROR",
                        "WeChat Pay refund query could not be completed.");
                }

                if (response == null)
                {
                    await RecordAuditSafelyAsync(accountId, operatorName,
                        "payment.refund-query", false,
                        "sdk-empty-response", "SDK_ERROR").ConfigureAwait(false);
                    return WeixinPaymentRefundQueryResult.Failure(
                        accountId, "SDK_ERROR",
                        "WeChat Pay refund query returned no response.");
                }

                var success = response.IsReturnCodeSuccess()
                    && response.IsResultCodeSuccess();
                var errorCode = success ? null : GetErrorCode(response);
                var errorMessage = success
                    ? null
                    : "WeChat Pay did not return a successful refund query.";
                await RecordAuditSafelyAsync(accountId, operatorName,
                    "payment.refund-query", success,
                    success ? "refund-query-completed" : "provider-rejected",
                    errorCode).ConfigureAwait(false);

                var records = response.refundRecords == null
                    ? Array.Empty<WeixinPaymentRefundRecordResult>()
                    : response.refundRecords.ConvertAll(z =>
                        new WeixinPaymentRefundRecordResult(
                            z.out_refund_no,
                            z.refund_id,
                            z.refund_status,
                            z.refund_fee,
                            z.settlement_refund_fee,
                            z.refund_channel,
                            z.refund_recv_accout,
                            z.refund_success_time)).ToArray();

                return new WeixinPaymentRefundQueryResult(
                    accountId,
                    configuration.AccountName,
                    configuration.MerchantId,
                    success,
                    errorCode,
                    errorMessage,
                    response.transaction_id,
                    response.out_trade_no,
                    response.total_fee,
                    response.settlement_total_fee,
                    response.fee_type,
                    response.refund_count,
                    records);
            }
            catch (PaymentConfigurationException ex)
            {
                await RecordAuditSafelyAsync(accountId, operatorName,
                    "payment.refund-query", false, "configuration-invalid",
                    ex.ErrorCode).ConfigureAwait(false);
                return WeixinPaymentRefundQueryResult.Failure(
                    accountId, ex.ErrorCode, ex.Message);
            }
            catch (Exception)
            {
                await RecordAuditSafelyAsync(accountId, operatorName,
                    "payment.refund-query", false, "operation-failed",
                    "CONFIGURATION_ERROR").ConfigureAwait(false);
                return WeixinPaymentRefundQueryResult.Failure(
                    accountId, "CONFIGURATION_ERROR",
                    "WeChat Pay refund query could not be started.");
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

        public static WeixinPaymentInputValidation ValidateRefundRequest(
            string transactionId,
            string outTradeNo,
            string outRefundNo,
            int totalFee,
            int refundFee,
            string refundDescription)
        {
            var identifierValidation = ValidateExactlyOneIdentifier(
                transactionId, outTradeNo,
                "REFUND_ORDER_IDENTIFIER_REQUIRED",
                "Provide exactly one transaction ID or merchant order number.",
                "REFUND_ORDER_IDENTIFIER_TOO_LONG",
                "The refund order identifier is too long.");
            if (!identifierValidation.IsValid)
            {
                return identifierValidation;
            }

            var refundNumberValidation = ValidateIdentifier(
                outRefundNo, "REFUND_NUMBER_REQUIRED",
                "Provide a merchant refund number.",
                "REFUND_NUMBER_TOO_LONG",
                "The merchant refund number is too long.");
            if (!refundNumberValidation.IsValid)
            {
                return refundNumberValidation;
            }

            if (totalFee <= 0)
            {
                return WeixinPaymentInputValidation.Invalid(
                    "TOTAL_FEE_INVALID",
                    "The original order amount must be greater than zero.");
            }

            if (refundFee <= 0)
            {
                return WeixinPaymentInputValidation.Invalid(
                    "REFUND_FEE_INVALID",
                    "The refund amount must be greater than zero.");
            }

            if (refundFee > totalFee)
            {
                return WeixinPaymentInputValidation.Invalid(
                    "REFUND_FEE_EXCEEDS_TOTAL",
                    "The refund amount cannot exceed the original order amount.");
            }

            if (!string.IsNullOrWhiteSpace(refundDescription)
                && refundDescription.Trim().Length > 80)
            {
                return WeixinPaymentInputValidation.Invalid(
                    "REFUND_DESCRIPTION_TOO_LONG",
                    "The refund description is too long.");
            }

            return WeixinPaymentInputValidation.Valid();
        }

        public static WeixinPaymentInputValidation ValidateRefundQuery(
            string transactionId,
            string outTradeNo,
            string outRefundNo,
            string refundId)
        {
            var identifiers = new[] { transactionId, outTradeNo, outRefundNo, refundId };
            var provided = 0;
            foreach (var identifier in identifiers)
            {
                if (!string.IsNullOrWhiteSpace(identifier))
                {
                    provided++;
                    if (identifier.Trim().Length > 64)
                    {
                        return WeixinPaymentInputValidation.Invalid(
                            "REFUND_IDENTIFIER_TOO_LONG",
                            "The refund identifier is too long.");
                    }
                }
            }

            return provided == 1
                ? WeixinPaymentInputValidation.Valid()
                : WeixinPaymentInputValidation.Invalid(
                    "REFUND_IDENTIFIER_REQUIRED",
                    "Provide exactly one refund query identifier.");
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

        private static WeixinPaymentInputValidation ValidateExactlyOneIdentifier(
            string first,
            string second,
            string requiredErrorCode,
            string requiredErrorMessage,
            string tooLongErrorCode,
            string tooLongErrorMessage)
        {
            var hasFirst = !string.IsNullOrWhiteSpace(first);
            var hasSecond = !string.IsNullOrWhiteSpace(second);
            if (hasFirst == hasSecond)
            {
                return WeixinPaymentInputValidation.Invalid(
                    requiredErrorCode, requiredErrorMessage);
            }

            return (hasFirst ? first : second).Trim().Length > 64
                ? WeixinPaymentInputValidation.Invalid(
                    tooLongErrorCode,
                    tooLongErrorMessage)
                : WeixinPaymentInputValidation.Valid();
        }

        private static WeixinPaymentInputValidation ValidateIdentifier(
            string value,
            string requiredErrorCode,
            string requiredErrorMessage,
            string tooLongErrorCode,
            string tooLongErrorMessage)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return WeixinPaymentInputValidation.Invalid(
                    requiredErrorCode, requiredErrorMessage);
            }

            return value.Trim().Length > 64
                ? WeixinPaymentInputValidation.Invalid(
                    tooLongErrorCode, tooLongErrorMessage)
                : WeixinPaymentInputValidation.Valid();
        }

        public Task<WeixinPaymentMerchantConfiguration> GetMerchantConfigurationAsync(
            int accountId)
            => GetConfigurationAsync(accountId);

        private async Task<WeixinPaymentMerchantConfiguration> GetConfigurationAsync(
            int accountId, bool requiresCertificate = false)
        {
            if (_configurationSource != null)
            {
                var sourceConfiguration = await _configurationSource
                    .GetAsync(accountId).ConfigureAwait(false);
                ValidateConfiguration(sourceConfiguration, requiresCertificate);
                return sourceConfiguration;
            }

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

            string certificateSecret = null;
            if (requiresCertificate)
            {
                if (string.IsNullOrWhiteSpace(account.TenPayV3CertPath))
                {
                    throw new PaymentConfigurationException(
                        "CERTIFICATE_PATH_REQUIRED",
                        "A merchant certificate is required for refund requests.");
                }

                if (!File.Exists(account.TenPayV3CertPath))
                {
                    throw new PaymentConfigurationException(
                        "CERTIFICATE_NOT_FOUND",
                        "The configured merchant certificate file could not be found.");
                }

                try
                {
                    certificateSecret = _accounts.Unprotect(
                        account.TenPayV3CertSecretProtected);
                }
                catch (Exception)
                {
                    throw new PaymentConfigurationException(
                        "CERTIFICATE_SECRET_UNREADABLE",
                        "The merchant certificate password could not be read.");
                }

                if (string.IsNullOrWhiteSpace(certificateSecret))
                {
                    throw new PaymentConfigurationException(
                        "CERTIFICATE_SECRET_REQUIRED",
                        "The merchant certificate password is required.");
                }
            }

            var configuration = new WeixinPaymentMerchantConfiguration(
                accountId,
                account.Name,
                account.TenPayV3AppId.Trim(),
                account.TenPayV3MchId.Trim(),
                key,
                hasSubAppId ? account.TenPayV3SubAppId.Trim() : null,
                hasSubMchId ? account.TenPayV3SubMchId.Trim() : null,
                account.TenPayV3CertPath,
                certificateSecret,
                account.TenPayV3TenpayNotify);
            ValidateConfiguration(configuration, requiresCertificate);
            return configuration;
        }

        private static void ValidateConfiguration(
            WeixinPaymentMerchantConfiguration configuration,
            bool requiresCertificate)
        {
            if (configuration == null)
            {
                throw new PaymentConfigurationException(
                    "NO_CONFIGURATION",
                    "No WeChat Pay merchant configuration was found.");
            }

            if (!configuration.Enabled)
            {
                throw new PaymentConfigurationException(
                    "ACCOUNT_DISABLED",
                    "The selected WeChat Pay merchant configuration is disabled.");
            }

            if (string.IsNullOrWhiteSpace(configuration.AppId)
                || string.IsNullOrWhiteSpace(configuration.MerchantId)
                || string.IsNullOrWhiteSpace(configuration.Key))
            {
                throw new PaymentConfigurationException(
                    "CONFIGURATION_INCOMPLETE",
                    "The merchant AppId, merchant ID, and legacy payment key are required.");
            }

            var hasSubAppId = !string.IsNullOrWhiteSpace(configuration.SubAppId);
            var hasSubMchId = !string.IsNullOrWhiteSpace(configuration.SubMerchantId);
            if (hasSubAppId != hasSubMchId)
            {
                throw new PaymentConfigurationException(
                    "SUB_MERCHANT_CONFIGURATION_INVALID",
                    "Both sub-merchant AppId and sub-merchant ID are required together.");
            }

            if (requiresCertificate)
            {
                if (string.IsNullOrWhiteSpace(configuration.CertificatePath))
                {
                    throw new PaymentConfigurationException(
                        "CERTIFICATE_PATH_REQUIRED",
                        "A merchant certificate is required for refund requests.");
                }

                if (string.IsNullOrWhiteSpace(configuration.CertificateSecret))
                {
                    throw new PaymentConfigurationException(
                        "CERTIFICATE_SECRET_REQUIRED",
                        "The merchant certificate password is required.");
                }
            }
        }

        private async Task RecordAuditSafelyAsync(
            int accountId, string operatorName, string action, bool success,
            string detail, string errorCode)
        {
            if (_auditSink != null)
            {
                await _auditSink.RecordAsync(accountId, PlatformType.TenPayV3,
                    operatorName, action, success, detail, errorCode)
                    .ConfigureAwait(false);
                return;
            }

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

        public sealed class WeixinPaymentMerchantConfiguration
        {
            public int AccountId { get; }
            public string AccountName { get; }
            public bool Enabled { get; }
            public string AppId { get; }
            public string MerchantId { get; }
            public string Key { get; }
            public string SubAppId { get; }
            public string SubMerchantId { get; }
            public string CertificatePath { get; }
            public string CertificateSecret { get; }
            public string NotifyUrl { get; }

            public WeixinPaymentMerchantConfiguration(
                int accountId,
                string accountName,
                string appId,
                string merchantId,
                string key,
                string subAppId,
                string subMerchantId,
                string certificatePath = null,
                string certificateSecret = null,
                string notifyUrl = null,
                bool enabled = true)
            {
                AccountId = accountId;
                AccountName = accountName;
                Enabled = enabled;
                AppId = appId;
                MerchantId = merchantId;
                Key = key;
                SubAppId = subAppId;
                SubMerchantId = subMerchantId;
                CertificatePath = certificatePath;
                CertificateSecret = certificateSecret;
                NotifyUrl = notifyUrl;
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

            public TenPayV3RefundRequestData CreateRefundRequest(
                string transactionId,
                string outTradeNo,
                string outRefundNo,
                int totalFee,
                int refundFee,
                string refundDescription)
            {
                return SubMerchantId == null
                    ? new TenPayV3RefundRequestData(
                        AppId, MerchantId, Key, null,
                        Guid.NewGuid().ToString("N"), transactionId, outTradeNo,
                        outRefundNo, totalFee, refundFee, MerchantId,
                        null, refundDescription, NotifyUrl, "CNY", "MD5")
                    : new TenPayV3RefundRequestData(
                        AppId, MerchantId, SubAppId, SubMerchantId, Key, null,
                        Guid.NewGuid().ToString("N"), transactionId, outTradeNo,
                        outRefundNo, totalFee, refundFee, MerchantId, null,
                        refundDescription, NotifyUrl, "CNY", "MD5");
            }

            public TenPayV3RefundQueryRequestData CreateRefundQueryRequest(
                string transactionId,
                string outTradeNo,
                string outRefundNo,
                string refundId)
            {
                return new TenPayV3RefundQueryRequestData(
                    AppId, MerchantId, Key, Guid.NewGuid().ToString("N"), null,
                    transactionId, outTradeNo, outRefundNo, refundId,
                    SubAppId, SubMerchantId, null, "MD5");
            }
        }
    }

    public interface IWeixinPaymentSdk
    {
        Task<OrderQueryResult> OrderQueryAsync(TenPayV3OrderQueryRequestData request);
        Task<CloseOrderResult> CloseOrderAsync(TenPayV3CloseOrderRequestData request);
    }

    public interface IWeixinPaymentRefundSdk
    {
        Task<RefundResult> RefundAsync(
            IServiceProvider serviceProvider,
            TenPayV3RefundRequestData request,
            WeixinPaymentOrderService.WeixinPaymentMerchantConfiguration configuration);

        Task<RefundQueryResult> RefundQueryAsync(
            TenPayV3RefundQueryRequestData request);
    }

    public interface IWeixinPaymentMerchantConfigurationSource
    {
        Task<WeixinPaymentOrderService.WeixinPaymentMerchantConfiguration> GetAsync(
            int accountId);
    }

    public interface IWeixinPaymentAuditSink
    {
        Task RecordAsync(
            int accountId,
            PlatformType platformType,
            string operatorName,
            string action,
            bool success,
            string detail,
            string errorCode);
    }

    public sealed class LegacyTenPayV3Sdk : IWeixinPaymentSdk, IWeixinPaymentRefundSdk
    {
        public Task<OrderQueryResult> OrderQueryAsync(TenPayV3OrderQueryRequestData request)
            => TenPayV3.OrderQueryAsync(request);

        public Task<CloseOrderResult> CloseOrderAsync(TenPayV3CloseOrderRequestData request)
            => TenPayV3.CloseOrderAsync(request);

        public async Task<RefundResult> RefundAsync(
            IServiceProvider serviceProvider,
            TenPayV3RefundRequestData request,
            WeixinPaymentOrderService.WeixinPaymentMerchantConfiguration configuration)
        {
            RegisterMerchantCertificate(configuration);
            using var certificateServiceProvider =
                new CertificateServiceProvider(
                    serviceProvider ?? CommonDI.CommonSP, configuration);
            return await TenPayV3.RefundAsync(
                certificateServiceProvider, request).ConfigureAwait(false);
        }

        public Task<RefundQueryResult> RefundQueryAsync(
            TenPayV3RefundQueryRequestData request)
            => TenPayV3.RefundQueryAsync(request);

        private static void RegisterMerchantCertificate(
            WeixinPaymentOrderService.WeixinPaymentMerchantConfiguration configuration)
        {
            if (configuration == null
                || string.IsNullOrWhiteSpace(configuration.CertificatePath)
                || string.IsNullOrWhiteSpace(configuration.CertificateSecret))
            {
                throw new InvalidOperationException(
                    "The merchant certificate is required for refund requests.");
            }

            if (!File.Exists(configuration.CertificatePath))
            {
                throw new FileNotFoundException(
                    "The configured merchant certificate file could not be found.",
                    configuration.CertificatePath);
            }

            try
            {
                using var certificate = X509CertificateLoader.LoadPkcs12FromFile(
                    configuration.CertificatePath, configuration.CertificateSecret);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    "The configured merchant certificate could not be loaded.", ex);
            }

            var info = new TenPayV3Info(
                configuration.AppId,
                null,
                configuration.MerchantId,
                configuration.Key,
                configuration.CertificatePath,
                configuration.CertificateSecret,
                configuration.SubAppId,
                null,
                configuration.SubMerchantId,
                configuration.NotifyUrl,
                null);
            lock (TenPayV3InfoCollection.Data)
            {
                TenPayV3InfoCollection.Register(info, null);
            }
        }

        private sealed class CertificateServiceProvider : IServiceProvider, IDisposable
        {
            private readonly IServiceProvider _inner;
            private readonly CertificateHttpClientFactory _httpClientFactory;

            public CertificateServiceProvider(
                IServiceProvider inner,
                WeixinPaymentOrderService.WeixinPaymentMerchantConfiguration configuration)
            {
                _inner = inner;
                _httpClientFactory = new CertificateHttpClientFactory(
                    inner?.GetService(typeof(IHttpClientFactory))
                        as IHttpClientFactory,
                    TenPayHelper.GetRegisterKey(
                        configuration.MerchantId, configuration.SubMerchantId),
                    configuration.CertificatePath,
                    configuration.CertificateSecret);
            }

            public object GetService(Type serviceType)
            {
                return serviceType == typeof(IHttpClientFactory)
                    ? _httpClientFactory
                    : _inner?.GetService(serviceType);
            }

            public void Dispose() => _httpClientFactory.Dispose();
        }

        private sealed class CertificateHttpClientFactory : IHttpClientFactory, IDisposable
        {
            private readonly IHttpClientFactory _inner;
            private readonly string _certificateClientName;
            private readonly string _certificatePath;
            private readonly string _certificateSecret;
            private HttpClient _certificateClient;

            public CertificateHttpClientFactory(
                IHttpClientFactory inner,
                string certificateClientName,
                string certificatePath,
                string certificateSecret)
            {
                _inner = inner;
                _certificateClientName = certificateClientName;
                _certificatePath = certificatePath;
                _certificateSecret = certificateSecret;
            }

            public HttpClient CreateClient(string name)
            {
                if (!string.Equals(name, _certificateClientName,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return _inner?.CreateClient(name)
                        ?? new HttpClient();
                }

                if (_certificateClient == null)
                {
                    var certificate = X509CertificateLoader.LoadPkcs12FromFile(
                        _certificatePath, _certificateSecret);
                    var handler = new HttpClientHandler();
                    handler.ClientCertificates.Add(certificate);
                    _certificateClient = new HttpClient(handler);
                }

                return _certificateClient;
            }

            public void Dispose()
            {
                _certificateClient?.Dispose();
                _certificateClient = null;
            }
        }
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

    public sealed record WeixinPaymentRefundResult(
        int AccountId,
        string AccountName,
        string MerchantId,
        bool Success,
        string ErrorCode,
        string ErrorMessage,
        string TransactionId,
        string OutTradeNo,
        string OutRefundNo,
        string RefundId,
        string TotalFee,
        string RefundFee,
        string SettlementRefundFee,
        string FeeType,
        string CashRefundFee)
    {
        public static WeixinPaymentRefundResult Failure(
            int accountId, string errorCode, string errorMessage)
            => new(accountId, null, null, false, errorCode, errorMessage,
                null, null, null, null, null, null, null, null, null);
    }

    public sealed record WeixinPaymentRefundQueryResult(
        int AccountId,
        string AccountName,
        string MerchantId,
        bool Success,
        string ErrorCode,
        string ErrorMessage,
        string TransactionId,
        string OutTradeNo,
        string TotalFee,
        string SettlementTotalFee,
        string FeeType,
        string RefundCount,
        IReadOnlyList<WeixinPaymentRefundRecordResult> Refunds)
    {
        public static WeixinPaymentRefundQueryResult Failure(
            int accountId, string errorCode, string errorMessage)
            => new(accountId, null, null, false, errorCode, errorMessage,
                null, null, null, null, null, null,
                Array.Empty<WeixinPaymentRefundRecordResult>());
    }

    public sealed record WeixinPaymentRefundRecordResult(
        string OutRefundNo,
        string RefundId,
        string Status,
        int RefundFee,
        int SettlementRefundFee,
        string Channel,
        string ReceiveAccount,
        string SuccessTime);
}

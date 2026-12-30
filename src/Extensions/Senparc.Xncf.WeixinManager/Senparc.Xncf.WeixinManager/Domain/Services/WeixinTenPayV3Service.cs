/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinTenPayV3Service.cs
    File description: Modern WeChat Pay API v3 merchant operations.

    Created by: Senparc - 20261227

----------------------------------------------------------------*/

using Senparc.Weixin;
using Senparc.Weixin.Entities;
using Senparc.Weixin.TenPayV3.Apis;
using Senparc.Weixin.TenPayV3.Apis.BasePay;
using Senparc.Weixin.TenPayV3.Apis.Entities;
using System;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    /// <summary>
    /// Executes modern WeChat Pay API v3 merchant operations. This service is
    /// intentionally separate from <see cref="WeixinPaymentOrderService"/>, which
    /// retains the legacy XML payment workflows.
    /// </summary>
    public sealed class WeixinTenPayV3Service
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinAuditLogService _audit;
        private readonly IWeixinTenPayV3Sdk _sdk;
        private readonly IWeixinTenPayV3MerchantConfigurationSource _configurationSource;
        private readonly IWeixinPaymentAuditSink _auditSink;

        public WeixinTenPayV3Service(
            WeixinPlatformAccountService accounts,
            WeixinAuditLogService audit,
            IWeixinTenPayV3Sdk sdk = null,
            IWeixinTenPayV3MerchantConfigurationSource configurationSource = null,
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
            _sdk = sdk ?? new SenparcWeixinTenPayV3Sdk();
            _configurationSource = configurationSource;
            _auditSink = auditSink;
        }

        public async Task<WeixinTenPayV3OrderResult> QueryOrderAsync(
            int accountId,
            string transactionId,
            string outTradeNo,
            string operatorName)
        {
            var validation = ValidateOrderQuery(transactionId, outTradeNo);
            if (!validation.IsValid)
            {
                await RecordAuditSafelyAsync(accountId, operatorName, "payment.apiv3.order-query",
                    false, "invalid-input", validation.ErrorCode).ConfigureAwait(false);
                return WeixinTenPayV3OrderResult.Failure(
                    accountId, validation.ErrorCode, validation.ErrorMessage);
            }

            try
            {
                var configuration = await GetConfigurationAsync(accountId).ConfigureAwait(false);
                var orderNo = (string.IsNullOrWhiteSpace(transactionId) ? outTradeNo : transactionId).Trim();
                var response = string.IsNullOrWhiteSpace(transactionId)
                    ? await _sdk.QueryByOutTradeNoAsync(
                        configuration, CreateQueryRequest(configuration, orderNo))
                        .ConfigureAwait(false)
                    : await _sdk.QueryByTransactionIdAsync(
                        configuration, CreateQueryRequest(configuration, orderNo))
                        .ConfigureAwait(false);

                var result = MapOrderResult(accountId, configuration, response);
                await RecordAuditSafelyAsync(
                    accountId, operatorName, "payment.apiv3.order-query", result.Success,
                    result.Success ? "query-completed" : "provider-rejected",
                    result.ErrorCode).ConfigureAwait(false);
                return result;
            }
            catch (WeixinTenPayV3ConfigurationException ex)
            {
                await RecordAuditSafelyAsync(accountId, operatorName,
                    "payment.apiv3.order-query", false, "configuration-invalid",
                    ex.ErrorCode).ConfigureAwait(false);
                return WeixinTenPayV3OrderResult.Failure(
                    accountId, ex.ErrorCode, ex.Message);
            }
            catch (Exception)
            {
                await RecordAuditSafelyAsync(accountId, operatorName,
                    "payment.apiv3.order-query", false, "sdk-call-failed",
                    "SDK_ERROR").ConfigureAwait(false);
                return WeixinTenPayV3OrderResult.Failure(
                    accountId, "SDK_ERROR",
                    "WeChat Pay API v3 order query could not be completed.");
            }
        }

        public async Task<WeixinTenPayV3CloseResult> CloseOrderAsync(
            int accountId,
            string outTradeNo,
            string operatorName)
        {
            var validation = ValidateIdentifier(
                outTradeNo, "MERCHANT_ORDER_REQUIRED",
                "Provide a merchant order number.", "MERCHANT_ORDER_TOO_LONG",
                "The merchant order number is too long.");
            if (!validation.IsValid)
            {
                await RecordAuditSafelyAsync(accountId, operatorName, "payment.apiv3.order-close",
                    false, "invalid-input", validation.ErrorCode).ConfigureAwait(false);
                return WeixinTenPayV3CloseResult.Failure(
                    accountId, validation.ErrorCode, validation.ErrorMessage);
            }

            try
            {
                var configuration = await GetConfigurationAsync(accountId).ConfigureAwait(false);
                var response = await _sdk.CloseOrderAsync(
                    configuration, CreateCloseRequest(configuration, outTradeNo.Trim()))
                    .ConfigureAwait(false);
                var result = MapCloseResult(accountId, configuration, response);
                await RecordAuditSafelyAsync(
                    accountId, operatorName, "payment.apiv3.order-close", result.Success,
                    result.Success ? "close-completed" : "provider-rejected",
                    result.ErrorCode).ConfigureAwait(false);
                return result;
            }
            catch (WeixinTenPayV3ConfigurationException ex)
            {
                await RecordAuditSafelyAsync(accountId, operatorName,
                    "payment.apiv3.order-close", false, "configuration-invalid",
                    ex.ErrorCode).ConfigureAwait(false);
                return WeixinTenPayV3CloseResult.Failure(
                    accountId, ex.ErrorCode, ex.Message);
            }
            catch (Exception)
            {
                await RecordAuditSafelyAsync(accountId, operatorName,
                    "payment.apiv3.order-close", false, "sdk-call-failed",
                    "SDK_ERROR").ConfigureAwait(false);
                return WeixinTenPayV3CloseResult.Failure(
                    accountId, "SDK_ERROR",
                    "WeChat Pay API v3 close order could not be completed.");
            }
        }

        public async Task<WeixinTenPayV3RefundResult> QueryRefundAsync(
            int accountId,
            string outRefundNo,
            string operatorName)
        {
            var validation = ValidateIdentifier(
                outRefundNo, "REFUND_NUMBER_REQUIRED",
                "Provide a merchant refund number.", "REFUND_NUMBER_TOO_LONG",
                "The merchant refund number is too long.");
            if (!validation.IsValid)
            {
                await RecordAuditSafelyAsync(accountId, operatorName, "payment.apiv3.refund-query",
                    false, "invalid-input", validation.ErrorCode).ConfigureAwait(false);
                return WeixinTenPayV3RefundResult.Failure(
                    accountId, validation.ErrorCode, validation.ErrorMessage);
            }

            try
            {
                var configuration = await GetConfigurationAsync(accountId).ConfigureAwait(false);
                var response = await _sdk.QueryRefundAsync(
                    configuration, CreateRefundQueryRequest(configuration, outRefundNo.Trim()))
                    .ConfigureAwait(false);
                var result = MapRefundResult(accountId, configuration, response);
                await RecordAuditSafelyAsync(
                    accountId, operatorName, "payment.apiv3.refund-query", result.Success,
                    result.Success ? "refund-query-completed" : "provider-rejected",
                    result.ErrorCode).ConfigureAwait(false);
                return result;
            }
            catch (WeixinTenPayV3ConfigurationException ex)
            {
                await RecordAuditSafelyAsync(accountId, operatorName,
                    "payment.apiv3.refund-query", false, "configuration-invalid",
                    ex.ErrorCode).ConfigureAwait(false);
                return WeixinTenPayV3RefundResult.Failure(
                    accountId, ex.ErrorCode, ex.Message);
            }
            catch (Exception)
            {
                await RecordAuditSafelyAsync(accountId, operatorName,
                    "payment.apiv3.refund-query", false, "sdk-call-failed",
                    "SDK_ERROR").ConfigureAwait(false);
                return WeixinTenPayV3RefundResult.Failure(
                    accountId, "SDK_ERROR",
                    "WeChat Pay API v3 refund query could not be completed.");
            }
        }

        public async Task<WeixinTenPayV3RefundResult> RequestRefundAsync(
            int accountId,
            string transactionId,
            string outTradeNo,
            string outRefundNo,
            int totalFee,
            int refundFee,
            string reason,
            string operatorName)
        {
            var validation = ValidateRefundRequest(
                transactionId, outTradeNo, outRefundNo, totalFee, refundFee, reason);
            if (!validation.IsValid)
            {
                await RecordAuditSafelyAsync(accountId, operatorName,
                    "payment.apiv3.refund-request", false, "invalid-input",
                    validation.ErrorCode).ConfigureAwait(false);
                return WeixinTenPayV3RefundResult.Failure(
                    accountId, validation.ErrorCode, validation.ErrorMessage);
            }

            try
            {
                var configuration = await GetConfigurationAsync(accountId).ConfigureAwait(false);
                var response = await _sdk.RequestRefundAsync(
                    configuration,
                    CreateRefundRequest(
                        configuration, transactionId?.Trim(), outTradeNo?.Trim(),
                        outRefundNo.Trim(), totalFee, refundFee, reason?.Trim()))
                    .ConfigureAwait(false);
                var result = MapRefundResult(accountId, configuration, response);
                await RecordAuditSafelyAsync(
                    accountId, operatorName, "payment.apiv3.refund-request", result.Success,
                    result.Success ? "refund-request-completed" : "provider-rejected",
                    result.ErrorCode).ConfigureAwait(false);
                return result;
            }
            catch (WeixinTenPayV3ConfigurationException ex)
            {
                await RecordAuditSafelyAsync(accountId, operatorName,
                    "payment.apiv3.refund-request", false, "configuration-invalid",
                    ex.ErrorCode).ConfigureAwait(false);
                return WeixinTenPayV3RefundResult.Failure(
                    accountId, ex.ErrorCode, ex.Message);
            }
            catch (Exception)
            {
                await RecordAuditSafelyAsync(accountId, operatorName,
                    "payment.apiv3.refund-request", false, "sdk-call-failed",
                    "SDK_ERROR").ConfigureAwait(false);
                return WeixinTenPayV3RefundResult.Failure(
                    accountId, "SDK_ERROR",
                    "WeChat Pay API v3 refund request could not be completed.");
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

            return ValidateLength(
                hasTransactionId ? transactionId : outTradeNo,
                "ORDER_IDENTIFIER_TOO_LONG",
                "The order identifier is too long.");
        }

        public static WeixinPaymentInputValidation ValidateRefundRequest(
            string transactionId,
            string outTradeNo,
            string outRefundNo,
            int totalFee,
            int refundFee,
            string reason)
        {
            var orderValidation = ValidateOrderQuery(transactionId, outTradeNo);
            if (!orderValidation.IsValid)
            {
                return WeixinPaymentInputValidation.Invalid(
                    orderValidation.ErrorCode == "ORDER_IDENTIFIER_TOO_LONG"
                        ? "REFUND_ORDER_IDENTIFIER_TOO_LONG"
                        : "REFUND_ORDER_IDENTIFIER_REQUIRED",
                    orderValidation.ErrorCode == "ORDER_IDENTIFIER_TOO_LONG"
                        ? "The refund order identifier is too long."
                        : "Provide exactly one transaction ID or merchant order number.");
            }

            var refundValidation = ValidateIdentifier(
                outRefundNo, "REFUND_NUMBER_REQUIRED",
                "Provide a merchant refund number.", "REFUND_NUMBER_TOO_LONG",
                "The merchant refund number is too long.");
            if (!refundValidation.IsValid)
            {
                return refundValidation;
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

            return string.IsNullOrWhiteSpace(reason) || reason.Trim().Length <= 80
                ? WeixinPaymentInputValidation.Valid()
                : WeixinPaymentInputValidation.Invalid(
                    "REFUND_REASON_TOO_LONG",
                    "The refund reason is too long.");
        }

        private async Task<WeixinTenPayV3MerchantConfiguration> GetConfigurationAsync(
            int accountId)
        {
            if (_configurationSource != null)
            {
                var sourceConfiguration = await _configurationSource.GetAsync(accountId)
                    .ConfigureAwait(false);
                ValidateConfiguration(sourceConfiguration);
                return sourceConfiguration;
            }

            var account = await _accounts.GetObjectAsync(
                z => z.Id == accountId && z.PlatformType == PlatformType.TenPayV3)
                .ConfigureAwait(false);
            if (account == null)
            {
                throw new WeixinTenPayV3ConfigurationException(
                    "NO_CONFIGURATION",
                    "No WeChat Pay API v3 merchant configuration was found.");
            }

            if (!account.Enabled)
            {
                throw new WeixinTenPayV3ConfigurationException(
                    "ACCOUNT_DISABLED",
                    "The selected WeChat Pay merchant configuration is disabled.");
            }

            try
            {
                var configuration = new WeixinTenPayV3MerchantConfiguration(
                    account.Id,
                    account.Name,
                    account.TenPayV3AppId,
                    account.TenPayV3MchId,
                    account.TenPayV3SubMchId,
                    _accounts.Unprotect(account.TenPayV3PrivateKeyProtected),
                    account.TenPayV3SerialNumber,
                    _accounts.Unprotect(account.TenPayV3ApiV3KeyProtected),
                    ParseEncryptionType(account.EncryptionType),
                    _accounts.Unprotect(account.TenPayV3TenPayPubKeyProtected),
                    account.TenPayV3TenPayPubKeyId);
                ValidateConfiguration(configuration);
                return configuration;
            }
            catch (WeixinTenPayV3ConfigurationException)
            {
                throw;
            }
            catch (Exception)
            {
                throw new WeixinTenPayV3ConfigurationException(
                    "CONFIGURATION_UNREADABLE",
                    "The protected WeChat Pay API v3 merchant configuration could not be read.");
            }
        }

        private static void ValidateConfiguration(
            WeixinTenPayV3MerchantConfiguration configuration)
        {
            if (configuration == null)
            {
                throw new WeixinTenPayV3ConfigurationException(
                    "NO_CONFIGURATION",
                    "No WeChat Pay API v3 merchant configuration was found.");
            }

            if (!configuration.Enabled)
            {
                throw new WeixinTenPayV3ConfigurationException(
                    "ACCOUNT_DISABLED",
                    "The selected WeChat Pay merchant configuration is disabled.");
            }

            if (string.IsNullOrWhiteSpace(configuration.MerchantId)
                || string.IsNullOrWhiteSpace(configuration.PrivateKey)
                || string.IsNullOrWhiteSpace(configuration.SerialNumber)
                || string.IsNullOrWhiteSpace(configuration.ApiV3Key)
                || !configuration.EncryptionType.HasValue)
            {
                throw new WeixinTenPayV3ConfigurationException(
                    "CONFIGURATION_INCOMPLETE",
                    "The merchant ID, private key, serial number, APIv3 key, and encryption type are required.");
            }

            if (!string.IsNullOrWhiteSpace(configuration.SubMerchantId)
                && string.Equals(configuration.SubMerchantId, configuration.MerchantId,
                    StringComparison.Ordinal))
            {
                throw new WeixinTenPayV3ConfigurationException(
                    "SUB_MERCHANT_CONFIGURATION_INVALID",
                    "The sub-merchant ID must differ from the service-provider merchant ID.");
            }
        }

        private static CertType? ParseEncryptionType(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            return Enum.TryParse<CertType>(value.Trim(), true, out var result)
                ? result
                : throw new WeixinTenPayV3ConfigurationException(
                    "ENCRYPTION_TYPE_INVALID",
                    "The merchant encryption type is not supported.");
        }

        private static QueryRequestData CreateQueryRequest(
            WeixinTenPayV3MerchantConfiguration configuration,
            string orderNo)
            => string.IsNullOrWhiteSpace(configuration.SubMerchantId)
                ? new QueryRequestData(configuration.MerchantId, orderNo)
                : new QueryRequestData(
                    configuration.MerchantId, configuration.SubMerchantId, orderNo);

        private static CloseRequestData CreateCloseRequest(
            WeixinTenPayV3MerchantConfiguration configuration,
            string outTradeNo)
            => string.IsNullOrWhiteSpace(configuration.SubMerchantId)
                ? new CloseRequestData(configuration.MerchantId, outTradeNo)
                : new CloseRequestData(
                    configuration.MerchantId, configuration.SubMerchantId, outTradeNo);

        private static RefundQueryRequestData CreateRefundQueryRequest(
            WeixinTenPayV3MerchantConfiguration configuration,
            string outRefundNo)
            => string.IsNullOrWhiteSpace(configuration.SubMerchantId)
                ? new RefundQueryRequestData(outRefundNo)
                : new RefundQueryRequestData(
                    configuration.SubMerchantId, outRefundNo);

        private static RefundRequestData CreateRefundRequest(
            WeixinTenPayV3MerchantConfiguration configuration,
            string transactionId,
            string outTradeNo,
            string outRefundNo,
            int totalFee,
            int refundFee,
            string reason)
        {
            var amount = new RefundRequestData.Amount(
                refundFee, null, totalFee, "CNY");
            return string.IsNullOrWhiteSpace(configuration.SubMerchantId)
                ? new RefundRequestData(
                    transactionId, outTradeNo, outRefundNo, reason, null, null, amount, null)
                : new RefundRequestData(
                    configuration.SubMerchantId, transactionId, outTradeNo, outRefundNo,
                    reason, null, null, amount, null);
        }

        private static WeixinTenPayV3OrderResult MapOrderResult(
            int accountId,
            WeixinTenPayV3MerchantConfiguration configuration,
            OrderReturnJson response)
        {
            var success = IsSuccessful(response);
            return new WeixinTenPayV3OrderResult(
                accountId,
                configuration.AccountName,
                configuration.MerchantId,
                success,
                GetErrorCode(response),
                GetErrorMessage(response, "WeChat Pay did not return a successful API v3 order query."),
                response?.transaction_id,
                response?.out_trade_no,
                response?.trade_state,
                response?.trade_state_desc,
                response?.trade_type,
                response?.amount?.total ?? 0,
                response?.amount?.currency) { SubMerchantId = configuration.SubMerchantId };
        }

        private static WeixinTenPayV3CloseResult MapCloseResult(
            int accountId,
            WeixinTenPayV3MerchantConfiguration configuration,
            ReturnJsonBase response)
        {
            var success = IsSuccessful(response);
            return new WeixinTenPayV3CloseResult(
                accountId,
                configuration.AccountName,
                configuration.MerchantId,
                success,
                GetErrorCode(response),
                GetErrorMessage(response, "WeChat Pay did not return a successful API v3 close-order result."))
                { SubMerchantId = configuration.SubMerchantId };
        }

        private static WeixinTenPayV3RefundResult MapRefundResult(
            int accountId,
            WeixinTenPayV3MerchantConfiguration configuration,
            RefundReturnJson response)
        {
            var success = IsSuccessful(response);
            return new WeixinTenPayV3RefundResult(
                accountId,
                configuration.AccountName,
                configuration.MerchantId,
                success,
                GetErrorCode(response),
                GetErrorMessage(response, "WeChat Pay did not return a successful API v3 refund result."),
                response?.transaction_id,
                response?.out_trade_no,
                response?.out_refund_no,
                response?.refund_id,
                response?.status,
                response?.amount?.total ?? 0,
                response?.amount?.refund ?? 0,
                response?.amount?.currency) { SubMerchantId = configuration.SubMerchantId };
        }

        private static bool IsSuccessful(ReturnJsonBase response)
            => response?.ResultCode?.Success == true
                && response.VerifySignSuccess == true;

        private static string GetErrorCode(ReturnJsonBase response)
            => IsSuccessful(response) ? null
                : response?.ResultCode?.ErrorCode ?? "SDK_ERROR";

        private static string GetErrorMessage(
            ReturnJsonBase response, string fallback)
            => IsSuccessful(response) ? null
                : response?.ResultCode?.ErrorMessage ?? fallback;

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

            return ValidateLength(value, tooLongErrorCode, tooLongErrorMessage);
        }

        private static WeixinPaymentInputValidation ValidateLength(
            string value, string errorCode, string errorMessage)
            => value.Trim().Length <= 64
                ? WeixinPaymentInputValidation.Valid()
                : WeixinPaymentInputValidation.Invalid(errorCode, errorMessage);

        private async Task RecordAuditSafelyAsync(
            int accountId,
            string operatorName,
            string action,
            bool success,
            string detail,
            string errorCode)
        {
            try
            {
                if (_auditSink != null)
                {
                    await _auditSink.RecordAsync(
                        accountId, PlatformType.TenPayV3, operatorName, action,
                        success, detail, errorCode).ConfigureAwait(false);
                    return;
                }

                await _audit.RecordAsync(
                    accountId, PlatformType.TenPayV3, operatorName, action,
                    success, detail, errorCode).ConfigureAwait(false);
            }
            catch (Exception)
            {
                // Audit failure must not expose credentials or change the provider result.
            }
        }
    }

    public sealed class WeixinTenPayV3MerchantConfiguration
    {
        public WeixinTenPayV3MerchantConfiguration(
            int accountId,
            string accountName,
            string appId,
            string merchantId,
            string subMerchantId,
            string privateKey,
            string serialNumber,
            string apiV3Key,
            CertType? encryptionType,
            string tenPayPublicKey = null,
            string tenPayPublicKeyId = null,
            bool enabled = true)
        {
            AccountId = accountId;
            AccountName = accountName;
            AppId = appId;
            MerchantId = merchantId;
            SubMerchantId = subMerchantId;
            PrivateKey = privateKey;
            SerialNumber = serialNumber;
            ApiV3Key = apiV3Key;
            EncryptionType = encryptionType;
            TenPayPublicKey = tenPayPublicKey;
            TenPayPublicKeyId = tenPayPublicKeyId;
            Enabled = enabled;
        }

        public int AccountId { get; }
        public string AccountName { get; }
        public bool Enabled { get; }
        public string AppId { get; }
        public string MerchantId { get; }
        public string SubMerchantId { get; }
        public string PrivateKey { get; }
        public string SerialNumber { get; }
        public string ApiV3Key { get; }
        public CertType? EncryptionType { get; }
        public string TenPayPublicKey { get; }
        public string TenPayPublicKeyId { get; }
    }

    public interface IWeixinTenPayV3MerchantConfigurationSource
    {
        Task<WeixinTenPayV3MerchantConfiguration> GetAsync(int accountId);
    }

    public interface IWeixinTenPayV3Sdk
    {
        Task<OrderReturnJson> QueryByTransactionIdAsync(
            WeixinTenPayV3MerchantConfiguration configuration,
            QueryRequestData request);

        Task<OrderReturnJson> QueryByOutTradeNoAsync(
            WeixinTenPayV3MerchantConfiguration configuration,
            QueryRequestData request);

        Task<ReturnJsonBase> CloseOrderAsync(
            WeixinTenPayV3MerchantConfiguration configuration,
            CloseRequestData request);

        Task<RefundReturnJson> QueryRefundAsync(
            WeixinTenPayV3MerchantConfiguration configuration,
            RefundQueryRequestData request);

        Task<RefundReturnJson> RequestRefundAsync(
            WeixinTenPayV3MerchantConfiguration configuration,
            RefundRequestData request);
    }

    /// <summary>
    /// Adapter from the account-scoped merchant configuration to the exact
    /// Senparc.Weixin.TenPayV3 API v3 calls.
    /// </summary>
    public sealed class SenparcWeixinTenPayV3Sdk : IWeixinTenPayV3Sdk
    {
        public Task<OrderReturnJson> QueryByTransactionIdAsync(
            WeixinTenPayV3MerchantConfiguration configuration,
            QueryRequestData request)
            => CreateApis(configuration).OrderQueryByTransactionIdAsync(request);

        public Task<OrderReturnJson> QueryByOutTradeNoAsync(
            WeixinTenPayV3MerchantConfiguration configuration,
            QueryRequestData request)
            => CreateApis(configuration).OrderQueryByOutTradeNoAsync(request);

        public Task<ReturnJsonBase> CloseOrderAsync(
            WeixinTenPayV3MerchantConfiguration configuration,
            CloseRequestData request)
            => CreateApis(configuration).CloseOrderAsync(request);

        public Task<RefundReturnJson> QueryRefundAsync(
            WeixinTenPayV3MerchantConfiguration configuration,
            RefundQueryRequestData request)
            => CreateApis(configuration).RefundQueryAsync(request);

        public Task<RefundReturnJson> RequestRefundAsync(
            WeixinTenPayV3MerchantConfiguration configuration,
            RefundRequestData request)
            => CreateApis(configuration).RefundAsync(request);

        private static BasePayApis CreateApis(
            WeixinTenPayV3MerchantConfiguration configuration)
        {
            var setting = new SenparcWeixinSettingItem
            {
                ItemKey = $"WeixinManager-TenPayV3-{configuration.AccountId}",
                TenPayV3_AppId = configuration.AppId,
                TenPayV3_MchId = configuration.MerchantId,
                TenPayV3_SubMchId = configuration.SubMerchantId,
                TenPayV3_PrivateKey = configuration.PrivateKey,
                TenPayV3_SerialNumber = configuration.SerialNumber,
                TenPayV3_APIv3Key = configuration.ApiV3Key,
                TenPayV3_TenPayPubKey = configuration.TenPayPublicKey,
                TenPayV3_TenPayPubKeyID = configuration.TenPayPublicKeyId,
                EncryptionType = configuration.EncryptionType
            };
            return new BasePayApis(setting);
        }
    }

    public sealed class WeixinTenPayV3ConfigurationException : Exception
    {
        public string ErrorCode { get; }

        public WeixinTenPayV3ConfigurationException(
            string errorCode, string message)
            : base(message)
        {
            ErrorCode = errorCode;
        }
    }

    public sealed record WeixinTenPayV3OrderResult(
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
        int TotalFee,
        string Currency)
    {
        internal string SubMerchantId { get; init; }
        public static WeixinTenPayV3OrderResult Failure(
            int accountId, string errorCode, string errorMessage)
            => new(accountId, null, null, false, errorCode, errorMessage,
                null, null, null, null, null, 0, null);
    }

    public sealed record WeixinTenPayV3CloseResult(
        int AccountId,
        string AccountName,
        string MerchantId,
        bool Success,
        string ErrorCode,
        string ErrorMessage)
    {
        internal string SubMerchantId { get; init; }
        public static WeixinTenPayV3CloseResult Failure(
            int accountId, string errorCode, string errorMessage)
            => new(accountId, null, null, false, errorCode, errorMessage);
    }

    public sealed record WeixinTenPayV3RefundResult(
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
        string Status,
        int TotalFee,
        int RefundFee,
        string Currency)
    {
        internal string SubMerchantId { get; init; }
        public static WeixinTenPayV3RefundResult Failure(
            int accountId, string errorCode, string errorMessage)
            => new(accountId, null, null, false, errorCode, errorMessage,
                null, null, null, null, null, 0, 0, null);
    }
}

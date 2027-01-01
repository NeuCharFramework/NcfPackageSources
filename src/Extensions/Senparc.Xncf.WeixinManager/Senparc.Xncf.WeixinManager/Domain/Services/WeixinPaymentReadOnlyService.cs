/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinPaymentReadOnlyService.cs
    File description: Safe legacy WeChat Pay customs and profit-sharing queries.

    Created by: Senparc - 20261227

    Modified by: Senparc - 20261227
    Change description: v1.1.0-preview.9 Expand WeixinManager platform administration and operational workflows.

    Modified by: Senparc - 20261231
    Change description: v1.1.2-preview.12 Add opt-in red packet record queries.

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using Microsoft.Extensions.Configuration;
using Senparc.Weixin;
using Senparc.Weixin.TenPay.V3;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    /// <summary>
    /// Provides read-only legacy TenPay queries. Merchant credentials are obtained
    /// through the validated payment configuration workflow and never returned to
    /// the caller.
    /// </summary>
    public sealed partial class WeixinPaymentReadOnlyService
    {
        private readonly WeixinPaymentOrderService _payments;
        private readonly WeixinAuditLogService _audit;
        private readonly IWeixinPaymentCustomsDeclarationSdk _customsSdk;
        private readonly IWeixinPaymentProfitSharingSdk _profitSharingSdk;
        private readonly IWeixinPaymentMerchantConfigurationSource _configurationSource;
        private readonly IWeixinPaymentAuditSink _auditSink;

        public WeixinPaymentReadOnlyService(
            WeixinPaymentOrderService payments,
            WeixinAuditLogService audit,
            IWeixinPaymentCustomsDeclarationSdk customsSdk = null,
            IWeixinPaymentProfitSharingSdk profitSharingSdk = null,
            IWeixinPaymentMerchantConfigurationSource configurationSource = null,
            IWeixinPaymentAuditSink auditSink = null,
            IWeixinPaymentRedPackSdk redPackSdk = null,
            IConfiguration settings = null)
        {
            if (payments == null && configurationSource == null)
            {
                throw new ArgumentNullException(nameof(payments));
            }

            if (audit == null && auditSink == null)
            {
                throw new ArgumentNullException(nameof(audit));
            }

            _payments = payments;
            _audit = audit;
            _customsSdk = customsSdk ?? new LegacyTenPayV3CustomsDeclarationSdk();
            _profitSharingSdk = profitSharingSdk ?? new LegacyTenPayV3ProfitSharingSdk();
            _configurationSource = configurationSource;
            _auditSink = auditSink;
            _redPackSdk = redPackSdk ?? new LegacyRedPackSdk();
            RedPackQueriesEnabled = bool.TryParse(settings?[RedPackSetting], out var enabled) && enabled;
        }

        public async Task<WeixinPaymentCustomsDeclarationQueryResult>
            QueryCustomsDeclarationAsync(
                int accountId,
                string customs,
                string transactionId,
                string outTradeNo,
                string subOrderNo,
                string subOrderId,
                string operatorName)
        {
            if (accountId <= 0)
            {
                await RecordAuditSafelyAsync(
                    accountId, operatorName, CustomsAction, false,
                    "invalid-input", "ACCOUNT_REQUIRED").ConfigureAwait(false);
                return WeixinPaymentCustomsDeclarationQueryResult.Failure(
                    accountId, "ACCOUNT_REQUIRED",
                    "A WeChat Pay merchant account is required.");
            }

            var validation = ValidateCustomsDeclarationQuery(
                customs, transactionId, outTradeNo, subOrderNo, subOrderId);
            if (!validation.IsValid)
            {
                await RecordAuditSafelyAsync(
                    accountId, operatorName, CustomsAction, false,
                    "invalid-input", validation.ErrorCode).ConfigureAwait(false);
                return WeixinPaymentCustomsDeclarationQueryResult.Failure(
                    accountId, validation.ErrorCode, validation.ErrorMessage);
            }

            try
            {
                var configuration = await GetConfigurationAsync(accountId)
                    .ConfigureAwait(false);
                var request = new CustomsDeclareQueryRequestData
                {
                    appid = configuration.AppId,
                    mch_id = configuration.MerchantId,
                    customs = customs.Trim(),
                    transaction_id = TrimOrNull(transactionId),
                    out_trade_no = TrimOrNull(outTradeNo),
                    sub_order_no = TrimOrNull(subOrderNo),
                    sub_order_id = TrimOrNull(subOrderId)
                };

                CustomsDeclareQueryResult response;
                try
                {
                    response = await _customsSdk.QueryAsync(
                        request, configuration.Key).ConfigureAwait(false);
                }
                catch (Exception)
                {
                    await RecordAuditSafelyAsync(
                        accountId, operatorName, CustomsAction, false,
                        "sdk-call-failed", "SDK_ERROR").ConfigureAwait(false);
                    return WeixinPaymentCustomsDeclarationQueryResult.Failure(
                        accountId, "SDK_ERROR",
                        "WeChat Pay customs declaration query could not be completed.");
                }

                var responseValidation = ValidateCustomsResponse(response);
                if (!responseValidation.IsValid)
                {
                    await RecordAuditSafelyAsync(
                        accountId, operatorName, CustomsAction, false,
                        responseValidation.Detail, responseValidation.ErrorCode)
                        .ConfigureAwait(false);
                    return WeixinPaymentCustomsDeclarationQueryResult.Failure(
                        accountId, responseValidation.ErrorCode,
                        responseValidation.ErrorMessage);
                }

                var subOrders = (response.sub_orders ?? new List<CustomsDeclareQueryItem>())
                    .Select(z => new WeixinPaymentCustomsDeclarationItemResult(
                        z.sub_order_no,
                        z.sub_order_id,
                        z.mch_customs_no,
                        z.customs,
                        z.fee_type,
                        z.order_fee,
                        z.duty,
                        z.transport_fee,
                        z.product_fee,
                        z.state,
                        z.explanation,
                        z.modify_time,
                        z.cert_check_result))
                    .ToArray();

                await RecordAuditSafelyAsync(
                    accountId, operatorName, CustomsAction, true,
                    "query-completed", null).ConfigureAwait(false);
                return new WeixinPaymentCustomsDeclarationQueryResult(
                    accountId,
                    configuration.AccountName,
                    configuration.MerchantId,
                    true,
                    null,
                    null,
                    request.customs,
                    response.transaction_id,
                    response.count,
                    response.verify_department,
                    response.verify_department_trade_id,
                    subOrders);
            }
            catch (PaymentConfigurationException ex)
            {
                await RecordAuditSafelyAsync(
                    accountId, operatorName, CustomsAction, false,
                    "configuration-invalid", ex.ErrorCode).ConfigureAwait(false);
                return WeixinPaymentCustomsDeclarationQueryResult.Failure(
                    accountId, ex.ErrorCode, ex.Message);
            }
            catch (Exception)
            {
                await RecordAuditSafelyAsync(
                    accountId, operatorName, CustomsAction, false,
                    "operation-failed", "CONFIGURATION_ERROR").ConfigureAwait(false);
                return WeixinPaymentCustomsDeclarationQueryResult.Failure(
                    accountId, "CONFIGURATION_ERROR",
                    "WeChat Pay customs declaration query could not be started.");
            }
        }

        public async Task<WeixinPaymentProfitSharingQueryResult>
            QueryProfitSharingAsync(
                int accountId,
                string transactionId,
                string outOrderNo,
                string operatorName)
        {
            if (accountId <= 0)
            {
                await RecordAuditSafelyAsync(
                    accountId, operatorName, ProfitSharingAction, false,
                    "invalid-input", "ACCOUNT_REQUIRED").ConfigureAwait(false);
                return WeixinPaymentProfitSharingQueryResult.Failure(
                    accountId, "ACCOUNT_REQUIRED",
                    "A WeChat Pay merchant account is required.");
            }

            var validation = ValidateProfitSharingQuery(
                transactionId, outOrderNo);
            if (!validation.IsValid)
            {
                await RecordAuditSafelyAsync(
                    accountId, operatorName, ProfitSharingAction, false,
                    "invalid-input", validation.ErrorCode).ConfigureAwait(false);
                return WeixinPaymentProfitSharingQueryResult.Failure(
                    accountId, validation.ErrorCode, validation.ErrorMessage);
            }

            try
            {
                var configuration = await GetConfigurationAsync(accountId)
                    .ConfigureAwait(false);
                var request = new TenpayV3ProtfitSharingQueryRequestData(
                    configuration.AppId,
                    configuration.MerchantId,
                    configuration.SubAppId,
                    configuration.SubMerchantId,
                    configuration.Key,
                    Guid.NewGuid().ToString("N"),
                    TrimOrNull(transactionId),
                    TrimOrNull(outOrderNo),
                    null);

                ProfitSharingQueryResult response;
                try
                {
                    response = await _profitSharingSdk.QueryAsync(request)
                        .ConfigureAwait(false);
                }
                catch (Exception)
                {
                    await RecordAuditSafelyAsync(
                        accountId, operatorName, ProfitSharingAction, false,
                        "sdk-call-failed", "SDK_ERROR").ConfigureAwait(false);
                    return WeixinPaymentProfitSharingQueryResult.Failure(
                        accountId, "SDK_ERROR",
                        "WeChat Pay profit-sharing query could not be completed.");
                }

                var responseValidation = ValidateProfitSharingResponse(response);
                if (!responseValidation.IsValid)
                {
                    await RecordAuditSafelyAsync(
                        accountId, operatorName, ProfitSharingAction, false,
                        responseValidation.Detail, responseValidation.ErrorCode)
                        .ConfigureAwait(false);
                    return WeixinPaymentProfitSharingQueryResult.Failure(
                        accountId, responseValidation.ErrorCode,
                        responseValidation.ErrorMessage);
                }

                var receivers = (response.receivers
                        ?? Array.Empty<TenpayV3ProfitShareingQuery_ReceiverInfo>())
                    .Select(z => new WeixinPaymentProfitSharingReceiverResult(
                        z.type,
                        z.account,
                        z.amount,
                        z.description,
                        z.result,
                        z.finish_time))
                    .ToArray();

                await RecordAuditSafelyAsync(
                    accountId, operatorName, ProfitSharingAction, true,
                    "query-completed", null).ConfigureAwait(false);
                return new WeixinPaymentProfitSharingQueryResult(
                    accountId,
                    configuration.AccountName,
                    configuration.MerchantId,
                    true,
                    null,
                    null,
                    response.transaction_id,
                    response.out_order_no,
                    response.order_id,
                    response.status,
                    response.close_reason,
                    response.amount,
                    response.description,
                    receivers);
            }
            catch (PaymentConfigurationException ex)
            {
                await RecordAuditSafelyAsync(
                    accountId, operatorName, ProfitSharingAction, false,
                    "configuration-invalid", ex.ErrorCode).ConfigureAwait(false);
                return WeixinPaymentProfitSharingQueryResult.Failure(
                    accountId, ex.ErrorCode, ex.Message);
            }
            catch (Exception)
            {
                await RecordAuditSafelyAsync(
                    accountId, operatorName, ProfitSharingAction, false,
                    "operation-failed", "CONFIGURATION_ERROR").ConfigureAwait(false);
                return WeixinPaymentProfitSharingQueryResult.Failure(
                    accountId, "CONFIGURATION_ERROR",
                    "WeChat Pay profit-sharing query could not be started.");
            }
        }

        public static WeixinPaymentInputValidation ValidateCustomsDeclarationQuery(
            string customs,
            string transactionId,
            string outTradeNo,
            string subOrderNo,
            string subOrderId)
        {
            if (string.IsNullOrWhiteSpace(customs))
            {
                return WeixinPaymentInputValidation.Invalid(
                    "CUSTOMS_REQUIRED", "Provide a customs code.");
            }

            if (customs.Trim().Length > 64)
            {
                return WeixinPaymentInputValidation.Invalid(
                    "CUSTOMS_TOO_LONG", "The customs code is too long.");
            }

            return ValidateExactlyOneIdentifier(
                new[] { transactionId, outTradeNo, subOrderNo, subOrderId },
                "CUSTOMS_IDENTIFIER_REQUIRED",
                "Provide exactly one customs declaration query identifier.",
                "CUSTOMS_IDENTIFIER_TOO_LONG",
                "The customs declaration query identifier is too long.");
        }

        public static WeixinPaymentInputValidation ValidateProfitSharingQuery(
            string transactionId, string outOrderNo)
            => ValidateExactlyOneIdentifier(
                new[] { transactionId, outOrderNo },
                "PROFIT_SHARING_IDENTIFIER_REQUIRED",
                "Provide exactly one transaction ID or profit-sharing order number.",
                "PROFIT_SHARING_IDENTIFIER_TOO_LONG",
                "The profit-sharing query identifier is too long.");

        private async Task<WeixinPaymentOrderService.WeixinPaymentMerchantConfiguration>
            GetConfigurationAsync(int accountId)
        {
            var configuration = _configurationSource != null
                ? await _configurationSource.GetAsync(accountId).ConfigureAwait(false)
                : await _payments.GetMerchantConfigurationAsync(accountId)
                    .ConfigureAwait(false);
            ValidateConfiguration(configuration);
            return configuration;
        }

        private static void ValidateConfiguration(
            WeixinPaymentOrderService.WeixinPaymentMerchantConfiguration configuration)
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
            var hasSubMerchantId = !string.IsNullOrWhiteSpace(configuration.SubMerchantId);
            if (hasSubAppId != hasSubMerchantId)
            {
                throw new PaymentConfigurationException(
                    "SUB_MERCHANT_CONFIGURATION_INVALID",
                    "Both sub-merchant AppId and sub-merchant ID are required together.");
            }
        }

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
                        accountId,
                        PlatformType.TenPayV3,
                        operatorName,
                        action,
                        success,
                        detail,
                        errorCode).ConfigureAwait(false);
                    return;
                }

                await _audit.RecordAsync(
                    accountId,
                    PlatformType.TenPayV3,
                    operatorName,
                    action,
                    success,
                    detail,
                    errorCode).ConfigureAwait(false);
            }
            catch (Exception)
            {
            }
        }

        private static WeixinPaymentInputValidation ValidateExactlyOneIdentifier(
            IReadOnlyCollection<string> identifiers,
            string requiredErrorCode,
            string requiredErrorMessage,
            string tooLongErrorCode,
            string tooLongErrorMessage)
        {
            var provided = identifiers.Count(z => !string.IsNullOrWhiteSpace(z));
            if (provided != 1)
            {
                return WeixinPaymentInputValidation.Invalid(
                    requiredErrorCode, requiredErrorMessage);
            }

            var identifier = identifiers.First(z => !string.IsNullOrWhiteSpace(z));
            return identifier.Trim().Length > 64
                ? WeixinPaymentInputValidation.Invalid(
                    tooLongErrorCode, tooLongErrorMessage)
                : WeixinPaymentInputValidation.Valid();
        }

        private static ProviderResponseValidation ValidateCustomsResponse(
            CustomsDeclareQueryResult response)
        {
            var resultValidation = ValidateResult(response);
            if (!resultValidation.IsValid)
            {
                return resultValidation;
            }

            if (string.IsNullOrWhiteSpace(response.transaction_id))
            {
                return ProviderResponseValidation.Invalid(
                    "INCOMPLETE_RESPONSE",
                    "WeChat Pay returned a customs response without a transaction ID.",
                    "incomplete-response");
            }

            return ProviderResponseValidation.Valid();
        }

        private static ProviderResponseValidation ValidateProfitSharingResponse(
            ProfitSharingQueryResult response)
        {
            var resultValidation = ValidateResult(response);
            if (!resultValidation.IsValid)
            {
                return resultValidation;
            }

            if (string.IsNullOrWhiteSpace(response.transaction_id)
                && string.IsNullOrWhiteSpace(response.out_order_no)
                && string.IsNullOrWhiteSpace(response.order_id)
                && string.IsNullOrWhiteSpace(response.status))
            {
                return ProviderResponseValidation.Invalid(
                    "INCOMPLETE_RESPONSE",
                    "WeChat Pay returned a profit-sharing response without query data.",
                    "incomplete-response");
            }

            return ProviderResponseValidation.Valid();
        }

        private static ProviderResponseValidation ValidateResult(Result response)
        {
            if (response == null)
            {
                return ProviderResponseValidation.Invalid(
                    "SDK_ERROR",
                    "WeChat Pay returned no response.",
                    "sdk-empty-response");
            }

            if (response.IsReturnCodeSuccess() && response.IsResultCodeSuccess())
            {
                return ProviderResponseValidation.Valid();
            }

            return ProviderResponseValidation.Invalid(
                GetErrorCode(response),
                "WeChat Pay rejected the read-only query.",
                "provider-rejected");
        }

        private static string GetErrorCode(Result response)
            => !string.IsNullOrWhiteSpace(response.err_code)
                ? response.err_code
                : !string.IsNullOrWhiteSpace(response.result_code)
                    ? response.result_code
                    : response.return_code ?? "WECHAT_PAY_ERROR";

        private static string TrimOrNull(string value)
            => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        private sealed class PaymentConfigurationException : Exception
        {
            public string ErrorCode { get; }

            public PaymentConfigurationException(string errorCode, string message)
                : base(message)
            {
                ErrorCode = errorCode;
            }
        }

        private sealed record ProviderResponseValidation(
            bool IsValid,
            string ErrorCode,
            string ErrorMessage,
            string Detail)
        {
            public static ProviderResponseValidation Valid()
                => new(true, null, null, null);

            public static ProviderResponseValidation Invalid(
                string errorCode, string errorMessage, string detail)
                => new(false, errorCode, errorMessage, detail);
        }

        private const string CustomsAction = "payment.customs-declaration-query";
        private const string ProfitSharingAction = "payment.profit-sharing-query";
    }

    public interface IWeixinPaymentCustomsDeclarationSdk
    {
        Task<CustomsDeclareQueryResult> QueryAsync(
            CustomsDeclareQueryRequestData request, string key);
    }

    public interface IWeixinPaymentProfitSharingSdk
    {
        Task<ProfitSharingQueryResult> QueryAsync(
            TenpayV3ProtfitSharingQueryRequestData request);
    }

    public sealed class LegacyTenPayV3CustomsDeclarationSdk
        : IWeixinPaymentCustomsDeclarationSdk
    {
        public Task<CustomsDeclareQueryResult> QueryAsync(
            CustomsDeclareQueryRequestData request, string key)
            => TenPayV3.CustomsDeclareQueryAsync(
                request ?? throw new ArgumentNullException(nameof(request)), key);
    }

    public sealed class LegacyTenPayV3ProfitSharingSdk
        : IWeixinPaymentProfitSharingSdk
    {
        public Task<ProfitSharingQueryResult> QueryAsync(
            TenpayV3ProtfitSharingQueryRequestData request)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            return Task.Run(() => TenPayV3.ProfitSharingQuery(request));
        }
    }

    public sealed record WeixinPaymentCustomsDeclarationQueryResult(
        int AccountId,
        string AccountName,
        string MerchantId,
        bool Success,
        string ErrorCode,
        string ErrorMessage,
        string Customs,
        string TransactionId,
        int Count,
        string VerifyDepartment,
        string VerifyDepartmentTradeId,
        IReadOnlyList<WeixinPaymentCustomsDeclarationItemResult> SubOrders)
    {
        public static WeixinPaymentCustomsDeclarationQueryResult Failure(
            int accountId, string errorCode, string errorMessage)
            => new(
                accountId,
                null,
                null,
                false,
                errorCode,
                errorMessage,
                null,
                null,
                0,
                null,
                null,
                Array.Empty<WeixinPaymentCustomsDeclarationItemResult>());
    }

    public sealed record WeixinPaymentCustomsDeclarationItemResult(
        string SubOrderNo,
        string SubOrderId,
        string MerchantCustomsNo,
        string Customs,
        string FeeType,
        int OrderFee,
        int Duty,
        int TransportFee,
        int ProductFee,
        string State,
        string Explanation,
        string ModifyTime,
        string CertificateCheckResult);

    public sealed record WeixinPaymentProfitSharingQueryResult(
        int AccountId,
        string AccountName,
        string MerchantId,
        bool Success,
        string ErrorCode,
        string ErrorMessage,
        string TransactionId,
        string OutOrderNo,
        string OrderId,
        string Status,
        string CloseReason,
        int? Amount,
        string Description,
        IReadOnlyList<WeixinPaymentProfitSharingReceiverResult> Receivers)
    {
        public static WeixinPaymentProfitSharingQueryResult Failure(
            int accountId, string errorCode, string errorMessage)
            => new(
                accountId,
                null,
                null,
                false,
                errorCode,
                errorMessage,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                Array.Empty<WeixinPaymentProfitSharingReceiverResult>());
    }

    public sealed record WeixinPaymentProfitSharingReceiverResult(
        string Type,
        string Account,
        int Amount,
        string Description,
        string Result,
        string FinishTime);
}

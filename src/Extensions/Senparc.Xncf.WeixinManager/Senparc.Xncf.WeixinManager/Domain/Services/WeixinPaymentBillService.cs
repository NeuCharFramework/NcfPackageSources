/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinPaymentBillService.cs
    File description: WeChat Pay trade and fundflow bill downloads.

    Created by: Senparc - 20261227

----------------------------------------------------------------*/

using Senparc.Weixin;
using Senparc.Weixin.TenPay.V3;
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    /// <summary>
    /// Downloads a provider bill and only returns a file after the provider response has
    /// been checked. The installed TenPay package exposes bill downloads as the strongly
    /// typed <see cref="TenPayV3DownloadBillRequestData"/> plus a raw response string.
    /// </summary>
    public sealed class WeixinPaymentBillService
    {
        private const int MaxBillBytes = 64 * 1024 * 1024;

        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinAuditLogService _audit;
        private readonly IWeixinPaymentBillSdk _sdk;
        private readonly IWeixinPaymentMerchantConfigurationSource _configurationSource;
        private readonly IWeixinPaymentAuditSink _auditSink;

        public WeixinPaymentBillService(
            WeixinPlatformAccountService accounts,
            WeixinAuditLogService audit,
            IWeixinPaymentBillSdk sdk = null,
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
            _sdk = sdk ?? new LegacyTenPayV3BillSdk();
            _configurationSource = configurationSource;
            _auditSink = auditSink;
        }

        public async Task<WeixinPaymentBillDownloadResult> DownloadAsync(
            int accountId,
            string billDate,
            string billKind,
            string billType,
            string operatorName)
        {
            if (accountId <= 0)
            {
                await RecordAuditSafelyAsync(accountId, operatorName, false,
                    "invalid-input", "ACCOUNT_REQUIRED").ConfigureAwait(false);
                return WeixinPaymentBillDownloadResult.Failure(
                    accountId, "ACCOUNT_REQUIRED",
                    "A WeChat Pay merchant account is required.");
            }

            var validation = ValidateRequest(billDate, billKind, billType);
            if (!validation.IsValid)
            {
                await RecordAuditSafelyAsync(accountId, operatorName, false,
                    "invalid-input", validation.ErrorCode).ConfigureAwait(false);
                return WeixinPaymentBillDownloadResult.Failure(
                    accountId, validation.ErrorCode, validation.ErrorMessage);
            }

            try
            {
                var configuration = await GetConfigurationAsync(accountId)
                    .ConfigureAwait(false);
                var request = CreateRequest(
                    billDate.Trim(), billKind.Trim(), billType.Trim(), configuration);

                string rawResponse;
                try
                {
                    rawResponse = await _sdk.DownloadBillAsync(request)
                        .ConfigureAwait(false);
                }
                catch (Exception)
                {
                    await RecordAuditSafelyAsync(accountId, operatorName, false,
                        "sdk-call-failed", "SDK_ERROR").ConfigureAwait(false);
                    return WeixinPaymentBillDownloadResult.Failure(
                        accountId, "SDK_ERROR",
                        "WeChat Pay bill download could not be completed.");
                }

                var parsed = ParseResponse(rawResponse);
                if (!parsed.Success)
                {
                    await RecordAuditSafelyAsync(accountId, operatorName, false,
                        parsed.Detail, parsed.ErrorCode).ConfigureAwait(false);
                    return WeixinPaymentBillDownloadResult.Failure(
                        accountId, parsed.ErrorCode, parsed.ErrorMessage);
                }

                var content = Encoding.UTF8.GetBytes(rawResponse);
                if (content.Length > MaxBillBytes)
                {
                    await RecordAuditSafelyAsync(accountId, operatorName, false,
                        "bill-too-large", "BILL_TOO_LARGE").ConfigureAwait(false);
                    return WeixinPaymentBillDownloadResult.Failure(
                        accountId, "BILL_TOO_LARGE",
                        "The WeChat Pay bill is too large to download safely.");
                }

                var normalizedKind = NormalizeBillKind(billKind);
                var fileName = $"wechat-pay-{normalizedKind}-{billDate.Trim()}-{Guid.NewGuid():N}.csv";
                await RecordAuditSafelyAsync(accountId, operatorName, true,
                    $"bill-download-completed:{normalizedKind}", null).ConfigureAwait(false);

                return new WeixinPaymentBillDownloadResult(
                    accountId,
                    configuration.AccountName,
                    configuration.MerchantId,
                    true,
                    null,
                    null,
                    billDate.Trim(),
                    normalizedKind,
                    billType.Trim().ToUpperInvariant(),
                    fileName,
                    "text/csv; charset=utf-8",
                    content);
            }
            catch (PaymentConfigurationException ex)
            {
                await RecordAuditSafelyAsync(accountId, operatorName, false,
                    "configuration-invalid", ex.ErrorCode).ConfigureAwait(false);
                return WeixinPaymentBillDownloadResult.Failure(
                    accountId, ex.ErrorCode, ex.Message);
            }
            catch (Exception)
            {
                await RecordAuditSafelyAsync(accountId, operatorName, false,
                    "operation-failed", "CONFIGURATION_ERROR").ConfigureAwait(false);
                return WeixinPaymentBillDownloadResult.Failure(
                    accountId, "CONFIGURATION_ERROR",
                    "WeChat Pay bill download could not be started.");
            }
        }

        public static WeixinPaymentInputValidation ValidateRequest(
            string billDate, string billKind, string billType)
        {
            if (string.IsNullOrWhiteSpace(billDate))
            {
                return WeixinPaymentInputValidation.Invalid(
                    "BILL_DATE_REQUIRED", "Provide a bill date.");
            }

            if (!DateTime.TryParseExact(
                    billDate.Trim(),
                    "yyyy-MM-dd",
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None,
                    out var parsedDate))
            {
                return WeixinPaymentInputValidation.Invalid(
                    "BILL_DATE_INVALID",
                    "The bill date must use yyyy-MM-dd.");
            }

            if (parsedDate.Date > DateTime.Today)
            {
                return WeixinPaymentInputValidation.Invalid(
                    "BILL_DATE_FUTURE",
                    "A bill date cannot be in the future.");
            }

            if (string.IsNullOrWhiteSpace(billKind)
                || !IsBillKind(billKind))
            {
                return WeixinPaymentInputValidation.Invalid(
                    "BILL_KIND_INVALID",
                    "The bill kind must be trade or fundflow.");
            }

            var normalizedKind = NormalizeBillKind(billKind);
            var normalizedType = billType?.Trim().ToUpperInvariant();
            var validType = normalizedKind == "trade"
                ? new[] { "ALL", "SUCCESS", "REFUND" }.Contains(normalizedType)
                : new[] { "BASIC", "OPERATION", "FEES" }.Contains(normalizedType);
            if (!validType)
            {
                return WeixinPaymentInputValidation.Invalid(
                    "BILL_TYPE_INVALID",
                    normalizedKind == "trade"
                        ? "Trade bill type must be ALL, SUCCESS, or REFUND."
                        : "Fundflow account type must be BASIC, OPERATION, or FEES.");
            }

            return WeixinPaymentInputValidation.Valid();
        }

        private static WeixinPaymentBillSdkRequest CreateRequest(
            string billDate,
            string billKind,
            string billType,
            WeixinPaymentOrderService.WeixinPaymentMerchantConfiguration configuration)
        {
            // The installed Senparc.Weixin.TenPay package exposes the legacy downloadbill
            // request. Keep the normalized kind and type alongside that exact SDK request
            // so a provider adapter can map fundflow account_type without losing it.
            var providerBillType = NormalizeBillKind(billKind) == "fundflow"
                ? "FUND_FLOW"
                : billType.ToUpperInvariant();
            return new WeixinPaymentBillSdkRequest(
                new TenPayV3DownloadBillRequestData(
                    configuration.AppId,
                    configuration.MerchantId,
                    Guid.NewGuid().ToString("N"),
                    null,
                    billDate,
                    providerBillType,
                    configuration.Key,
                    null,
                    "MD5"),
                NormalizeBillKind(billKind),
                billType.ToUpperInvariant());
        }

        private async Task<WeixinPaymentOrderService.WeixinPaymentMerchantConfiguration>
            GetConfigurationAsync(int accountId)
        {
            if (_configurationSource != null)
            {
                var sourceConfiguration = await _configurationSource
                    .GetAsync(accountId).ConfigureAwait(false);
                ValidateConfiguration(sourceConfiguration);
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
                    "The merchant AppId, merchant ID, and payment key are required.");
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
                    "The payment key could not be read from secure storage.");
            }

            if (string.IsNullOrWhiteSpace(key))
            {
                throw new PaymentConfigurationException(
                    "CONFIGURATION_INCOMPLETE",
                    "The payment key is required for bill downloads.");
            }

            var hasSubAppId = !string.IsNullOrWhiteSpace(account.TenPayV3SubAppId);
            var hasSubMchId = !string.IsNullOrWhiteSpace(account.TenPayV3SubMchId);
            if (hasSubAppId != hasSubMchId)
            {
                throw new PaymentConfigurationException(
                    "SUB_MERCHANT_CONFIGURATION_INVALID",
                    "Both sub-merchant AppId and sub-merchant ID are required together.");
            }

            if (string.IsNullOrWhiteSpace(account.TenPayV3CertPath))
            {
                throw new PaymentConfigurationException(
                    "CERTIFICATE_PATH_REQUIRED",
                    "A merchant certificate is required for bill downloads.");
            }

            if (!File.Exists(account.TenPayV3CertPath))
            {
                throw new PaymentConfigurationException(
                    "CERTIFICATE_NOT_FOUND",
                    "The configured merchant certificate file could not be found.");
            }

            string certificateSecret;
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

            try
            {
                using var certificate = X509CertificateLoader.LoadPkcs12FromFile(
                    account.TenPayV3CertPath, certificateSecret);
            }
            catch (Exception)
            {
                throw new PaymentConfigurationException(
                    "CERTIFICATE_INVALID",
                    "The configured merchant certificate could not be loaded.");
            }

            var configuration = new WeixinPaymentOrderService
                .WeixinPaymentMerchantConfiguration(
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

            if (!configuration.Enabled
                || string.IsNullOrWhiteSpace(configuration.AppId)
                || string.IsNullOrWhiteSpace(configuration.MerchantId)
                || string.IsNullOrWhiteSpace(configuration.Key))
            {
                throw new PaymentConfigurationException(
                    "CONFIGURATION_INCOMPLETE",
                    "The merchant AppId, merchant ID, and payment key are required.");
            }

            if (string.IsNullOrWhiteSpace(configuration.CertificatePath)
                || string.IsNullOrWhiteSpace(configuration.CertificateSecret))
            {
                throw new PaymentConfigurationException(
                    "CERTIFICATE_CONFIGURATION_INCOMPLETE",
                    "A merchant certificate and password are required for bill downloads.");
            }
        }

        private async Task RecordAuditSafelyAsync(
            int accountId, string operatorName, bool success,
            string detail, string errorCode)
        {
            if (_auditSink != null)
            {
                await _auditSink.RecordAsync(
                    accountId, PlatformType.TenPayV3, operatorName,
                    "payment.bill-download", success, detail, errorCode)
                    .ConfigureAwait(false);
                return;
            }

            await _audit.RecordAsync(
                accountId, PlatformType.TenPayV3, operatorName,
                "payment.bill-download", success, detail, errorCode)
                .ConfigureAwait(false);
        }

        private static ProviderBillResponse ParseResponse(string rawResponse)
        {
            if (string.IsNullOrWhiteSpace(rawResponse))
            {
                return ProviderBillResponse.Failure(
                    "EMPTY_RESPONSE", "WeChat Pay returned an empty bill response.",
                    "sdk-empty-response");
            }

            var trimmed = rawResponse.TrimStart('\uFEFF', ' ', '\t', '\r', '\n');
            if (!trimmed.StartsWith("<", StringComparison.Ordinal))
            {
                return ProviderBillResponse.Successful();
            }

            try
            {
                var document = XDocument.Parse(trimmed, LoadOptions.None);
                var values = document.Descendants()
                    .Where(z => z.Name.LocalName == "return_code"
                        || z.Name.LocalName == "result_code"
                        || z.Name.LocalName == "err_code")
                    .ToDictionary(z => z.Name.LocalName, z => z.Value,
                        StringComparer.OrdinalIgnoreCase);

                if (!values.TryGetValue("return_code", out var returnCode)
                    || !string.Equals(returnCode, "SUCCESS",
                        StringComparison.OrdinalIgnoreCase))
                {
                    return ProviderBillResponse.Failure(
                        values.TryGetValue("err_code", out var returnError)
                            ? returnError : "PROVIDER_REJECTED",
                        "WeChat Pay rejected the bill download.",
                        "provider-rejected");
                }

                if (!values.TryGetValue("result_code", out var resultCode)
                    || !string.Equals(resultCode, "SUCCESS",
                        StringComparison.OrdinalIgnoreCase))
                {
                    return ProviderBillResponse.Failure(
                        values.TryGetValue("err_code", out var resultError)
                            ? resultError : "PROVIDER_REJECTED",
                        "WeChat Pay rejected the bill download.",
                        "provider-rejected");
                }

                return ProviderBillResponse.Failure(
                    "INCOMPLETE_RESPONSE",
                    "WeChat Pay returned a response without bill content.",
                    "incomplete-response");
            }
            catch (Exception)
            {
                return ProviderBillResponse.Failure(
                    "INVALID_RESPONSE",
                    "WeChat Pay returned an unreadable bill response.",
                    "invalid-response");
            }
        }

        private static bool IsBillKind(string value)
            => string.Equals(value?.Trim(), "trade", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value?.Trim(), "fundflow", StringComparison.OrdinalIgnoreCase);

        private static string NormalizeBillKind(string value)
            => string.Equals(value?.Trim(), "fundflow", StringComparison.OrdinalIgnoreCase)
                ? "fundflow"
                : "trade";

        private sealed class PaymentConfigurationException : Exception
        {
            public string ErrorCode { get; }

            public PaymentConfigurationException(string errorCode, string message)
                : base(message)
            {
                ErrorCode = errorCode;
            }
        }

        private sealed record ProviderBillResponse(
            bool Success, string ErrorCode, string ErrorMessage, string Detail)
        {
            public static ProviderBillResponse Successful()
                => new(true, null, null, null);

            public static ProviderBillResponse Failure(
                string errorCode, string errorMessage, string detail)
                => new(false, errorCode, errorMessage, detail);
        }
    }

    public interface IWeixinPaymentBillSdk
    {
        Task<string> DownloadBillAsync(
            WeixinPaymentBillSdkRequest request);
    }

    public sealed record WeixinPaymentBillSdkRequest(
        TenPayV3DownloadBillRequestData LegacyRequest,
        string BillKind,
        string BillType);

    public sealed class LegacyTenPayV3BillSdk : IWeixinPaymentBillSdk
    {
        public Task<string> DownloadBillAsync(
            WeixinPaymentBillSdkRequest request)
            => TenPayV3.DownloadBillAsync(request?.LegacyRequest
                ?? throw new ArgumentNullException(nameof(request)));
    }

    public sealed record WeixinPaymentBillDownloadResult(
        int AccountId,
        string AccountName,
        string MerchantId,
        bool Success,
        string ErrorCode,
        string ErrorMessage,
        string BillDate,
        string BillKind,
        string BillType,
        string FileName,
        string ContentType,
        byte[] Content)
    {
        public static WeixinPaymentBillDownloadResult Failure(
            int accountId, string errorCode, string errorMessage)
            => new(accountId, null, null, false, errorCode, errorMessage,
                null, null, null, null, null, null);
    }
}

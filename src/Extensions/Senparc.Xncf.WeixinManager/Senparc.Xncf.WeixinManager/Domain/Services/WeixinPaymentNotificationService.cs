/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinPaymentNotificationService.cs
    File description: Verifies legacy WeChat Pay XML payment and refund notifications.

    Created by: Senparc - 20261227

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Http;
using Senparc.Weixin;
using Senparc.Weixin.TenPay.V3;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using TenPayV2ResponseHandler = Senparc.Weixin.TenPay.V2.ResponseHandler;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    public enum WeixinPaymentNotificationKind
    {
        Payment = 0,
        Refund = 1
    }

    /// <summary>
    /// Handles provider callbacks without changing business records. A notification is
    /// accepted only after XML parsing, SDK signature verification, merchant matching, and
    /// provider status validation all succeed.
    /// </summary>
    public sealed class WeixinPaymentNotificationService
    {
        public const int MaxNotificationBodyBytes = 262_144;

        private const string NotificationOperator = "weixin-pay-notification";
        private readonly WeixinPaymentOrderService _orders;
        private readonly WeixinAuditLogService _audit;
        private readonly IWeixinPaymentNotificationVerifier _verifier;
        private readonly IWeixinPaymentAuditSink _auditSink;

        public WeixinPaymentNotificationService(
            WeixinPaymentOrderService orders,
            WeixinAuditLogService audit,
            IWeixinPaymentNotificationVerifier verifier = null,
            IWeixinPaymentAuditSink auditSink = null)
        {
            if (orders == null)
            {
                throw new ArgumentNullException(nameof(orders));
            }

            if (audit == null && auditSink == null)
            {
                throw new ArgumentNullException(nameof(audit));
            }

            _orders = orders;
            _audit = audit;
            _verifier = verifier ?? new LegacyTenPayNotificationVerifier();
            _auditSink = auditSink;
        }

        public Task<WeixinPaymentNotificationResult> ReceivePaymentAsync(
            int accountId, string xml, string operatorName = NotificationOperator)
            => ReceiveAsync(accountId, WeixinPaymentNotificationKind.Payment, xml, operatorName);

        public Task<WeixinPaymentNotificationResult> ReceiveRefundAsync(
            int accountId, string xml, string operatorName = NotificationOperator)
            => ReceiveAsync(accountId, WeixinPaymentNotificationKind.Refund, xml, operatorName);

        public Task<WeixinPaymentNotificationResult> ReceiveNotificationAsync(
            int accountId, string xml, string operatorName = NotificationOperator)
            => ReceiveAsync(
                accountId,
                LegacyTenPayNotificationVerifier.DetectKind(xml),
                xml,
                operatorName);

        public async Task<WeixinPaymentNotificationResult> RejectAsync(
            int accountId,
            WeixinPaymentNotificationKind kind,
            string errorCode,
            string operatorName = NotificationOperator)
        {
            return await CompleteAsync(
                accountId,
                kind,
                false,
                false,
                errorCode,
                "The notification could not be processed.",
                null,
                null,
                null,
                null,
                operatorName).ConfigureAwait(false);
        }

        private async Task<WeixinPaymentNotificationResult> ReceiveAsync(
            int accountId,
            WeixinPaymentNotificationKind kind,
            string xml,
            string operatorName)
        {
            if (string.IsNullOrWhiteSpace(xml))
            {
                return await RejectAsync(accountId, kind, "BODY_EMPTY", operatorName)
                    .ConfigureAwait(false);
            }

            if (Encoding.UTF8.GetByteCount(xml) > MaxNotificationBodyBytes)
            {
                return await RejectAsync(accountId, kind, "BODY_TOO_LARGE", operatorName)
                    .ConfigureAwait(false);
            }

            WeixinPaymentOrderService.WeixinPaymentMerchantConfiguration configuration;
            try
            {
                configuration = await _orders.GetMerchantConfigurationAsync(accountId)
                    .ConfigureAwait(false);
            }
            catch (Exception)
            {
                return await RejectAsync(accountId, kind, "CONFIGURATION_ERROR", operatorName)
                    .ConfigureAwait(false);
            }

            WeixinPaymentNotificationVerification verification;
            try
            {
                verification = _verifier.Verify(xml, configuration.Key, kind);
            }
            catch (Exception)
            {
                return await CompleteAsync(
                    accountId,
                    kind,
                    false,
                    false,
                    "VERIFICATION_ERROR",
                    "The notification could not be verified.",
                    null,
                    null,
                    null,
                    null,
                    operatorName).ConfigureAwait(false);
            }

            if (!verification.SignatureValid)
            {
                return await CompleteAsync(
                    accountId,
                    kind,
                    false,
                    false,
                    verification.ErrorCode ?? "SIGNATURE_INVALID",
                    verification.ErrorMessage,
                    verification.TransactionId,
                    verification.OutTradeNo,
                    verification.RefundId,
                    verification.OutRefundNo,
                    operatorName).ConfigureAwait(false);
            }

            var merchantError = ValidateMerchant(configuration, verification.Fields);
            if (merchantError != null)
            {
                return await CompleteAsync(
                    accountId,
                    kind,
                    true,
                    false,
                    merchantError,
                    "The notification merchant did not match the configured merchant.",
                    verification.TransactionId,
                    verification.OutTradeNo,
                    verification.RefundId,
                    verification.OutRefundNo,
                    operatorName).ConfigureAwait(false);
            }

            if (!verification.ProviderStatusValid)
            {
                return await CompleteAsync(
                    accountId,
                    kind,
                    true,
                    false,
                    verification.ErrorCode ?? "PROVIDER_STATUS_INVALID",
                    verification.ErrorMessage,
                    verification.TransactionId,
                    verification.OutTradeNo,
                    verification.RefundId,
                    verification.OutRefundNo,
                    operatorName).ConfigureAwait(false);
            }

            var identifierError = ValidateIdentifiers(kind, verification);
            if (identifierError != null)
            {
                return await CompleteAsync(
                    accountId,
                    kind,
                    true,
                    false,
                    identifierError,
                    "The provider notification did not contain complete payment details.",
                    verification.TransactionId,
                    verification.OutTradeNo,
                    verification.RefundId,
                    verification.OutRefundNo,
                    operatorName).ConfigureAwait(false);
            }

            return await CompleteAsync(
                accountId,
                kind,
                true,
                true,
                null,
                null,
                verification.TransactionId,
                verification.OutTradeNo,
                verification.RefundId,
                verification.OutRefundNo,
                operatorName).ConfigureAwait(false);
        }

        private async Task<WeixinPaymentNotificationResult> CompleteAsync(
            int accountId,
            WeixinPaymentNotificationKind kind,
            bool signatureValid,
            bool providerVerified,
            string errorCode,
            string errorMessage,
            string transactionId,
            string outTradeNo,
            string refundId,
            string outRefundNo,
            string operatorName)
        {
            var accepted = signatureValid && providerVerified;
            await RecordAuditSafelyAsync(
                accountId,
                kind,
                accepted,
                accepted ? "provider-verified" : "notification-rejected",
                errorCode,
                operatorName).ConfigureAwait(false);

            return new WeixinPaymentNotificationResult(
                accountId,
                kind,
                accepted,
                signatureValid,
                providerVerified,
                errorCode,
                errorMessage ?? (accepted ? null : "The notification could not be processed."),
                transactionId,
                outTradeNo,
                refundId,
                outRefundNo);
        }

        private async Task RecordAuditSafelyAsync(
            int accountId,
            WeixinPaymentNotificationKind kind,
            bool success,
            string detail,
            string errorCode,
            string operatorName)
        {
            try
            {
                var action = kind == WeixinPaymentNotificationKind.Payment
                    ? "payment.notification"
                    : "payment.refund-notification";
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
                }
                else
                {
                    await _audit.RecordAsync(
                        accountId,
                        PlatformType.TenPayV3,
                        operatorName,
                        action,
                        success,
                        detail,
                        errorCode).ConfigureAwait(false);
                }
            }
            catch (Exception)
            {
                // A callback response must not disclose persistence details or turn an
                // already verified provider callback into an unsafe retry loop.
            }
        }

        private static string ValidateMerchant(
            WeixinPaymentOrderService.WeixinPaymentMerchantConfiguration configuration,
            IReadOnlyDictionary<string, string> fields)
        {
            if (!Matches(fields, "appid", configuration.AppId)
                || !Matches(fields, "mch_id", configuration.MerchantId))
            {
                return "MERCHANT_MISMATCH";
            }

            var hasSubConfiguration = !string.IsNullOrWhiteSpace(configuration.SubAppId)
                || !string.IsNullOrWhiteSpace(configuration.SubMerchantId);
            var hasSubNotification = !string.IsNullOrWhiteSpace(Get(fields, "sub_appid"))
                || !string.IsNullOrWhiteSpace(Get(fields, "sub_mch_id"));
            if (hasSubConfiguration != hasSubNotification)
            {
                return "MERCHANT_MISMATCH";
            }

            if (hasSubConfiguration
                && (!Matches(fields, "sub_appid", configuration.SubAppId)
                    || !Matches(fields, "sub_mch_id", configuration.SubMerchantId)))
            {
                return "MERCHANT_MISMATCH";
            }

            return null;
        }

        private static string ValidateIdentifiers(
            WeixinPaymentNotificationKind kind,
            WeixinPaymentNotificationVerification verification)
        {
            if (kind == WeixinPaymentNotificationKind.Payment)
            {
                return string.IsNullOrWhiteSpace(verification.TransactionId)
                    || string.IsNullOrWhiteSpace(verification.OutTradeNo)
                    || !IsPositiveAmount(Get(verification.Fields, "total_fee"))
                    ? "PAYMENT_DETAILS_INCOMPLETE"
                    : null;
            }

            var refundFields = verification.RefundFields ?? verification.Fields;
            return string.IsNullOrWhiteSpace(verification.RefundId)
                || string.IsNullOrWhiteSpace(verification.OutRefundNo)
                || string.IsNullOrWhiteSpace(verification.OutTradeNo)
                || !IsPositiveAmount(Get(refundFields, "total_fee"))
                || !IsPositiveAmount(Get(refundFields, "refund_fee"))
                ? "REFUND_DETAILS_INCOMPLETE"
                : null;
        }

        private static bool IsPositiveAmount(string value)
            => int.TryParse(value, out var amount) && amount > 0;

        private static bool Matches(
            IReadOnlyDictionary<string, string> fields,
            string name,
            string expected)
            => !string.IsNullOrWhiteSpace(expected)
                && string.Equals(Get(fields, name), expected, StringComparison.Ordinal);

        private static string Get(
            IReadOnlyDictionary<string, string> fields,
            string name)
            => fields != null && fields.TryGetValue(name, out var value) ? value : null;
    }

    public sealed record WeixinPaymentNotificationResult(
        int AccountId,
        WeixinPaymentNotificationKind Kind,
        bool Accepted,
        bool SignatureValid,
        bool ProviderVerified,
        string ErrorCode,
        string ErrorMessage,
        string TransactionId,
        string OutTradeNo,
        string RefundId,
        string OutRefundNo);

    public sealed class WeixinPaymentNotificationVerification
    {
        public bool SignatureValid { get; init; }
        public bool ProviderStatusValid { get; init; }
        public string ErrorCode { get; init; }
        public string ErrorMessage { get; init; }
        public IReadOnlyDictionary<string, string> Fields { get; init; }
        public IReadOnlyDictionary<string, string> RefundFields { get; init; }
        public string TransactionId => Get(Fields, "transaction_id");
        public string OutTradeNo => Get(RefundFields ?? Fields, "out_trade_no")
            ?? Get(Fields, "out_trade_no");
        public string RefundId => Get(RefundFields, "refund_id")
            ?? Get(Fields, "refund_id");
        public string OutRefundNo => Get(RefundFields, "out_refund_no")
            ?? Get(Fields, "out_refund_no");

        private static string Get(
            IReadOnlyDictionary<string, string> fields,
            string name)
            => fields != null && fields.TryGetValue(name, out var value) ? value : null;
    }

    public interface IWeixinPaymentNotificationVerifier
    {
        WeixinPaymentNotificationVerification Verify(
            string xml,
            string merchantKey,
            WeixinPaymentNotificationKind kind);
    }

    /// <summary>
    /// Adapts the installed Senparc.Weixin.TenPay legacy ResponseHandler. The SDK performs
    /// the MD5 canonicalization; local parsing only bounds the payload and rejects unsafe or
    /// ambiguous XML before any provider status is considered.
    /// </summary>
    public sealed class LegacyTenPayNotificationVerifier : IWeixinPaymentNotificationVerifier
    {
        public static WeixinPaymentNotificationKind DetectKind(string xml)
        {
            try
            {
                var fields = ParseXml(xml, "xml");
                return fields.ContainsKey("req_info")
                    || fields.ContainsKey("refund_status")
                    || fields.ContainsKey("refund_id")
                    || fields.ContainsKey("out_refund_no")
                    ? WeixinPaymentNotificationKind.Refund
                    : WeixinPaymentNotificationKind.Payment;
            }
            catch (Exception)
            {
                return WeixinPaymentNotificationKind.Payment;
            }
        }

        public WeixinPaymentNotificationVerification Verify(
            string xml,
            string merchantKey,
            WeixinPaymentNotificationKind kind)
        {
            if (string.IsNullOrWhiteSpace(merchantKey))
            {
                return Failure("CONFIGURATION_INCOMPLETE", "The merchant key is unavailable.");
            }

            if (string.IsNullOrWhiteSpace(xml))
            {
                return Failure("BODY_EMPTY", "The notification body was empty.");
            }

            if (Encoding.UTF8.GetByteCount(xml) > WeixinPaymentNotificationService.MaxNotificationBodyBytes)
            {
                return Failure("BODY_TOO_LARGE", "The notification body was too large.");
            }

            Dictionary<string, string> fields;
            try
            {
                fields = ParseXml(xml, "xml");
            }
            catch (Exception)
            {
                return Failure("MALFORMED_XML", "The notification XML was invalid.");
            }

            if (!fields.TryGetValue("sign", out var signature)
                || string.IsNullOrWhiteSpace(signature))
            {
                return Failure("SIGNATURE_MISSING", "The notification signature was missing.");
            }

            bool signatureValid;
            try
            {
                var handler = new TenPayV2ResponseHandler(new DefaultHttpContext());
                handler.SetKey(merchantKey, null);
                foreach (var field in fields)
                {
                    handler.SetParameter(field.Key, field.Value);
                }
                signatureValid = handler.IsTenpaySign();
            }
            catch (Exception)
            {
                return Failure("SDK_SIGNATURE_ERROR", "The payment SDK could not verify the signature.");
            }

            if (!signatureValid)
            {
                return Failure("SIGNATURE_INVALID", "The notification signature was invalid.", fields);
            }

            if (!IsSuccess(Get(fields, "return_code")))
            {
                return Failure(
                    "PROVIDER_RETURN_FAILED",
                    "The provider rejected the notification.",
                    fields,
                    signatureValid);
            }

            Dictionary<string, string> refundFields = null;
            if (kind == WeixinPaymentNotificationKind.Payment)
            {
                if (!IsSuccess(Get(fields, "result_code")))
                {
                    return Failure(
                        string.IsNullOrWhiteSpace(Get(fields, "result_code"))
                            ? "PROVIDER_RESULT_MISSING"
                            : "PROVIDER_RESULT_FAILED",
                        "The provider payment result was not successful.",
                        fields,
                        signatureValid);
                }
            }
            else
            {
                var encryptedDetails = Get(fields, "req_info");
                if (!string.IsNullOrWhiteSpace(encryptedDetails))
                {
                    try
                    {
                        var decoded = TenPayV3Util.DecodeRefundReqInfo(encryptedDetails, merchantKey);
                        refundFields = ParseXml(decoded, "root");
                    }
                    catch (Exception)
                    {
                        return Failure(
                            "REFUND_DETAILS_DECRYPT_FAILED",
                            "The refund details could not be verified.",
                            fields,
                            signatureValid);
                    }
                }
                else
                {
                    if (!IsSuccess(Get(fields, "result_code")))
                    {
                        return Failure(
                            string.IsNullOrWhiteSpace(Get(fields, "result_code"))
                                ? "PROVIDER_RESULT_MISSING"
                                : "PROVIDER_RESULT_FAILED",
                            "The provider refund result was not successful.",
                            fields,
                            signatureValid);
                    }
                    refundFields = fields;
                }

                if (!IsSuccess(Get(refundFields, "refund_status")))
                {
                    return Failure(
                        "REFUND_STATUS_FAILED",
                        "The provider refund status was not successful.",
                        fields,
                        signatureValid,
                        refundFields);
                }
            }

            return new WeixinPaymentNotificationVerification
            {
                SignatureValid = true,
                ProviderStatusValid = true,
                Fields = ReadOnly(fields),
                RefundFields = ReadOnly(refundFields)
            };
        }

        private static WeixinPaymentNotificationVerification Failure(
            string errorCode,
            string errorMessage,
            IReadOnlyDictionary<string, string> fields = null,
            bool signatureValid = false,
            IReadOnlyDictionary<string, string> refundFields = null)
            => new()
            {
                SignatureValid = signatureValid,
                ProviderStatusValid = false,
                ErrorCode = errorCode,
                ErrorMessage = errorMessage,
                Fields = fields ?? new ReadOnlyDictionary<string, string>(
                    new Dictionary<string, string>(StringComparer.Ordinal)),
                RefundFields = refundFields
            };

        private static IReadOnlyDictionary<string, string> ReadOnly(
            IReadOnlyDictionary<string, string> fields)
            => fields == null
                ? null
                : new ReadOnlyDictionary<string, string>(
                    new Dictionary<string, string>(fields, StringComparer.Ordinal));

        private static bool IsSuccess(string value)
            => string.Equals(value, "SUCCESS", StringComparison.OrdinalIgnoreCase);

        private static Dictionary<string, string> ParseXml(string xml, string expectedRoot)
        {
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                IgnoreComments = true,
                IgnoreWhitespace = true,
                MaxCharactersInDocument = WeixinPaymentNotificationService.MaxNotificationBodyBytes
            };

            using var stringReader = new StringReader(xml);
            using var reader = XmlReader.Create(stringReader, settings);
            var document = XDocument.Load(reader, LoadOptions.None);
            var root = document.Root;
            if (root == null
                || root.Name.Namespace != XNamespace.None
                || !string.Equals(root.Name.LocalName, expectedRoot, StringComparison.Ordinal))
            {
                throw new InvalidDataException("Unexpected notification XML root.");
            }

            if (root.Attributes().Any())
            {
                throw new InvalidDataException("Notification XML attributes are not supported.");
            }

            var fields = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var element in root.Elements())
            {
                if (element.Name.Namespace != XNamespace.None
                    || element.Attributes().Any()
                    || element.Elements().Any()
                    || !fields.TryAdd(element.Name.LocalName, element.Value))
                {
                    throw new InvalidDataException("Notification XML contained an invalid field.");
                }
            }

            return fields;
        }

        private static string Get(
            IReadOnlyDictionary<string, string> fields,
            string name)
            => fields != null && fields.TryGetValue(name, out var value) ? value : null;
    }
}

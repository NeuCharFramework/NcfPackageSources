/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinPaymentNotificationServiceTests.cs
    File description: Legacy WeChat Pay XML notification verification tests.

    Created by: Senparc - 20261227

----------------------------------------------------------------*/

using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Senparc.CO2NET.Helpers;
using Senparc.Weixin;
using Senparc.Xncf.WeixinManager.Domain.Services;
using Senparc.Xncf.WeixinManager.OHS.Local.Controllers;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Tests.Payment
{
    [TestClass]
    public class WeixinPaymentNotificationServiceTests
    {
        private const int AccountId = 42;
        private const string MerchantKey = "legacy-key";

        [TestMethod]
        public async Task ValidPaymentNotificationIsAcceptedOnlyAfterSdkSignatureVerification()
        {
            var audit = new FakeAuditSink();
            var service = CreateService(audit);
            var xml = SignedXml(new Dictionary<string, string>
            {
                ["return_code"] = "SUCCESS",
                ["result_code"] = "SUCCESS",
                ["appid"] = "wx-app",
                ["mch_id"] = "merchant-id",
                ["nonce_str"] = "nonce",
                ["transaction_id"] = "wx-transaction",
                ["out_trade_no"] = "merchant-order",
                ["total_fee"] = "100"
            });

            var result = await service.ReceivePaymentAsync(AccountId, xml);

            Assert.IsTrue(result.Accepted, result.ErrorCode + ": " + result.ErrorMessage);
            Assert.IsTrue(result.SignatureValid);
            Assert.IsTrue(result.ProviderVerified);
            Assert.AreEqual("wx-transaction", result.TransactionId);
            Assert.AreEqual("provider-verified", audit.Records.Single().Detail);
            Assert.IsTrue(audit.Records.Single().Success);
        }

        [TestMethod]
        public async Task InvalidSignatureCannotBeAcceptedOrAuditedAsSuccess()
        {
            var audit = new FakeAuditSink();
            var service = CreateService(audit);
            var xml = SignedXml(new Dictionary<string, string>
            {
                ["return_code"] = "SUCCESS",
                ["result_code"] = "SUCCESS",
                ["appid"] = "wx-app",
                ["mch_id"] = "merchant-id",
                ["transaction_id"] = "wx-transaction",
                ["out_trade_no"] = "merchant-order",
                ["total_fee"] = "100"
            }).Replace("</sign>", "invalid</sign>", StringComparison.Ordinal);

            var result = await service.ReceivePaymentAsync(AccountId, xml);

            Assert.IsFalse(result.Accepted);
            Assert.IsFalse(result.SignatureValid);
            Assert.IsFalse(result.ProviderVerified);
            Assert.AreEqual("SIGNATURE_INVALID", result.ErrorCode);
            Assert.IsFalse(audit.Records.Single().Success);
            Assert.AreEqual("SIGNATURE_INVALID", audit.Records.Single().ErrorCode);
        }

        [TestMethod]
        public async Task ProviderFailureWithAValidSignatureIsNotBusinessSuccess()
        {
            var audit = new FakeAuditSink();
            var service = CreateService(audit);
            var xml = SignedXml(new Dictionary<string, string>
            {
                ["return_code"] = "SUCCESS",
                ["result_code"] = "FAIL",
                ["err_code"] = "ORDER_NOT_EXIST",
                ["appid"] = "wx-app",
                ["mch_id"] = "merchant-id",
                ["transaction_id"] = "wx-transaction",
                ["out_trade_no"] = "merchant-order",
                ["total_fee"] = "100"
            });

            var result = await service.ReceivePaymentAsync(AccountId, xml);

            Assert.IsFalse(result.Accepted);
            Assert.IsTrue(result.SignatureValid);
            Assert.IsFalse(result.ProviderVerified);
            Assert.AreEqual("PROVIDER_RESULT_FAILED", result.ErrorCode);
            Assert.IsFalse(audit.Records.Single().Success);
        }

        [TestMethod]
        public async Task ValidRefundNotificationRequiresSuccessfulRefundStatusAndDetails()
        {
            var audit = new FakeAuditSink();
            var service = CreateService(audit);
            var xml = SignedXml(new Dictionary<string, string>
            {
                ["return_code"] = "SUCCESS",
                ["result_code"] = "SUCCESS",
                ["appid"] = "wx-app",
                ["mch_id"] = "merchant-id",
                ["refund_status"] = "SUCCESS",
                ["out_trade_no"] = "merchant-order",
                ["out_refund_no"] = "merchant-refund",
                ["refund_id"] = "wx-refund",
                ["total_fee"] = "100",
                ["refund_fee"] = "100"
            });

            var result = await service.ReceiveNotificationAsync(AccountId, xml);

            Assert.IsTrue(result.Accepted, result.ErrorCode + ": " + result.ErrorMessage);
            Assert.AreEqual("wx-refund", result.RefundId);
            Assert.AreEqual("merchant-refund", result.OutRefundNo);
            Assert.AreEqual("payment.refund-notification", audit.Records.Single().Action);
        }

        [TestMethod]
        public async Task EncryptedRefundDetailsAreDecryptedBeforeAcceptance()
        {
            var audit = new FakeAuditSink();
            var service = CreateService(audit);
            var refundDetails = "<root>"
                + "<out_trade_no>merchant-order</out_trade_no>"
                + "<out_refund_no>merchant-refund</out_refund_no>"
                + "<refund_id>wx-refund</refund_id>"
                + "<refund_status>SUCCESS</refund_status>"
                + "<total_fee>100</total_fee>"
                + "<refund_fee>80</refund_fee>"
                + "</root>";
            var encryptedDetails = EncryptHelper.AESEncrypt(
                refundDetails,
                EncryptHelper.GetLowerMD5(MerchantKey, Encoding.UTF8));
            var xml = SignedXml(new Dictionary<string, string>
            {
                ["return_code"] = "SUCCESS",
                ["appid"] = "wx-app",
                ["mch_id"] = "merchant-id",
                ["nonce_str"] = "nonce",
                ["req_info"] = encryptedDetails
            });

            var result = await service.ReceiveRefundAsync(AccountId, xml);

            Assert.IsTrue(result.Accepted, result.ErrorCode + ": " + result.ErrorMessage);
            Assert.AreEqual("wx-refund", result.RefundId);
            Assert.AreEqual("merchant-order", result.OutTradeNo);
            Assert.IsTrue(audit.Records.Single().Success);
        }

        [TestMethod]
        public async Task MalformedXmlIsRejectedWithoutProviderSuccess()
        {
            var audit = new FakeAuditSink();
            var service = CreateService(audit);

            var result = await service.ReceivePaymentAsync(
                AccountId,
                "<xml><return_code>SUCCESS</return_code>");

            Assert.IsFalse(result.Accepted);
            Assert.AreEqual("MALFORMED_XML", result.ErrorCode);
            Assert.IsFalse(audit.Records.Single().Success);
        }

        [TestMethod]
        public async Task NotificationEndpointReturnsOnlySafeProviderXml()
        {
            var audit = new FakeAuditSink();
            var service = CreateService(audit);
            var xml = SignedXml(new Dictionary<string, string>
            {
                ["return_code"] = "SUCCESS",
                ["result_code"] = "SUCCESS",
                ["appid"] = "wx-app",
                ["mch_id"] = "merchant-id",
                ["transaction_id"] = "wx-transaction",
                ["out_trade_no"] = "merchant-order",
                ["total_fee"] = "100"
            });
            var controller = new WeixinPaymentNotificationController(service);
            var context = new DefaultHttpContext();
            context.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(xml));
            context.Request.ContentLength = Encoding.UTF8.GetByteCount(xml);
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = context
            };

            var actionResult = await controller.NotifyAsync(
                AccountId,
                CancellationToken.None);
            var content = actionResult as ContentResult;

            Assert.IsNotNull(content);
            Assert.AreEqual(StatusCodes.Status200OK, context.Response.StatusCode);
            StringAssert.Contains(content.Content, "<return_code><![CDATA[SUCCESS]]>");
            Assert.IsFalse(content.Content.Contains("merchant-order", StringComparison.Ordinal));
        }

        private static WeixinPaymentNotificationService CreateService(
            FakeAuditSink audit)
        {
            var orderService = new WeixinPaymentOrderService(
                null,
                null,
                configurationSource: new FakeMerchantConfigurationSource(),
                auditSink: audit);
            return new WeixinPaymentNotificationService(
                orderService,
                null,
                verifier: new LegacyTenPayNotificationVerifier(),
                auditSink: audit);
        }

        private static string SignedXml(
            IDictionary<string, string> values)
        {
            var canonical = string.Join(
                "&",
                values
                    .Where(z => !string.IsNullOrEmpty(z.Value)
                        && !string.Equals(z.Key, "sign", StringComparison.Ordinal)
                        && !string.Equals(z.Key, "key", StringComparison.Ordinal))
                    .OrderBy(z => z.Key, StringComparer.Ordinal)
                    .Select(z => z.Key + "=" + z.Value))
                + "&key=" + MerchantKey;
            var sign = Convert.ToHexString(
                MD5.HashData(Encoding.UTF8.GetBytes(canonical))).ToLowerInvariant();

            var allValues = new Dictionary<string, string>(values)
            {
                ["sign"] = sign
            };
            var body = string.Join(
                string.Empty,
                allValues.Select(z => $"<{z.Key}><![CDATA[{z.Value}]]></{z.Key}>"));
            return "<xml>" + body + "</xml>";
        }

        private sealed class FakeMerchantConfigurationSource
            : IWeixinPaymentMerchantConfigurationSource
        {
            public Task<WeixinPaymentOrderService.WeixinPaymentMerchantConfiguration> GetAsync(
                int accountId)
                => Task.FromResult(
                    new WeixinPaymentOrderService.WeixinPaymentMerchantConfiguration(
                        accountId,
                        "Test merchant",
                        "wx-app",
                        "merchant-id",
                        MerchantKey,
                        null,
                        null));
        }

        private sealed class FakeAuditSink : IWeixinPaymentAuditSink
        {
            public List<AuditRecord> Records { get; } = new();

            public Task RecordAsync(
                int accountId,
                PlatformType platformType,
                string operatorName,
                string action,
                bool success,
                string detail,
                string errorCode)
            {
                Records.Add(new AuditRecord(action, success, detail, errorCode));
                return Task.CompletedTask;
            }
        }

        private sealed record AuditRecord(
            string Action,
            bool Success,
            string Detail,
            string ErrorCode);
    }
}

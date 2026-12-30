/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinPaymentOrderServiceTests.cs
    File description: Focused validation tests for merchant order operations.

    Created by: Senparc - 20261226

    Modified by: Senparc - 20261226
    Change description: Add fake SDK coverage for refund request and query responses.

----------------------------------------------------------------*/

using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Weixin;
using Senparc.Weixin.TenPay.V3;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Tests.Payment
{
    [TestClass]
    public class WeixinPaymentOrderServiceTests
    {
        [TestMethod]
        public void QueryRequiresExactlyOneOrderIdentifier()
        {
            var missing = WeixinPaymentOrderService.ValidateOrderQuery(null, null);
            var both = WeixinPaymentOrderService.ValidateOrderQuery("wx-transaction", "merchant-order");

            Assert.IsFalse(missing.IsValid);
            Assert.AreEqual("ORDER_IDENTIFIER_REQUIRED", missing.ErrorCode);
            Assert.IsFalse(both.IsValid);
            Assert.AreEqual("ORDER_IDENTIFIER_REQUIRED", both.ErrorCode);
        }

        [TestMethod]
        public void QueryRejectsOversizedIdentifier()
        {
            var validation = WeixinPaymentOrderService.ValidateOrderQuery(
                new string('x', 65), null);

            Assert.IsFalse(validation.IsValid);
            Assert.AreEqual("ORDER_IDENTIFIER_TOO_LONG", validation.ErrorCode);
        }

        [TestMethod]
        public void CloseRequiresMerchantOrderNumber()
        {
            var missing = WeixinPaymentOrderService.ValidateCloseOrder(" ");
            var valid = WeixinPaymentOrderService.ValidateCloseOrder(" merchant-order ");

            Assert.IsFalse(missing.IsValid);
            Assert.AreEqual("MERCHANT_ORDER_REQUIRED", missing.ErrorCode);
            Assert.IsTrue(valid.IsValid);
        }

        [TestMethod]
        public void RefundValidationRejectsInvalidAmountsAndMultipleIdentifiers()
        {
            var multiple = WeixinPaymentOrderService.ValidateRefundRequest(
                "transaction", "merchant-order", "refund-order", 100, 20, null);
            var oversized = WeixinPaymentOrderService.ValidateRefundRequest(
                "transaction", null, "refund-order", 100, 101, null);

            Assert.IsFalse(multiple.IsValid);
            Assert.AreEqual("REFUND_ORDER_IDENTIFIER_REQUIRED", multiple.ErrorCode);
            Assert.IsFalse(oversized.IsValid);
            Assert.AreEqual("REFUND_FEE_EXCEEDS_TOTAL", oversized.ErrorCode);
        }

        [TestMethod]
        public async Task RefundUsesSdkResponseAndRecordsAudit()
        {
            var sdk = new FakeRefundSdk(
                "<xml><return_code>SUCCESS</return_code><result_code>SUCCESS</result_code>" +
                "<transaction_id>wx-transaction</transaction_id><out_trade_no>merchant-order</out_trade_no>" +
                "<out_refund_no>refund-order</out_refund_no><refund_id>wx-refund</refund_id>" +
                "<total_fee>1000</total_fee><refund_fee>350</refund_fee><fee_type>CNY</fee_type>" +
                "</xml>");
            var audit = new FakeAuditSink();
            var service = new WeixinPaymentOrderService(
                null,
                null,
                refundSdk: sdk,
                configurationSource: new FakeMerchantConfigurationSource(),
                auditSink: audit);

            var result = await service.RefundAsync(
                42, "wx-transaction", null, "refund-order", 1000, 350,
                "duplicate payment", "operator");

            Assert.IsTrue(result.Success);
            Assert.AreEqual("wx-refund", result.RefundId);
            Assert.AreEqual("wx-transaction", sdk.RefundRequest.TransactionId);
            Assert.AreEqual(350, sdk.RefundRequest.RefundFee);
            Assert.AreEqual("payment.refund-request", audit.Records[0].Action);
            Assert.IsTrue(audit.Records[0].Success);
        }

        [TestMethod]
        public async Task RefundQueryUsesSdkResponseAndDoesNotAssumeSuccess()
        {
            var sdk = new FakeRefundSdk(
                "<xml><return_code>SUCCESS</return_code><result_code>FAIL</result_code>" +
                "<err_code>REFUND_NOT_FOUND</err_code><err_code_des>not found</err_code_des>" +
                "</xml>");
            var audit = new FakeAuditSink();
            var service = new WeixinPaymentOrderService(
                null,
                null,
                refundSdk: sdk,
                configurationSource: new FakeMerchantConfigurationSource(),
                auditSink: audit);

            var result = await service.QueryRefundAsync(
                42, null, null, null, "wx-refund", "operator");

            Assert.IsFalse(result.Success);
            Assert.AreEqual("REFUND_NOT_FOUND", result.ErrorCode);
            Assert.AreEqual("wx-refund", sdk.RefundQueryRequest.RefundId);
            Assert.IsFalse(audit.Records[0].Success);
        }

        [TestMethod]
        public async Task RefundQueryMapsProviderRefundRecords()
        {
            var sdk = new FakeRefundSdk(
                "<xml><return_code>SUCCESS</return_code><result_code>SUCCESS</result_code>" +
                "<transaction_id>wx-transaction</transaction_id><out_trade_no>merchant-order</out_trade_no>" +
                "<total_fee>1000</total_fee><fee_type>CNY</fee_type><refund_count>1</refund_count>" +
                "<out_refund_no_0>refund-order</out_refund_no_0><refund_id_0>wx-refund</refund_id_0>" +
                "<refund_status_0>SUCCESS</refund_status_0><refund_fee_0>350</refund_fee_0>" +
                "<refund_success_time_0>20261226200000</refund_success_time_0></xml>");
            var audit = new FakeAuditSink();
            var service = new WeixinPaymentOrderService(
                null,
                null,
                refundSdk: sdk,
                configurationSource: new FakeMerchantConfigurationSource(),
                auditSink: audit);

            var result = await service.QueryRefundAsync(
                42, "wx-transaction", null, null, null, "operator");

            Assert.IsTrue(result.Success);
            Assert.AreEqual(1, result.Refunds.Count);
            Assert.AreEqual("wx-refund", result.Refunds[0].RefundId);
            Assert.AreEqual(350, result.Refunds[0].RefundFee);
        }

        private sealed class FakeMerchantConfigurationSource
            : IWeixinPaymentMerchantConfigurationSource
        {
            public Task<WeixinPaymentOrderService.WeixinPaymentMerchantConfiguration> GetAsync(
                int accountId)
            {
                return Task.FromResult(
                    new WeixinPaymentOrderService.WeixinPaymentMerchantConfiguration(
                        accountId, "Test merchant", "wx-app", "merchant-id", "legacy-key",
                        null, null, "certificate.p12", "certificate-password"));
            }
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
            string Action, bool Success, string Detail, string ErrorCode);

        private sealed class FakeRefundSdk : IWeixinPaymentRefundSdk
        {
            private readonly string _refundResponse;

            public FakeRefundSdk(string refundResponse)
            {
                _refundResponse = refundResponse;
            }

            public TenPayV3RefundRequestData RefundRequest { get; private set; }
            public TenPayV3RefundQueryRequestData RefundQueryRequest { get; private set; }

            public Task<RefundResult> RefundAsync(
                IServiceProvider serviceProvider,
                TenPayV3RefundRequestData request,
                WeixinPaymentOrderService.WeixinPaymentMerchantConfiguration configuration)
            {
                RefundRequest = request;
                return Task.FromResult(new RefundResult(_refundResponse));
            }

            public Task<RefundQueryResult> RefundQueryAsync(
                TenPayV3RefundQueryRequestData request)
            {
                RefundQueryRequest = request;
                return Task.FromResult(new RefundQueryResult(_refundResponse));
            }
        }
    }
}

/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinTenPayV3ServiceTests.cs
    File description: Contract tests for modern WeChat Pay API v3 operations.

    Created by: Senparc - 20261227

----------------------------------------------------------------*/

using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Weixin;
using Senparc.Weixin.Entities;
using Senparc.Weixin.TenPayV3.Apis.BasePay;
using Senparc.Weixin.TenPayV3.Apis.Entities;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Tests.Payment
{
    [TestClass]
    public class WeixinTenPayV3ServiceTests
    {
        [TestMethod]
        public void OrderValidationRequiresExactlyOneIdentifier()
        {
            var missing = WeixinTenPayV3Service.ValidateOrderQuery(null, null);
            var both = WeixinTenPayV3Service.ValidateOrderQuery("transaction", "merchant-order");
            var oversized = WeixinTenPayV3Service.ValidateOrderQuery(
                new string('x', 65), null);

            Assert.IsFalse(missing.IsValid);
            Assert.AreEqual("ORDER_IDENTIFIER_REQUIRED", missing.ErrorCode);
            Assert.IsFalse(both.IsValid);
            Assert.IsFalse(oversized.IsValid);
            Assert.AreEqual("ORDER_IDENTIFIER_TOO_LONG", oversized.ErrorCode);
        }

        [TestMethod]
        public void RefundValidationRejectsInvalidAmounts()
        {
            var multiple = WeixinTenPayV3Service.ValidateRefundRequest(
                "transaction", "merchant-order", "refund-order", 100, 20, null);
            var tooLarge = WeixinTenPayV3Service.ValidateRefundRequest(
                "transaction", null, "refund-order", 100, 101, null);

            Assert.IsFalse(multiple.IsValid);
            Assert.AreEqual("REFUND_ORDER_IDENTIFIER_REQUIRED", multiple.ErrorCode);
            Assert.IsFalse(tooLarge.IsValid);
            Assert.AreEqual("REFUND_FEE_EXCEEDS_TOTAL", tooLarge.ErrorCode);
        }

        [DataTestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("  ")]
        public async Task QueryUsesModernRequestAndRecordsAudit(string emptyTransactionId)
        {
            var sdk = new FakeTenPayV3Sdk
            {
                OrderResponse = SuccessOrder()
            };
            var audit = new FakeAuditSink();
            var service = CreateService(sdk, audit);

            var result = await service.QueryOrderAsync(
                42, emptyTransactionId, "merchant-order", "operator");

            Assert.IsTrue(result.Success);
            Assert.AreEqual("wx-transaction", result.TransactionId);
            Assert.AreEqual("merchant-order", sdk.OrderRequest.order_no);
            Assert.AreEqual("merchant-id", sdk.OrderRequest.mchid);
            Assert.AreEqual("payment.apiv3.order-query", audit.Records[0].Action);
            Assert.IsTrue(audit.Records[0].Success);
        }

        [TestMethod]
        public async Task CloseUsesModernRequestAndAcceptsNoContentSuccess()
        {
            var sdk = new FakeTenPayV3Sdk
            {
                CloseResponse = SuccessClose()
            };
            var audit = new FakeAuditSink();
            var service = CreateService(sdk, audit);

            var result = await service.CloseOrderAsync(
                42, "merchant-order", "operator");

            Assert.IsTrue(result.Success);
            Assert.AreEqual("merchant-order", sdk.CloseRequest.out_trade_no);
            Assert.AreEqual("payment.apiv3.order-close", audit.Records[0].Action);
        }

        [TestMethod]
        public async Task RefundRequestMapsAmountsAndDoesNotAssumeProviderSuccess()
        {
            var sdk = new FakeTenPayV3Sdk
            {
                RefundResponse = FailureRefund()
            };
            var audit = new FakeAuditSink();
            var service = CreateService(sdk, audit);

            var result = await service.RequestRefundAsync(
                42, "wx-transaction", null, "refund-order",
                1000, 350, "duplicate payment", "operator");

            Assert.IsFalse(result.Success);
            Assert.AreEqual("PARAM_ERROR", result.ErrorCode);
            Assert.AreEqual("wx-transaction", sdk.RefundRequest.transaction_id);
            Assert.AreEqual(350, sdk.RefundRequest.amount.refund);
            Assert.AreEqual(1000, sdk.RefundRequest.amount.total);
            Assert.AreEqual("payment.apiv3.refund-request", audit.Records[0].Action);
            Assert.IsFalse(audit.Records[0].Success);
        }

        [TestMethod]
        public async Task RefundQueryUsesMerchantRefundNumber()
        {
            var sdk = new FakeTenPayV3Sdk
            {
                RefundResponse = SuccessRefund()
            };
            var service = CreateService(sdk, new FakeAuditSink());

            var result = await service.QueryRefundAsync(
                42, "refund-order", "operator");

            Assert.IsTrue(result.Success);
            Assert.AreEqual("refund-order", sdk.RefundQueryRequest.out_refund_no);
            Assert.AreEqual("wx-refund", result.RefundId);
        }

        private static WeixinTenPayV3Service CreateService(
            FakeTenPayV3Sdk sdk, FakeAuditSink audit)
            => new(
                null,
                null,
                sdk,
                new FakeMerchantConfigurationSource(),
                audit);

        private static OrderReturnJson SuccessOrder()
            => new()
            {
                ResultCode = SuccessCode(),
                VerifySignSuccess = true,
                transaction_id = "wx-transaction",
                out_trade_no = "merchant-order",
                trade_state = "SUCCESS",
                trade_state_desc = "支付成功",
                trade_type = "JSAPI",
                amount = new OrderReturnJson.Amount
                {
                    total = 1000,
                    currency = "CNY"
                }
            };

        private static ReturnJsonBase SuccessClose()
            => new()
            {
                ResultCode = SuccessCode(),
                VerifySignSuccess = true
            };

        private static RefundReturnJson SuccessRefund()
            => new()
            {
                ResultCode = SuccessCode(),
                VerifySignSuccess = true,
                transaction_id = "wx-transaction",
                out_trade_no = "merchant-order",
                out_refund_no = "refund-order",
                refund_id = "wx-refund",
                status = "SUCCESS",
                amount = new RefundReturnJson.Amount
                {
                    total = 1000,
                    refund = 350,
                    currency = "CNY"
                }
            };

        private static RefundReturnJson FailureRefund()
            => new()
            {
                ResultCode = new TenPayApiResultCode(
                    "400", "PARAM_ERROR", "invalid", "fix request"),
                VerifySignSuccess = true
            };

        private static TenPayApiResultCode SuccessCode()
            => new("200", "SUCCESS", string.Empty, string.Empty, true);

        private sealed class FakeMerchantConfigurationSource
            : IWeixinTenPayV3MerchantConfigurationSource
        {
            public Task<WeixinTenPayV3MerchantConfiguration> GetAsync(int accountId)
                => Task.FromResult(new WeixinTenPayV3MerchantConfiguration(
                    accountId,
                    "Test merchant",
                    "wx-app",
                    "merchant-id",
                    null,
                    "private-key",
                    "serial-number",
                    "api-v3-key",
                    CertType.RSA));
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

        private sealed class FakeTenPayV3Sdk : IWeixinTenPayV3Sdk
        {
            public QueryRequestData OrderRequest { get; private set; }
            public CloseRequestData CloseRequest { get; private set; }
            public RefundQueryRequestData RefundQueryRequest { get; private set; }
            public RefundRequestData RefundRequest { get; private set; }
            public OrderReturnJson OrderResponse { get; set; }
            public ReturnJsonBase CloseResponse { get; set; }
            public RefundReturnJson RefundResponse { get; set; }

            public Task<OrderReturnJson> QueryByTransactionIdAsync(
                WeixinTenPayV3MerchantConfiguration configuration,
                QueryRequestData request)
            {
                OrderRequest = request;
                return Task.FromResult(OrderResponse);
            }

            public Task<OrderReturnJson> QueryByOutTradeNoAsync(
                WeixinTenPayV3MerchantConfiguration configuration,
                QueryRequestData request)
            {
                OrderRequest = request;
                return Task.FromResult(OrderResponse);
            }

            public Task<ReturnJsonBase> CloseOrderAsync(
                WeixinTenPayV3MerchantConfiguration configuration,
                CloseRequestData request)
            {
                CloseRequest = request;
                return Task.FromResult(CloseResponse);
            }

            public Task<RefundReturnJson> QueryRefundAsync(
                WeixinTenPayV3MerchantConfiguration configuration,
                RefundQueryRequestData request)
            {
                RefundQueryRequest = request;
                return Task.FromResult(RefundResponse);
            }

            public Task<RefundReturnJson> RequestRefundAsync(
                WeixinTenPayV3MerchantConfiguration configuration,
                RefundRequestData request)
            {
                RefundRequest = request;
                return Task.FromResult(RefundResponse);
            }
        }
    }
}

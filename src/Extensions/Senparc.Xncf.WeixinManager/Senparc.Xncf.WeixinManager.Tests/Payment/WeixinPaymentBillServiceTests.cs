/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinPaymentBillServiceTests.cs
    File description: Validation and provider-response tests for payment bill downloads.

    Created by: Senparc - 20261227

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
    public class WeixinPaymentBillServiceTests
    {
        [TestMethod]
        public void BillValidationRequiresExactDateAndKnownType()
        {
            var invalidDate = WeixinPaymentBillService.ValidateRequest(
                "2026/12/26", "trade", "ALL");
            var futureDate = WeixinPaymentBillService.ValidateRequest(
                DateTime.Today.AddDays(1).ToString("yyyy-MM-dd"),
                "trade", "ALL");
            var invalidType = WeixinPaymentBillService.ValidateRequest(
                "2026-12-26", "fundflow", "SUCCESS");

            Assert.IsFalse(invalidDate.IsValid);
            Assert.AreEqual("BILL_DATE_INVALID", invalidDate.ErrorCode);
            Assert.IsFalse(futureDate.IsValid);
            Assert.AreEqual("BILL_DATE_FUTURE", futureDate.ErrorCode);
            Assert.IsFalse(invalidType.IsValid);
            Assert.AreEqual("BILL_TYPE_INVALID", invalidType.ErrorCode);
        }

        [TestMethod]
        public async Task TradeBillUsesInstalledSdkAndReturnsSafeFile()
        {
            var sdk = new FakeBillSdk("交易时间,商户订单号\r\n2026-12-26,order-1\r\n");
            var audit = new FakeAuditSink();
            var service = CreateService(sdk, audit);

            var result = await service.DownloadAsync(
                42, "2026-12-26", "trade", "ALL", "operator");

            Assert.IsTrue(result.Success);
            Assert.AreEqual("text/csv; charset=utf-8", result.ContentType);
            StringAssert.Matches(result.FileName, new System.Text.RegularExpressions.Regex(
                @"^wechat-pay-trade-2026-12-26-[0-9a-f]{32}\.csv$"));
            StringAssert.Contains(
                System.Text.Encoding.UTF8.GetString(result.Content),
                "order-1");
            Assert.AreEqual("2026-12-26", sdk.Request.LegacyRequest.BillDate);
            Assert.AreEqual("ALL", sdk.Request.LegacyRequest.BillType);
            Assert.IsTrue(audit.Records[0].Success);
            Assert.AreEqual("payment.bill-download", audit.Records[0].Action);
        }

        [TestMethod]
        public async Task FundflowBillMapsToFundflowProviderDiscriminator()
        {
            var sdk = new FakeBillSdk("资金流水\r\n2026-12-26,100\r\n");
            var audit = new FakeAuditSink();
            var service = CreateService(sdk, audit);

            var result = await service.DownloadAsync(
                42, "2026-12-26", "fundflow", "BASIC", "operator");

            Assert.IsTrue(result.Success);
            Assert.AreEqual("fundflow", result.BillKind);
            Assert.AreEqual("BASIC", result.BillType);
            Assert.AreEqual("FUND_FLOW", sdk.Request.LegacyRequest.BillType);
            Assert.AreEqual("BASIC", sdk.Request.BillType);
        }

        [TestMethod]
        public async Task ProviderFailureDoesNotReturnAFileOrFakeSuccess()
        {
            var sdk = new FakeBillSdk(
                "<xml><return_code>SUCCESS</return_code><result_code>FAIL</result_code>" +
                "<err_code>DATE_ERROR</err_code></xml>");
            var audit = new FakeAuditSink();
            var service = CreateService(sdk, audit);

            var result = await service.DownloadAsync(
                42, "2026-12-26", "trade", "ALL", "operator");

            Assert.IsFalse(result.Success);
            Assert.AreEqual("DATE_ERROR", result.ErrorCode);
            Assert.IsNull(result.Content);
            Assert.IsFalse(audit.Records[0].Success);
        }

        private static WeixinPaymentBillService CreateService(
            IWeixinPaymentBillSdk sdk, FakeAuditSink audit)
        {
            return new WeixinPaymentBillService(
                null,
                null,
                sdk,
                new FakeMerchantConfigurationSource(),
                audit);
        }

        private sealed class FakeMerchantConfigurationSource
            : IWeixinPaymentMerchantConfigurationSource
        {
            public Task<WeixinPaymentOrderService.WeixinPaymentMerchantConfiguration>
                GetAsync(int accountId)
            {
                return Task.FromResult(
                    new WeixinPaymentOrderService.WeixinPaymentMerchantConfiguration(
                        accountId,
                        "Test merchant",
                        "wx-app",
                        "merchant-id",
                        "legacy-key",
                        null,
                        null,
                        "certificate.p12",
                        "certificate-password"));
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

        private sealed class FakeBillSdk : IWeixinPaymentBillSdk
        {
            private readonly string _response;

            public FakeBillSdk(string response)
            {
                _response = response;
            }

            public WeixinPaymentBillSdkRequest Request { get; private set; }

            public Task<string> DownloadBillAsync(
                WeixinPaymentBillSdkRequest request)
            {
                Request = request;
                return Task.FromResult(_response);
            }
        }
    }
}

/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinPaymentReadOnlyServiceTests.cs
    File description: Tests for safe legacy customs and profit-sharing queries.

    Created by: Senparc - 20261227

----------------------------------------------------------------*/

using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Weixin;
using Senparc.Weixin.TenPay.V3;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Tests.Payment
{
    [TestClass]
    public class WeixinPaymentReadOnlyServiceTests
    {
        [TestMethod]
        public void QueryValidationRequiresExactlyOneIdentifier()
        {
            var customs = WeixinPaymentReadOnlyService
                .ValidateCustomsDeclarationQuery(
                    "SHANGHAI", "transaction", "out-trade", null, null);
            var missingCustoms = WeixinPaymentReadOnlyService
                .ValidateCustomsDeclarationQuery(
                    null, "transaction", null, null, null);
            var profit = WeixinPaymentReadOnlyService
                .ValidateProfitSharingQuery("transaction", "out-order");

            Assert.IsFalse(customs.IsValid);
            Assert.AreEqual("CUSTOMS_IDENTIFIER_REQUIRED", customs.ErrorCode);
            Assert.IsFalse(missingCustoms.IsValid);
            Assert.AreEqual("CUSTOMS_REQUIRED", missingCustoms.ErrorCode);
            Assert.IsFalse(profit.IsValid);
            Assert.AreEqual("PROFIT_SHARING_IDENTIFIER_REQUIRED", profit.ErrorCode);
        }

        [TestMethod]
        public async Task CustomsQueryUsesLegacySignatureAndValidatesResponse()
        {
            var sdk = new FakeCustomsSdk(new CustomsDeclareQueryResult(
                "<xml><return_code>SUCCESS</return_code><result_code>SUCCESS</result_code>" +
                "<transaction_id>wechat-transaction</transaction_id><count>1</count>" +
                "<sub_order_no_0>sub-order</sub_order_no_0>" +
                "<mch_customs_no_0>customs-no</mch_customs_no_0>" +
                "<customs_0>SHANGHAI</customs_0><state_0>SUCCESS</state_0></xml>"));
            var audit = new FakeAuditSink();
            var service = CreateService(sdk, null, audit);

            var result = await service.QueryCustomsDeclarationAsync(
                42, "SHANGHAI", "wechat-transaction", null, null, null, "operator");

            Assert.IsTrue(result.Success);
            Assert.AreEqual("merchant-id", result.MerchantId);
            Assert.AreEqual("wechat-transaction", sdk.Request.transaction_id);
            Assert.AreEqual("SHANGHAI", sdk.Request.customs);
            Assert.AreEqual("legacy-key", sdk.Key);
            Assert.AreEqual("SUCCESS", result.SubOrders[0].State);
            Assert.AreEqual("payment.customs-declaration-query",
                audit.Records[0].Action);
            Assert.IsTrue(audit.Records[0].Success);
        }

        [TestMethod]
        public async Task ProfitSharingQueryUsesLegacySignatureAndMapsResult()
        {
            var sdk = new FakeProfitSharingSdk(new ProfitSharingQueryResult(
                "<xml><return_code>SUCCESS</return_code><result_code>SUCCESS</result_code>" +
                "<transaction_id>wechat-transaction</transaction_id>" +
                "<out_order_no>profit-order</out_order_no><order_id>profit-id</order_id>" +
                "<status>FINISHED</status><amount>100</amount>" +
                "<description>completed</description><receivers>[]</receivers></xml>"));
            var audit = new FakeAuditSink();
            var service = CreateService(null, sdk, audit);

            var result = await service.QueryProfitSharingAsync(
                42, null, "profit-order", "operator");

            Assert.IsTrue(result.Success);
            Assert.AreEqual("profit-order", result.OutOrderNo);
            Assert.AreEqual(100, result.Amount);
            Assert.AreEqual("merchant-id", sdk.Request.MchId);
            Assert.AreEqual("profit-order", sdk.Request.OutOrderNo);
            Assert.AreEqual("legacy-key", sdk.Request.Key);
            Assert.AreEqual("payment.profit-sharing-query",
                audit.Records[0].Action);
            Assert.IsTrue(audit.Records[0].Success);
        }

        [TestMethod]
        public async Task ProviderFailureDoesNotBecomeSuccessfulQuery()
        {
            var sdk = new FakeProfitSharingSdk(new ProfitSharingQueryResult(
                "<xml><return_code>SUCCESS</return_code><result_code>FAIL</result_code>" +
                "<err_code>ORDER_NOT_FOUND</err_code><receivers>[]</receivers></xml>"));
            var audit = new FakeAuditSink();
            var service = CreateService(null, sdk, audit);

            var result = await service.QueryProfitSharingAsync(
                42, "wechat-transaction", null, "operator");

            Assert.IsFalse(result.Success);
            Assert.AreEqual("ORDER_NOT_FOUND", result.ErrorCode);
            Assert.AreEqual(0, result.Receivers.Count);
            Assert.IsFalse(audit.Records[0].Success);
        }

        [TestMethod]
        public async Task InvalidMerchantConfigurationStopsProviderCall()
        {
            var sdk = new FakeProfitSharingSdk(new ProfitSharingQueryResult(
                "<xml><return_code>SUCCESS</return_code><result_code>SUCCESS</result_code>" +
                "<transaction_id>wechat-transaction</transaction_id>" +
                "<status>FINISHED</status><receivers>[]</receivers></xml>"));
            var audit = new FakeAuditSink();
            var source = new FakeMerchantConfigurationSource { Enabled = false };
            var service = CreateService(null, sdk, audit, source);

            var result = await service.QueryProfitSharingAsync(
                42, "wechat-transaction", null, "operator");

            Assert.IsFalse(result.Success);
            Assert.AreEqual("ACCOUNT_DISABLED", result.ErrorCode);
            Assert.IsNull(sdk.Request);
            Assert.IsFalse(audit.Records[0].Success);
        }

        [TestMethod]
        public async Task SuccessfulProviderCodeWithoutQueryDataIsRejected()
        {
            var sdk = new FakeProfitSharingSdk(new ProfitSharingQueryResult(
                "<xml><return_code>SUCCESS</return_code><result_code>SUCCESS</result_code>" +
                "<receivers>[]</receivers></xml>"));
            var audit = new FakeAuditSink();
            var service = CreateService(null, sdk, audit);

            var result = await service.QueryProfitSharingAsync(
                42, "wechat-transaction", null, "operator");

            Assert.IsFalse(result.Success);
            Assert.AreEqual("INCOMPLETE_RESPONSE", result.ErrorCode);
            Assert.IsFalse(audit.Records[0].Success);
        }

        private static WeixinPaymentReadOnlyService CreateService(
            IWeixinPaymentCustomsDeclarationSdk customsSdk,
            IWeixinPaymentProfitSharingSdk profitSharingSdk,
            FakeAuditSink audit,
            FakeMerchantConfigurationSource source = null)
            => new(
                null,
                null,
                customsSdk,
                profitSharingSdk,
                source ?? new FakeMerchantConfigurationSource(),
                audit);

        private sealed class FakeMerchantConfigurationSource
            : IWeixinPaymentMerchantConfigurationSource
        {
            public bool Enabled { get; set; } = true;

            public Task<WeixinPaymentOrderService.WeixinPaymentMerchantConfiguration>
                GetAsync(int accountId)
                => Task.FromResult(
                    new WeixinPaymentOrderService.WeixinPaymentMerchantConfiguration(
                        accountId,
                        "Test merchant",
                        "wx-app",
                        "merchant-id",
                        "legacy-key",
                        null,
                        null,
                        enabled: Enabled));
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

        private sealed class FakeCustomsSdk : IWeixinPaymentCustomsDeclarationSdk
        {
            private readonly CustomsDeclareQueryResult _response;

            public FakeCustomsSdk(CustomsDeclareQueryResult response)
            {
                _response = response;
            }

            public CustomsDeclareQueryRequestData Request { get; private set; }

            public string Key { get; private set; }

            public Task<CustomsDeclareQueryResult> QueryAsync(
                CustomsDeclareQueryRequestData request, string key)
            {
                Request = request;
                Key = key;
                return Task.FromResult(_response);
            }
        }

        private sealed class FakeProfitSharingSdk : IWeixinPaymentProfitSharingSdk
        {
            private readonly ProfitSharingQueryResult _response;

            public FakeProfitSharingSdk(ProfitSharingQueryResult response)
            {
                _response = response;
            }

            public TenpayV3ProtfitSharingQueryRequestData Request { get; private set; }

            public Task<ProfitSharingQueryResult> QueryAsync(
                TenpayV3ProtfitSharingQueryRequestData request)
            {
                Request = request;
                return Task.FromResult(_response);
            }
        }
    }
}

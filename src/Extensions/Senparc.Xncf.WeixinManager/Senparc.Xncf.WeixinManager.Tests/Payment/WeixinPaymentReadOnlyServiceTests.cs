/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinPaymentReadOnlyServiceTests.cs
    File description: Tests for safe legacy customs and profit-sharing queries.

    Created by: Senparc - 20261227

    Modified by: Senparc - 20261231
    Change description: Verify red packet query safeguards with a fake SDK.

----------------------------------------------------------------*/

using Microsoft.Extensions.Configuration;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Weixin;
using Senparc.Weixin.TenPay.V3;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Tests.Payment
{
    [TestClass]
    public class WeixinPaymentReadOnlyServiceTests
    {
        [TestMethod]
        public async Task RedPackRequiresOptInOperatorValidBillAndEnabledDirectMerchantCertificate()
        {
            var sdk = new FakeRedPackSdk();
            var audit = new FakeAuditSink();
            var source = new FakeMerchantConfigurationSource();
            var disabled = new WeixinPaymentReadOnlyService(null, null, configurationSource: source,
                auditSink: audit, redPackSdk: sdk);
            Assert.AreEqual("RED_PACK_DISABLED",
                (await disabled.QueryRedPackAsync(42, "123", false, "operator")).ErrorCode);

            var service = CreateRedPackService(sdk, audit, source);
            Assert.AreEqual("OPERATOR_REQUIRED",
                (await service.QueryRedPackAsync(42, "123", false, null)).ErrorCode);
            Assert.AreEqual("INVALID_BILL_NO",
                (await service.QueryRedPackAsync(42, "123<", false, "operator")).ErrorCode);
            Assert.AreEqual("DIRECT_MERCHANT_CERTIFICATE_REQUIRED",
                (await service.QueryRedPackAsync(42, "123", false, "operator")).ErrorCode);
            source.Enabled = false;
            Assert.AreEqual("ACCOUNT_DISABLED",
                (await service.QueryRedPackAsync(42, "123", false, "operator")).ErrorCode);
            Assert.IsNull(sdk.BillNo);
            Assert.AreEqual(5, audit.Records.Count);
            Assert.IsTrue(audit.Records.TrueForAll(r => !r.Success));
        }

        [DataTestMethod]
        [DataRow(false, "payment.red-pack-query")]
        [DataRow(true, "payment.work-red-pack-query")]
        public async Task RedPackReturnsOnlyBoundStatusAndAmount(bool work, string action)
        {
            var sdk = new FakeRedPackSdk();
            var audit = new FakeAuditSink();
            var service = CreateRedPackService(sdk, audit);
            var result = await service.QueryRedPackAsync(42, "bill123", work, "operator");
            Assert.IsTrue(result.Success);
            Assert.AreEqual("RECEIVED", result.Status);
            Assert.AreEqual(123, result.AmountFen);
            Assert.AreEqual(work, sdk.Work);
            Assert.AreEqual("bill123", sdk.BillNo);
            Assert.AreEqual("legacy-key", sdk.Key);
            Assert.AreEqual("private.p12", sdk.CertificatePath);
            Assert.AreEqual(action, audit.Records[0].Action);
            Assert.IsTrue(audit.Records[0].Success);
            var serialized = JsonSerializer.Serialize(new { result, audit.Records });
            foreach (var secret in new[] { "private", "legacy-key", "bill123", "merchant-id" })
                Assert.IsFalse(serialized.Contains(secret));
        }

        [TestMethod]
        public async Task RedPackRejectsUnrelatedIncompleteAndFailedResponsesWithoutLeakingErrors()
        {
            var sdk = new FakeRedPackSdk();
            var audit = new FakeAuditSink();
            var service = CreateRedPackService(sdk, audit);
            async Task AssertFailure(string code)
            {
                var result = await service.QueryRedPackAsync(42, "bill123", true, "operator");
                Assert.IsFalse(result.Success);
                Assert.AreEqual(code, result.ErrorCode);
                Assert.IsNull(result.AmountFen);
                Assert.IsFalse(JsonSerializer.Serialize(new { result, audit.Records }).Contains("private"));
            }
            sdk.Response.mch_id = "other";
            await AssertFailure("INVALID_RESPONSE");
            sdk.Response.mch_id = "merchant-id";
            sdk.Response.mch_billno = "other";
            await AssertFailure("INVALID_RESPONSE");
            sdk.Response.mch_billno = "bill123";
            sdk.Response.status = "private";
            await AssertFailure("INVALID_RESPONSE");
            sdk.Response.result_code = false;
            await AssertFailure("PROVIDER_ERROR");
            sdk.Response = null;
            await AssertFailure("SDK_ERROR");
            Assert.IsTrue(audit.Records.TrueForAll(r => !r.Success));
        }

        private static WeixinPaymentReadOnlyService CreateRedPackService(
            FakeRedPackSdk sdk, FakeAuditSink audit, FakeMerchantConfigurationSource source = null)
        {
            var settings = new ConfigurationManager();
            settings[WeixinPaymentReadOnlyService.RedPackSetting] = "true";
            return new WeixinPaymentReadOnlyService(null, null,
                configurationSource: source ?? new FakeMerchantConfigurationSource { CertificatePath = "private.p12" },
                auditSink: audit, redPackSdk: sdk, settings: settings);
        }

        private sealed class FakeRedPackSdk : IWeixinPaymentRedPackSdk
        {
            public bool Work { get; private set; }
            public string BillNo { get; private set; }
            public string Key { get; private set; }
            public string CertificatePath { get; private set; }
            public SearchRedPackResult Response { get; set; } = new()
            {
                return_code = true, result_code = true, mch_id = "merchant-id", mch_billno = "bill123",
                status = "RECEIVED", total_amount = "123", remark = "private", err_code = "private"
            };

            public Task<SearchRedPackResult> QueryAsync(bool work, string appId, string merchantId,
                string key, string certificatePath, string billNo, CancellationToken cancellationToken)
            {
                Work = work;
                BillNo = billNo;
                Key = key;
                CertificatePath = certificatePath;
                return Task.FromResult(Response ?? throw new System.Exception("private"));
            }
        }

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
            public string CertificatePath { get; set; }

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
                        certificatePath: CertificatePath,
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

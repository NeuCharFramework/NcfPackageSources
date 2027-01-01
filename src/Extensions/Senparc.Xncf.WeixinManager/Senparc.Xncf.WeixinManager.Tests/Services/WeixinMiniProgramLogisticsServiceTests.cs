/*----------------------------------------------------------------
    Copyright (C) 2026 Senparc
    File name: WeixinMiniProgramLogisticsServiceTests.cs
    File description: Offline checks for Mini Program logistics queries.
    Created by: Senparc - 20261231
----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Weixin;
using Senparc.Xncf.WeixinManager.Domain.Services;

namespace Senparc.Xncf.WeixinManager.Tests.Services;

[TestClass]
public class WeixinMiniProgramLogisticsServiceTests
{
    [TestMethod]
    public async Task QueryRequiresOperatorAndValidIdentifiers()
    {
        var client = new FakeLogisticsClient();
        var audit = new FakeLogisticsAuditSink();
        var service = new WeixinMiniProgramLogisticsService(
            new FakeLogisticsAccountProvider(), client, audit);

        Assert.AreEqual("DENIED", (await service.QueryAsync(new MiniProgramLogisticsQuery(12, "BindAccounts"), null)).ErrorCode);
        Assert.AreEqual("INVALID", (await service.QueryAsync(new MiniProgramLogisticsQuery(12, "ImmediateOrder"), "admin")).ErrorCode);
        Assert.AreEqual("INVALID", (await service.QueryAsync(new MiniProgramLogisticsQuery(12, "Unknown"), "admin")).ErrorCode);
        Assert.AreEqual(0, client.Calls);
        Assert.IsTrue(audit.Records.All(record => record.Success == false));
    }

    [TestMethod]
    public async Task QueryReturnsClientSummaryAndHidesProviderErrors()
    {
        var client = new FakeLogisticsClient
        {
            Result = new MpCommerceResult(new { count = 2 })
        };
        var audit = new FakeLogisticsAuditSink();
        var service = new WeixinMiniProgramLogisticsService(
            new FakeLogisticsAccountProvider(), client, audit);

        var result = await service.QueryAsync(new MiniProgramLogisticsQuery(12, "BindAccounts"), "admin");
        Assert.IsNull(result.ErrorCode);
        Assert.AreEqual(1, client.Calls);
        Assert.AreEqual("token-value", client.LastToken);
        Assert.AreEqual("wx-mini", client.LastAppId);
        Assert.IsTrue(audit.Records.Single().Success);

        client.ThrowOnQuery = true;
        var failed = await service.QueryAsync(new MiniProgramLogisticsQuery(12, "BindAccounts"), "admin");
        Assert.AreEqual("SDK_ERROR", failed.ErrorCode);
        Assert.IsNull(failed.Summary);
        Assert.IsFalse((audit.Records.Last().ErrorCode ?? string.Empty).Contains("secret-url"));
    }

    [TestMethod]
    public async Task CreatingDeliveryOrderRequiresExactConfirmationAndValidatedData()
    {
        var client = new FakeLogisticsClient();
        var audit = new FakeLogisticsAuditSink();
        var service = new WeixinMiniProgramLogisticsService(
            new FakeLogisticsAccountProvider(), client, audit);
        var order = ValidOrder();

        var unconfirmed = await service.QueryAsync(
            new MiniProgramLogisticsQuery(12, "CreateOrder", Order: order), "admin");
        var mismatched = await service.QueryAsync(
            new MiniProgramLogisticsQuery(12, "CreateOrder", Order: order, Confirmed: true,
                Confirmation: "other-order"), "admin");
        var invalidPhone = order with
        {
            Receiver = order.Receiver with { Mobile = "555<script>" }
        };
        var invalid = await service.QueryAsync(
            new MiniProgramLogisticsQuery(12, "CreateOrder", Order: invalidPhone, Confirmed: true,
                Confirmation: order.OrderId), "admin");

        Assert.AreEqual("INVALID", unconfirmed.ErrorCode);
        Assert.AreEqual("INVALID", mismatched.ErrorCode);
        Assert.AreEqual("INVALID", invalid.ErrorCode);
        Assert.AreEqual(0, client.Calls);
        Assert.IsTrue(audit.Records.All(record => record.Success == false));
    }

    [TestMethod]
    public async Task ConfirmedDeliveryOrderUsesEnabledAccountAndDoesNotAuditPersonalDetails()
    {
        var client = new FakeLogisticsClient { Result = new MpCommerceResult(new { orderId = "merchant-1" }) };
        var audit = new FakeLogisticsAuditSink();
        var service = new WeixinMiniProgramLogisticsService(
            new FakeLogisticsAccountProvider(), client, audit);
        var order = ValidOrder();

        var result = await service.QueryAsync(
            new MiniProgramLogisticsQuery(12, "CreateOrder", Order: order, Confirmed: true,
                Confirmation: order.OrderId), "admin");

        Assert.IsNull(result.ErrorCode);
        Assert.AreEqual(1, client.Calls);
        Assert.AreEqual("token-value", client.LastToken);
        Assert.AreSame(order, client.LastQuery.Order);
        Assert.IsTrue(audit.Records.Single().Success);
        Assert.AreEqual("mini-program.logistics.CreateOrder", audit.Records.Single().Action);
        Assert.AreEqual("confirmed-write", audit.Records.Single().Detail);
        Assert.IsFalse(audit.Records.Single().Detail.Contains(order.Receiver.Mobile));
    }

    [TestMethod]
    public async Task CancellingDeliveryOrderRequiresExactOrderIdConfirmation()
    {
        var client = new FakeLogisticsClient();
        var audit = new FakeLogisticsAuditSink();
        var service = new WeixinMiniProgramLogisticsService(
            new FakeLogisticsAccountProvider(), client, audit);
        var request = new MiniProgramLogisticsQuery(12, "CancelOrder",
            Reference: "merchant-1", Code: "provider-1", Extra: "openid-1");

        var unconfirmed = await service.QueryAsync(request, "admin");
        var mismatched = await service.QueryAsync(
            request with { Confirmed = true, Confirmation = "different" }, "admin");
        var result = await service.QueryAsync(
            request with { Confirmed = true, Confirmation = request.Reference }, "admin");

        Assert.AreEqual("INVALID", unconfirmed.ErrorCode);
        Assert.AreEqual("INVALID", mismatched.ErrorCode);
        Assert.IsNull(result.ErrorCode);
        Assert.AreEqual(1, client.Calls);
        Assert.AreEqual("CancelOrder", client.LastQuery.Operation);
        Assert.AreEqual("confirmed-write", audit.Records.Last().Detail);
    }

    private static MiniProgramDeliveryOrder ValidOrder() => new(
        "merchant-1", "openid-1", "provider-1", "business-1",
        new MiniProgramDeliveryAddress("Sender", "13800138000", "Shanghai", "Shanghai", "Pudong", "Sender address"),
        new MiniProgramDeliveryAddress("Recipient", "13900139000", "Shanghai", "Shanghai", "Xuhui", "Recipient address"),
        "Books", 1, 0.5m, "Leave at door");

    private sealed class FakeLogisticsAccountProvider : IWeixinMiniProgramAccountProvider
    {
        public Task<WeixinMiniProgramAccountContext> GetAsync(int accountId)
            => Task.FromResult(accountId == 12
                ? new WeixinMiniProgramAccountContext(12, "Mini", "wx-mini", "token-value")
                : throw new InvalidOperationException("missing"));
    }

    private sealed class FakeLogisticsClient : IWeixinMiniProgramLogisticsClient
    {
        public int Calls { get; private set; }
        public string LastToken { get; private set; }
        public string LastAppId { get; private set; }
        public MiniProgramLogisticsQuery LastQuery { get; private set; }
        public bool ThrowOnQuery { get; set; }
        public MpCommerceResult Result { get; set; } = new(new { count = 0 });

        public Task<MpCommerceResult> QueryAsync(string accessToken, string appId, MiniProgramLogisticsQuery query)
        {
            Calls++;
            LastToken = accessToken;
            LastAppId = appId;
            LastQuery = query;
            if (ThrowOnQuery)
            {
                throw new InvalidOperationException("secret-url?access_token=abc");
            }

            return Task.FromResult(Result);
        }
    }

    private sealed class FakeLogisticsAuditSink : IWeixinMiniProgramAnalyticsAuditSink
    {
        public List<(bool Success, string ErrorCode, string Action, string Detail)> Records { get; } = new();

        public Task RecordAsync(int accountId, PlatformType platformType, string operatorName,
            string action, bool success, string detail, string errorCode)
        {
            Records.Add((success, errorCode, action, detail));
            return Task.CompletedTask;
        }
    }
}

/*----------------------------------------------------------------
    Copyright (C) 2026 Senparc
    File name: WeixinMiniProgramLogisticsServiceTests.cs
    File description: Offline checks for Mini Program logistics queries.
    Created by: Senparc - 20261231
----------------------------------------------------------------*/

using System;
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
        Assert.IsTrue(audit.Records.Single().Success);

        client.ThrowOnQuery = true;
        var failed = await service.QueryAsync(new MiniProgramLogisticsQuery(12, "BindAccounts"), "admin");
        Assert.AreEqual("SDK_ERROR", failed.ErrorCode);
        Assert.IsNull(failed.Summary);
        Assert.IsFalse((audit.Records.Last().ErrorCode ?? string.Empty).Contains("secret-url"));
    }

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
        public bool ThrowOnQuery { get; set; }
        public MpCommerceResult Result { get; set; } = new(new { count = 0 });

        public Task<MpCommerceResult> QueryAsync(string accessToken, MiniProgramLogisticsQuery query)
        {
            Calls++;
            LastToken = accessToken;
            if (ThrowOnQuery)
            {
                throw new InvalidOperationException("secret-url?access_token=abc");
            }

            return Task.FromResult(Result);
        }
    }

    private sealed class FakeLogisticsAuditSink : IWeixinMiniProgramAnalyticsAuditSink
    {
        public List<(bool Success, string ErrorCode)> Records { get; } = new();

        public Task RecordAsync(int accountId, PlatformType platformType, string operatorName,
            string action, bool success, string detail, string errorCode)
        {
            Records.Add((success, errorCode));
            return Task.CompletedTask;
        }
    }
}

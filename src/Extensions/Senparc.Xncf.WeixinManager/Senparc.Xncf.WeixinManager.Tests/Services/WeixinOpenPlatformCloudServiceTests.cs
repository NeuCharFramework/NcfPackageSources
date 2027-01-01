/*----------------------------------------------------------------
    Copyright (C) 2027 Senparc
    File name: WeixinOpenPlatformCloudServiceTests.cs
    File description: Offline checks for Open Platform CloudBase queries.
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
public class WeixinOpenPlatformCloudServiceTests
{
    [TestMethod]
    public async Task QueryRequiresOperatorAuthorizerAndEnvironmentWhenNeeded()
    {
        var client = new FakeCloudClient();
        var audit = new FakeCloudAuditSink();
        var service = new WeixinOpenPlatformCloudService(
            new FakeCloudAccountProvider(), client, audit);

        Assert.AreEqual("DENIED", (await service.QueryAsync(new OpenPlatformCloudQuery(3, 8, "Environments"), null)).ErrorCode);
        Assert.AreEqual("INVALID", (await service.QueryAsync(new OpenPlatformCloudQuery(3, 8, "Functions"), "admin")).ErrorCode);
        Assert.AreEqual("UNAVAILABLE", (await service.QueryAsync(new OpenPlatformCloudQuery(3, 9, "Environments"), "admin")).ErrorCode);
        Assert.AreEqual(0, client.Calls);
        Assert.IsTrue(audit.Records.All(record => record.Success == false));
    }

    [TestMethod]
    public async Task QueryReturnsMaskedSummaryWithoutSecrets()
    {
        var client = new FakeCloudClient
        {
            Result = new MpCommerceResult(new { env = "prod", functions = 2 })
        };
        var audit = new FakeCloudAuditSink();
        var service = new WeixinOpenPlatformCloudService(
            new FakeCloudAccountProvider(), client, audit);

        var result = await service.QueryAsync(new OpenPlatformCloudQuery(3, 8, "Functions", "prod-env"), "admin");
        Assert.IsNull(result.ErrorCode);
        Assert.AreEqual("authorizer-token", client.LastAuthorizerToken);
        Assert.IsTrue(audit.Records.Single().Success);

        client.ThrowOnQuery = true;
        var failed = await service.QueryAsync(new OpenPlatformCloudQuery(3, 8, "Callback"), "admin");
        Assert.AreEqual("SDK_ERROR", failed.ErrorCode);
        Assert.IsFalse(System.Text.Json.JsonSerializer.Serialize(failed).Contains("secret"));
    }

    private sealed class FakeCloudAccountProvider : IWeixinOpenPlatformCloudAccountProvider
    {
        public Task<WeixinOpenPlatformCloudContext> GetAsync(int accountId, int authorizerId)
            => Task.FromResult(accountId == 3 && authorizerId == 8
                ? new WeixinOpenPlatformCloudContext(3, 8, "wx-auth", "authorizer-token", "component-token")
                : null);
    }

    private sealed class FakeCloudClient : IWeixinOpenPlatformCloudClient
    {
        public int Calls { get; private set; }
        public string LastAuthorizerToken { get; private set; }
        public bool ThrowOnQuery { get; set; }
        public MpCommerceResult Result { get; set; } = new(new { env = "none" });

        public Task<MpCommerceResult> QueryAsync(WeixinOpenPlatformCloudContext context, OpenPlatformCloudQuery query)
        {
            Calls++;
            LastAuthorizerToken = context.AuthorizerAccessToken;
            if (ThrowOnQuery)
            {
                throw new InvalidOperationException("secret cloud token");
            }

            return Task.FromResult(Result);
        }
    }

    private sealed class FakeCloudAuditSink : IWeixinSemanticAuditSink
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

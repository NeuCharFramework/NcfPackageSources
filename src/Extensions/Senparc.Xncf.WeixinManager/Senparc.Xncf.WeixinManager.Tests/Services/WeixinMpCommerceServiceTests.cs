/*----------------------------------------------------------------
    Copyright (C) 2027 Senparc
    File name: WeixinMpCommerceServiceTests.cs
    File description: Offline checks for official-account card, invoice and merchant queries.
    Created by: Senparc - 20261231
----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Weixin;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.WeixinManager.Domain.Services;

namespace Senparc.Xncf.WeixinManager.Tests.Services;

[TestClass]
public class WeixinMpCommerceServiceTests
{
    [TestMethod]
    public async Task QueryRequiresOperatorEnabledAccountAndValidIdentifiers()
    {
        var client = new FakeCommerceClient();
        var audit = new FakeCommerceAuditSink();
        var accounts = new FakeCommerceAccountProvider(CreateAccount());
        var service = new WeixinMpCommerceService(accounts, client, audit);

        Assert.AreEqual("DENIED", (await service.QueryAsync(new MpCommerceQuery(12, "Cards"), null)).ErrorCode);
        Assert.AreEqual("INVALID", (await service.QueryAsync(new MpCommerceQuery(12, "CardStock"), "admin")).ErrorCode);
        Assert.AreEqual("INVALID", (await service.QueryAsync(new MpCommerceQuery(12, "Unknown"), "admin")).ErrorCode);

        accounts.Account.SetEnabled(false);
        Assert.AreEqual("UNAVAILABLE", (await service.QueryAsync(new MpCommerceQuery(12, "Cards"), "admin")).ErrorCode);
        Assert.AreEqual(0, client.Calls);
        Assert.IsTrue(audit.Records.All(record => record.Success == false));
    }

    [TestMethod]
    public async Task QueryReturnsClientSummaryAndDoesNotLeakProviderErrors()
    {
        var client = new FakeCommerceClient
        {
            Result = new MpCommerceResult(new { total_num = 2, cards = new[] { "***1234" } })
        };
        var audit = new FakeCommerceAuditSink();
        var service = new WeixinMpCommerceService(
            new FakeCommerceAccountProvider(CreateAccount()), client, audit);

        var result = await service.QueryAsync(new MpCommerceQuery(12, "Cards"), "admin");
        Assert.IsNull(result.ErrorCode);
        Assert.AreEqual(1, client.Calls);
        Assert.AreEqual("wx-app", client.LastAppId);
        StringAssert.Contains(result.Summary.ToString(), "total_num");
        Assert.IsTrue(audit.Records.Single().Success);

        client.ThrowOnQuery = true;
        var failed = await service.QueryAsync(new MpCommerceQuery(12, "Cards"), "admin");
        Assert.AreEqual("SDK_ERROR", failed.ErrorCode);
        Assert.IsNull(failed.Summary);
        Assert.IsFalse(audit.Records.Last().Success);
        Assert.IsFalse((audit.Records.Last().ErrorCode ?? string.Empty).Contains("secret-url"));
    }

    [TestMethod]
    public void InvoiceProjectionMasksBillingNumbers()
    {
        var masked = WeixinMpCommerceClient.InvoiceStatus(new Senparc.Weixin.MP.AdvancedAPIs.GetInvoiceInfoResultJson
        {
            user_info = new Senparc.Weixin.MP.AdvancedAPIs.User_Info
            {
                billing_no = "INV12345678",
                fee = 100,
                tax = 6
            }
        });
        Assert.IsNull(masked.ErrorCode);
        var json = System.Text.Json.JsonSerializer.Serialize(masked.Summary);
        Assert.IsFalse(json.Contains("INV12345678"));
        StringAssert.Contains(json, "***5678");
    }

    private static MpAccount CreateAccount()
    {
        var account = new MpAccount(new MpAccountDto
        {
            Id = 12,
            Name = "Test",
            AppId = "wx-app",
            AppSecret = "secret",
            Token = "token"
        });
        account.Id = 12;
        return account;
    }

    private sealed class FakeCommerceAccountProvider : IWeixinSemanticAccountProvider
    {
        public FakeCommerceAccountProvider(MpAccount account) => Account = account;
        public MpAccount Account { get; }
        public bool TokenEnsured { get; private set; }

        public Task<MpAccount> GetAsync(int accountId)
            => Task.FromResult(accountId == Account.Id ? Account : null);

        public Task EnsureAccessTokenAsync(MpAccount account)
        {
            TokenEnsured = true;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeCommerceClient : IWeixinMpCommerceClient
    {
        public int Calls { get; private set; }
        public string LastAppId { get; private set; }
        public bool ThrowOnQuery { get; set; }
        public MpCommerceResult Result { get; set; } = new(new { total_num = 0 });

        public Task<MpCommerceResult> QueryAsync(string appId, MpCommerceQuery query)
        {
            Calls++;
            LastAppId = appId;
            if (ThrowOnQuery)
            {
                throw new InvalidOperationException("secret-url?access_token=abc");
            }

            return Task.FromResult(Result);
        }
    }

    private sealed class FakeCommerceAuditSink : IWeixinSemanticAuditSink
    {
        public List<(int AccountId, bool Success, string ErrorCode)> Records { get; } = new();

        public Task RecordAsync(int accountId, PlatformType platformType, string operatorName,
            string action, bool success, string detail, string errorCode)
        {
            Records.Add((accountId, success, errorCode));
            return Task.CompletedTask;
        }
    }
}

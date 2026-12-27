using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Ncf.Core.Enums;
using Senparc.Weixin;
using Senparc.Weixin.Entities;
using Senparc.Weixin.MP.AdvancedAPIs.Semantic;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinSemanticServiceTests
    {
        [TestMethod]
        public async Task QueryUsesRegisteredAppIdMapsResultAndAuditsWithoutQueryText()
        {
            const string query = "北京明天天气怎么样";
            var api = new FakeSemanticApi
            {
                Response = new BaseSemanticResultJson
                {
                    errcode = (ReturnCode)0,
                    ret = "0",
                    query = query,
                    type = "weather"
                }
            };
            var accounts = new FakeSemanticAccountProvider(CreateAccount());
            var audit = new FakeSemanticAuditSink();
            var service = new WeixinSemanticService(accounts, api, audit);

            var result = await service.QueryAsync(
                12, query, " WEATHER ", null, null, 39.9f, 116.4f, "admin");

            Assert.IsTrue(result.Success);
            Assert.AreEqual("weather", result.Category);
            Assert.AreEqual("weather", result.ResultType);
            Assert.AreEqual("wx-app", api.LastAppId);
            Assert.AreEqual("weather", api.LastRequest.category);
            Assert.IsTrue(accounts.TokenEnsured);
            Assert.IsTrue(audit.Records.Single().Success);
            Assert.AreEqual("official-account.semantic.query", audit.Records.Single().Action);
            Assert.IsFalse(audit.Records.Single().Detail.Contains(query));
        }

        [TestMethod]
        public async Task SemanticFailureIsReturnedAndAuditedWithoutThrowing()
        {
            var api = new FakeSemanticApi
            {
                Response = new BaseSemanticResultJson
                {
                    errcode = (ReturnCode)0,
                    ret = "1",
                    query = "附近有什么好吃的",
                    type = "restaurant"
                }
            };
            var audit = new FakeSemanticAuditSink();
            var service = new WeixinSemanticService(
                new FakeSemanticAccountProvider(CreateAccount()), api, audit);

            var result = await service.QueryAsync(
                12, "附近有什么好吃的", "restaurant", null, null, null, null, "admin");

            Assert.IsFalse(result.Success);
            Assert.AreEqual("SEMANTIC_1", result.ErrorCode);
            Assert.IsFalse(audit.Records.Single().Success);
        }

        [TestMethod]
        public async Task ValidationRejectsUnsupportedCategoryAndRecordsFailure()
        {
            var audit = new FakeSemanticAuditSink();
            var service = new WeixinSemanticService(
                new FakeSemanticAccountProvider(CreateAccount()),
                new FakeSemanticApi(),
                audit);

            await Assert.ThrowsExceptionAsync<ArgumentException>(
                () => service.QueryAsync(
                    12, "查询", "unsupported", null, null, 0, 0, "admin"));

            Assert.IsFalse(audit.Records.Single().Success);
            Assert.AreEqual("ArgumentException", audit.Records.Single().ErrorCode);
        }

        [TestMethod]
        public void ValidationRejectsInvalidCoordinatesAndControlCharacters()
        {
            Assert.ThrowsException<ArgumentOutOfRangeException>(
                () => WeixinSemanticService.ValidateRequest(
                    "查询", "weather", null, null, 91, 0));
            Assert.ThrowsException<ArgumentException>(
                () => WeixinSemanticService.ValidateRequest(
                    "查询", "weather", "北京", null, 39.9f, 116.4f));
            Assert.ThrowsException<ArgumentException>(
                () => WeixinSemanticService.ValidateRequest(
                    "查\n询", "weather", null, null, null, null));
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

        private sealed class FakeSemanticAccountProvider : IWeixinSemanticAccountProvider
        {
            private readonly MpAccount _account;

            public FakeSemanticAccountProvider(MpAccount account)
            {
                _account = account;
            }

            public bool TokenEnsured { get; private set; }

            public Task<MpAccount> GetAsync(int accountId)
                => Task.FromResult(accountId == _account.Id ? _account : null);

            public Task EnsureAccessTokenAsync(MpAccount account)
            {
                TokenEnsured = true;
                return Task.CompletedTask;
            }
        }

        private sealed class FakeSemanticApi : IWeixinSemanticApiClient
        {
            public string LastAppId { get; private set; }
            public SemanticPostData LastRequest { get; private set; }
            public BaseSemanticResultJson Response { get; set; }
                = new() { errcode = (ReturnCode)0, ret = "0", type = "weather" };

            public Task<BaseSemanticResultJson> QueryAsync(
                string accessTokenOrAppId,
                SemanticPostData request,
                int timeOut)
            {
                LastAppId = accessTokenOrAppId;
                LastRequest = request;
                return Task.FromResult(Response);
            }
        }

        private sealed class FakeSemanticAuditSink : IWeixinSemanticAuditSink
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
    }
}

/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinMiniProgramAnalyticsServiceTests.cs
    File description: Fake DataCube, validation and audit tests.

    Created by: Senparc - 20261227

----------------------------------------------------------------*/

using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using Senparc.Weixin;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinMiniProgramAnalyticsServiceTests
    {
        [TestMethod]
        public void AnalyticsRequestRejectsInvalidAndOversizedRanges()
        {
            Assert.ThrowsException<ArgumentException>(() =>
                WeixinMiniProgramAnalyticsService.ValidateRequest(
                    "2026/12/01", "2026-12-02"));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
                WeixinMiniProgramAnalyticsService.ValidateRequest(
                    DateTime.UtcNow.ToString("yyyy-MM-dd"),
                    DateTime.UtcNow.ToString("yyyy-MM-dd")));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
                WeixinMiniProgramAnalyticsService.ValidateRequest(
                    "2026-12-01", DateTime.UtcNow.AddDays(1).ToString("yyyy-MM-dd")));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
                WeixinMiniProgramAnalyticsService.ValidateRequest(
                    "2026-12-01", "2026-12-02"));
        }

        [TestMethod]
        public async Task AnalyticsUsesAllDataCubeReadsAndAuditsSuccess()
        {
            var api = new FakeDataCubeApi();
            var audit = new FakeAnalyticsAuditSink();
            var service = new WeixinMiniProgramAnalyticsService(
                new FakeAccountProvider(),
                api,
                audit);

            var result = await service.GetAsync(
                7, " 2026-12-01 ", "2026-12-01", "operator");

            Assert.AreEqual(7, result.AccountId);
            Assert.AreEqual("wx-mini-app", result.AppId);
            Assert.AreEqual("2026-12-01", result.BeginDate);
            Assert.AreEqual("2026-12-01", result.EndDate);
            Assert.AreEqual("summary", result.DailySummary.Value<string>("kind"));
            Assert.AreEqual("trend", result.DailyVisitTrend.Value<string>("kind"));
            Assert.AreEqual("pages", result.VisitPage.Value<string>("kind"));
            Assert.AreEqual(3, api.Calls.Count);
            CollectionAssert.AreEqual(
                new[] { "access-token", "access-token", "access-token" },
                api.AccessTokens);
            Assert.IsTrue(audit.Records[0].Success);
            Assert.AreEqual("mini-program.datacube.analytics", audit.Records[0].Action);
            StringAssert.Contains(audit.Records[0].Detail, "begin:2026-12-01");
        }

        [TestMethod]
        public async Task DataCubeErrorIsNotReportedAsSuccess()
        {
            var api = new FakeDataCubeApi
            {
                DailyVisitResponse = new JObject
                {
                    ["errcode"] = 48001,
                    ["errmsg"] = "analytics unauthorized"
                }
            };
            var audit = new FakeAnalyticsAuditSink();
            var service = new WeixinMiniProgramAnalyticsService(
                new FakeAccountProvider(),
                api,
                audit);

            var exception = await Assert.ThrowsExceptionAsync<InvalidOperationException>(
                () => service.GetAsync(7, "2026-12-01", "2026-12-01", "operator"));

            StringAssert.Contains(exception.Message, "analytics unauthorized");
            Assert.IsFalse(audit.Records[0].Success);
            Assert.AreEqual("InvalidOperationException", audit.Records[0].ErrorCode);
        }

        private sealed class FakeAccountProvider : IWeixinMiniProgramAccountProvider
        {
            public Task<WeixinMiniProgramAccountContext> GetAsync(int accountId)
                => Task.FromResult(new WeixinMiniProgramAccountContext(
                    accountId, "Test Mini Program", "wx-mini-app", "access-token"));
        }

        private sealed class FakeDataCubeApi : IWeixinMiniProgramDataCubeApiClient
        {
            public List<string> Calls { get; } = new();
            public List<string> AccessTokens { get; } = new();
            public JObject DailyVisitResponse { get; set; } = Response("trend");

            public Task<JObject> GetDailySummaryAsync(
                string accessTokenOrAppId, string beginDate, string endDate, int timeOut)
                => Respond("summary", accessTokenOrAppId, beginDate, endDate);

            public Task<JObject> GetDailyVisitTrendAsync(
                string accessTokenOrAppId, string beginDate, string endDate, int timeOut)
                => Respond(DailyVisitResponse, "daily-visit", accessTokenOrAppId, beginDate, endDate);

            public Task<JObject> GetVisitPageAsync(
                string accessTokenOrAppId, string beginDate, string endDate, int timeOut)
                => Respond("pages", accessTokenOrAppId, beginDate, endDate);

            private Task<JObject> Respond(
                string kind, string accessTokenOrAppId, string beginDate, string endDate)
                => Respond(Response(kind), "daily-summary", accessTokenOrAppId, beginDate, endDate);

            private Task<JObject> Respond(
                JObject response,
                string operation,
                string accessTokenOrAppId,
                string beginDate,
                string endDate)
            {
                Calls.Add($"{operation}:{beginDate}:{endDate}");
                AccessTokens.Add(accessTokenOrAppId);
                return Task.FromResult(response);
            }

            private static JObject Response(string kind)
                => new() { ["errcode"] = 0, ["kind"] = kind };
        }

        private sealed class FakeAnalyticsAuditSink : IWeixinMiniProgramAnalyticsAuditSink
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
            string Action,
            bool Success,
            string Detail,
            string ErrorCode);
    }
}

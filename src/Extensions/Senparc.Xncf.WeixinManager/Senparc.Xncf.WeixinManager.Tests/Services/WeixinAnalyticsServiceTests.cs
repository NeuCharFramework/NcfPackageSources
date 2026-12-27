using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using Senparc.Ncf.Core.Enums;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinAnalyticsServiceTests
    {
        [TestMethod]
        public async Task RefreshStoresSdkPayloadWithRangeAndAuditsSuccess()
        {
            var account = CreateAccount();
            var end = DateTime.UtcNow.Date.AddDays(-1);
            var api = new FakeAnalyticsApi
            {
                Result = new WeixinGatewayResult(
                    true, """{"errcode":0,"list":[{"ref_date":"2026-12-26","new_user":3}]}""",
                    "0", null)
            };
            var snapshots = new FakeSnapshotStore();
            var audit = new FakeAuditSink();
            var service = new WeixinAnalyticsService(
                new FakeAccountProvider(account), api, snapshots, audit);

            var result = await service.RefreshAsync(
                account.Id, "user-summary", end.AddDays(-1), end, "operator");

            Assert.AreEqual("user-summary", result.MetricType);
            Assert.AreEqual(end, result.SnapshotDate);
            Assert.AreEqual("user-summary", api.MetricType);
            Assert.AreEqual(end.AddDays(-1).ToString("yyyy-MM-dd"), api.BeginDate);
            Assert.AreEqual(end.ToString("yyyy-MM-dd"), api.EndDate);
            var payload = JObject.Parse(result.DataJson);
            Assert.AreEqual(api.BeginDate, payload["beginDate"].Value<string>());
            Assert.AreEqual(3, payload["data"]["list"][0]["new_user"].Value<int>());
            Assert.AreEqual(1, audit.Records.Count);
            Assert.IsTrue(audit.Records[0].Success);
            Assert.AreEqual(WeixinAnalyticsService.AuditAction, audit.Records[0].Action);
        }

        [TestMethod]
        public async Task ProviderFailureDoesNotPersistSnapshotOrReportSuccess()
        {
            var end = DateTime.UtcNow.Date.AddDays(-1);
            var api = new FakeAnalyticsApi
            {
                Result = new WeixinGatewayResult(false, null, "48001", "api unauthorized")
            };
            var snapshots = new FakeSnapshotStore();
            var audit = new FakeAuditSink();
            var service = new WeixinAnalyticsService(
                new FakeAccountProvider(CreateAccount()), api, snapshots, audit);

            var exception = await Assert.ThrowsExceptionAsync<InvalidOperationException>(
                () => service.RefreshAsync(12, "interface-summary", end, end, "operator"));

            StringAssert.Contains(exception.Message, "48001");
            Assert.AreEqual(0, snapshots.Saved.Count);
            Assert.AreEqual(1, audit.Records.Count);
            Assert.IsFalse(audit.Records[0].Success);
            Assert.AreEqual("48001", audit.Records[0].ErrorCode);
        }

        [TestMethod]
        public void DailyTrendValidationRequiresYesterdayBoundedIsoDates()
        {
            var yesterday = DateTime.UtcNow.Date.AddDays(-1);
            var valid = WeixinAnalyticsService.ValidateDailyTrendRequest(
                yesterday.AddDays(-6).ToString("yyyy-MM-dd"),
                yesterday.ToString("yyyy-MM-dd"));

            Assert.AreEqual(7, (valid.EndDate - valid.BeginDate).Days + 1);
            Assert.ThrowsException<ArgumentException>(() =>
                WeixinAnalyticsService.ValidateDailyTrendRequest(
                    "2026/12/01", valid.EndText));
            Assert.ThrowsException<ArgumentException>(() =>
                WeixinAnalyticsService.ValidateDailyTrendRequest(
                    valid.EndText, valid.BeginText));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
                WeixinAnalyticsService.ValidateDailyTrendRequest(
                    yesterday.AddDays(-31).ToString("yyyy-MM-dd"),
                    yesterday.ToString("yyyy-MM-dd")));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
                WeixinAnalyticsService.ValidateDailyTrendRequest(
                    yesterday.ToString("yyyy-MM-dd"),
                    yesterday.AddDays(1).ToString("yyyy-MM-dd")));
        }

        [TestMethod]
        public async Task DailyTrendsCallInstalledDailyMetricsSaveSnapshotsAndAudit()
        {
            var yesterday = DateTime.UtcNow.Date.AddDays(-1);
            var api = new FakeAnalyticsApi();
            var snapshots = new FakeSnapshotStore();
            var audit = new FakeAuditSink();
            var service = new WeixinAnalyticsService(
                new FakeAccountProvider(CreateAccount()), api, snapshots, audit);

            var result = await service.QueryDailyTrendsAsync(
                12,
                yesterday.AddDays(-1).ToString("yyyy-MM-dd"),
                yesterday.ToString("yyyy-MM-dd"),
                "operator");

            Assert.AreEqual(2, result.Daily.Count);
            Assert.AreEqual(6, api.Calls.Count);
            CollectionAssert.AreEqual(
                new[]
                {
                    "user-summary", "article-summary", "upstream-message",
                    "user-summary", "article-summary", "upstream-message"
                },
                api.Calls.ConvertAll(z => z.MetricType));
            Assert.AreEqual(6, snapshots.Saved.Count);
            Assert.AreEqual("article-summary", snapshots.Saved[1].MetricType);
            Assert.AreEqual("analytics.daily-trends", audit.Records[0].Action);
            Assert.IsTrue(audit.Records[0].Success);
            Assert.AreEqual(2, result.Daily[0].UserSummary["list"][0]["new_user"].Value<int>());
        }

        [TestMethod]
        public async Task DailyTrendSdkErrorAuditsFailureAndDoesNotSavePartialSnapshots()
        {
            var yesterday = DateTime.UtcNow.Date.AddDays(-1);
            var api = new FakeAnalyticsApi
            {
                FailureMetric = "upstream-message"
            };
            var snapshots = new FakeSnapshotStore();
            var audit = new FakeAuditSink();
            var service = new WeixinAnalyticsService(
                new FakeAccountProvider(CreateAccount()), api, snapshots, audit);

            var exception = await Assert.ThrowsExceptionAsync<WeixinAnalyticsApiException>(
                () => service.QueryDailyTrendsAsync(
                    12,
                    yesterday.ToString("yyyy-MM-dd"),
                    yesterday.ToString("yyyy-MM-dd"),
                    "operator"));

            Assert.AreEqual("upstream-message", exception.MetricType);
            Assert.AreEqual("48001", exception.ErrorCode);
            Assert.AreEqual(0, snapshots.Saved.Count);
            Assert.IsFalse(audit.Records[0].Success);
            Assert.AreEqual("48001", audit.Records[0].ErrorCode);
        }

        [TestMethod]
        public void ValidateDateRangeHonorsSdkMaximumSpanAndYesterdayBoundary()
        {
            var metric = WeixinAnalyticsService.ResolveMetric("article-summary");
            var yesterday = DateTime.UtcNow.Date.AddDays(-1);

            Assert.ThrowsException<ArgumentException>(() =>
                WeixinAnalyticsService.ValidateDateRange(
                    metric, yesterday.AddDays(-1), yesterday));
            Assert.ThrowsException<ArgumentException>(() =>
                WeixinAnalyticsService.ValidateDateRange(
                    metric, yesterday, yesterday.AddDays(1)));
        }

        private static MpAccount CreateAccount()
        {
            var account = new MpAccount(new MpAccountDto
            {
                Id = 12,
                Name = "Analytics test",
                AppId = "wx-app",
                AppSecret = "secret",
                Token = "token"
            });
            account.Id = 12;
            return account;
        }

        private sealed class FakeAccountProvider : IWeixinAnalyticsAccountProvider
        {
            private readonly MpAccount _account;

            public FakeAccountProvider(MpAccount account)
            {
                _account = account;
            }

            public Task<MpAccount> GetAsync(int accountId)
                => Task.FromResult(accountId == _account.Id ? _account : null);
        }

        private sealed class FakeAnalyticsApi : IWeixinAnalyticsApiClient
        {
            public List<AnalyticsCall> Calls { get; } = new();
            public string FailureMetric { get; set; }
            public WeixinGatewayResult Result { get; set; }
            public string MetricType => Calls.Count == 0 ? null : Calls[Calls.Count - 1].MetricType;
            public string BeginDate => Calls.Count == 0 ? null : Calls[Calls.Count - 1].BeginDate;
            public string EndDate => Calls.Count == 0 ? null : Calls[Calls.Count - 1].EndDate;

            public Task<WeixinGatewayResult> GetAsync(
                MpAccount account, string metricType, string beginDate, string endDate)
            {
                Calls.Add(new AnalyticsCall(metricType, beginDate, endDate));
                if (Result != null)
                {
                    return Task.FromResult(Result);
                }

                if (metricType == FailureMetric)
                {
                    return Task.FromResult(new WeixinGatewayResult(
                        false, null, "48001", "api unauthorized"));
                }

                return Task.FromResult(new WeixinGatewayResult(
                    true,
                    $"{{\"errcode\":0,\"list\":[{{\"ref_date\":\"{beginDate}\",\"new_user\":2}}]}}",
                    "0",
                    null));
            }
        }

        private sealed record AnalyticsCall(
            string MetricType, string BeginDate, string EndDate);

        private sealed class FakeSnapshotStore : IWeixinAnalyticsSnapshotStore
        {
            public List<WeixinAnalyticsSnapshot> Saved { get; } = new();

            public Task<WeixinAnalyticsSnapshot> FindAsync(
                int accountId, DateTime snapshotDate, string metricType)
                => Task.FromResult<WeixinAnalyticsSnapshot>(null);

            public Task SaveAsync(WeixinAnalyticsSnapshot snapshot)
            {
                Saved.Add(snapshot);
                return Task.CompletedTask;
            }
        }

        private sealed class FakeAuditSink : IWeixinAnalyticsAuditSink
        {
            public List<AuditRecord> Records { get; } = new();

            public Task RecordAsync(int accountId, string operatorName, string action,
                bool success, string detail, string errorCode = null)
            {
                Records.Add(new AuditRecord(accountId, operatorName, action,
                    success, detail, errorCode));
                return Task.CompletedTask;
            }
        }

        private sealed record AuditRecord(
            int AccountId, string OperatorName, string Action, bool Success,
            string Detail, string ErrorCode);
    }
}

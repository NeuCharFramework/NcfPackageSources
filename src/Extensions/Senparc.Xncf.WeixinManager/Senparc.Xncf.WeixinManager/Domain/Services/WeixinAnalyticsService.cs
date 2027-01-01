/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinAnalyticsService.cs
    File description: Official-account analytics operator workflow.

    Created by: Senparc - 20261227

    Modified by: Senparc - 20261227
    Change description: v1.1.0-preview.9 Expand WeixinManager platform administration and operational workflows.

----------------------------------------------------------------*/

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Service;
using Senparc.Weixin;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    public interface IWeixinAnalyticsAccountProvider
    {
        Task<MpAccount> GetAsync(int accountId);
    }

    public interface IWeixinAnalyticsApiClient
    {
        Task<WeixinGatewayResult> GetAsync(
            MpAccount account, string metricType, string beginDate, string endDate);
    }

    public interface IWeixinAnalyticsSnapshotStore
    {
        Task<WeixinAnalyticsSnapshot> FindAsync(
            int accountId, DateTime snapshotDate, string metricType);

        Task SaveAsync(WeixinAnalyticsSnapshot snapshot);
    }

    public interface IWeixinAnalyticsAuditSink
    {
        Task RecordAsync(int accountId, string operatorName, string action,
            bool success, string detail, string errorCode = null);
    }

    public sealed class MpAccountAnalyticsAccountProvider : IWeixinAnalyticsAccountProvider
    {
        private readonly MpAccountService _accounts;

        public MpAccountAnalyticsAccountProvider(MpAccountService accounts)
        {
            _accounts = accounts ?? throw new ArgumentNullException(nameof(accounts));
        }

        public Task<MpAccount> GetAsync(int accountId)
            => _accounts.GetObjectAsync(z => z.Id == accountId);
    }

    public sealed class WeixinAnalyticsSnapshotStore : IWeixinAnalyticsSnapshotStore
    {
        private readonly ServiceBase<WeixinAnalyticsSnapshot> _snapshots;

        public WeixinAnalyticsSnapshotStore(ServiceBase<WeixinAnalyticsSnapshot> snapshots)
        {
            _snapshots = snapshots ?? throw new ArgumentNullException(nameof(snapshots));
        }

        public Task<WeixinAnalyticsSnapshot> FindAsync(
            int accountId, DateTime snapshotDate, string metricType)
            => _snapshots.GetObjectAsync(z =>
                z.MpAccountId == accountId
                && z.SnapshotDate == snapshotDate.Date
                && z.MetricType == metricType);

        public Task SaveAsync(WeixinAnalyticsSnapshot snapshot)
            => _snapshots.SaveObjectAsync(snapshot);
    }

    public sealed class WeixinAuditLogAnalyticsSink : IWeixinAnalyticsAuditSink
    {
        private readonly WeixinAuditLogService _audit;

        public WeixinAuditLogAnalyticsSink(WeixinAuditLogService audit)
        {
            _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        }

        public Task RecordAsync(int accountId, string operatorName, string action,
            bool success, string detail, string errorCode = null)
            => _audit.RecordAsync(accountId, PlatformType.MP, operatorName,
                action, success, detail, errorCode);
    }

    public sealed record WeixinAnalyticsMetricDefinition(
        string Key, string ApiName, int MaxDateSpan);

    public sealed record WeixinAnalyticsDateRange(
        DateTime BeginDate, DateTime EndDate, string BeginText, string EndText);

    public sealed record WeixinAnalyticsDailyTrend(
        string Date, JObject UserSummary, JObject ArticleSummary, JObject UpstreamMessage);

    public sealed record WeixinAnalyticsTrendResult(
        int AccountId, string AccountName, string AppId, string BeginDate,
        string EndDate, IReadOnlyList<WeixinAnalyticsDailyTrend> Daily,
        DateTimeOffset RetrievedAt);

    public sealed class WeixinAnalyticsService
    {
        public const string AuditAction = "analytics.refresh";
        public const string DailyTrendAuditAction = "analytics.daily-trends";
        public const int DailyTrendMaximumDays = 31;

        private static readonly string[] DailyTrendMetrics =
        {
            "user-summary",
            "article-summary",
            "upstream-message"
        };

        private static readonly IReadOnlyDictionary<string, WeixinAnalyticsMetricDefinition>
            MetricDefinitions = new Dictionary<string, WeixinAnalyticsMetricDefinition>(
                StringComparer.OrdinalIgnoreCase)
            {
                ["user-summary"] = new("user-summary", "getusersummary", 7),
                ["user-cumulate"] = new("user-cumulate", "getusercumulate", 7),
                ["article-summary"] = new("article-summary", "getarticlesummary", 1),
                ["article-total"] = new("article-total", "getarticletotal", 1),
                ["user-read"] = new("user-read", "getuserread", 3),
                ["user-share"] = new("user-share", "getusershare", 7),
                ["interface-summary"] = new("interface-summary", "getinterfacesummary", 30),
                ["upstream-message"] = new("upstream-message", "getupstreammsg", 7)
            };

        private readonly IWeixinAnalyticsAccountProvider _accounts;
        private readonly IWeixinAnalyticsApiClient _api;
        private readonly IWeixinAnalyticsSnapshotStore _snapshots;
        private readonly IWeixinAnalyticsAuditSink _audit;

        public WeixinAnalyticsService(
            IWeixinAnalyticsAccountProvider accounts,
            IWeixinAnalyticsApiClient api,
            IWeixinAnalyticsSnapshotStore snapshots,
            IWeixinAnalyticsAuditSink audit)
        {
            _accounts = accounts ?? throw new ArgumentNullException(nameof(accounts));
            _api = api ?? throw new ArgumentNullException(nameof(api));
            _snapshots = snapshots ?? throw new ArgumentNullException(nameof(snapshots));
            _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        }

        public static IReadOnlyList<WeixinAnalyticsMetricDefinition> GetSupportedMetrics()
            => MetricDefinitions.Values.ToList();

        public Task<WeixinAnalyticsTrendResult> GetDailyTrendsAsync(
            int accountId, string beginDate, string endDate, string operatorName = null)
            => QueryDailyTrendsAsync(accountId, beginDate, endDate, operatorName);

        public async Task<WeixinAnalyticsTrendResult> QueryDailyTrendsAsync(
            int accountId, string beginDate, string endDate, string operatorName = null)
        {
            var range = ValidateDailyTrendRequest(beginDate, endDate);
            var auditWritten = false;
            try
            {
                var account = await _accounts.GetAsync(accountId).ConfigureAwait(false);
                EnsureAccount(account);
                var daily = new List<WeixinAnalyticsDailyTrend>();
                for (var date = range.BeginDate; date <= range.EndDate; date = date.AddDays(1))
                {
                    var dateText = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                    var responses = await Task.WhenAll(
                        GetDailyMetricAsync(account, "user-summary", dateText),
                        GetDailyMetricAsync(account, "article-summary", dateText),
                        GetDailyMetricAsync(account, "upstream-message", dateText))
                        .ConfigureAwait(false);

                    var userSummary = ReadSuccessfulPayload(responses[0], "user-summary", dateText);
                    var articleSummary = ReadSuccessfulPayload(responses[1], "article-summary", dateText);
                    var upstreamMessage = ReadSuccessfulPayload(
                        responses[2], "upstream-message", dateText);

                    daily.Add(new WeixinAnalyticsDailyTrend(
                        dateText, userSummary, articleSummary, upstreamMessage));
                }

                foreach (var trend in daily)
                {
                    await SaveSnapshotAsync(accountId, trend.Date, "user-summary",
                        trend.UserSummary).ConfigureAwait(false);
                    await SaveSnapshotAsync(accountId, trend.Date, "article-summary",
                        trend.ArticleSummary).ConfigureAwait(false);
                    await SaveSnapshotAsync(accountId, trend.Date, "upstream-message",
                        trend.UpstreamMessage).ConfigureAwait(false);
                }

                auditWritten = await TryAuditAsync(
                    accountId,
                    operatorName,
                    true,
                    $"begin:{range.BeginText};end:{range.EndText};days:{daily.Count}",
                    null,
                    DailyTrendAuditAction).ConfigureAwait(false);

                return new WeixinAnalyticsTrendResult(
                    account.Id,
                    account.Name,
                    account.AppId,
                    range.BeginText,
                    range.EndText,
                    daily,
                    DateTimeOffset.UtcNow);
            }
            catch (Exception ex) when (!auditWritten)
            {
                await TryAuditAsync(
                    accountId,
                    operatorName,
                    false,
                    $"begin:{range.BeginText};end:{range.EndText};error:{ex.Message}",
                    ex is WeixinAnalyticsApiException apiException
                        ? apiException.ErrorCode
                        : ex.GetType().Name,
                    DailyTrendAuditAction).ConfigureAwait(false);
                throw;
            }
        }

        public async Task<WeixinAnalyticsSnapshot> RefreshAsync(
            int accountId, string metricType, DateTime beginDate, DateTime endDate,
            string operatorName = null)
        {
            var metric = ResolveMetric(metricType);
            var begin = beginDate.Date;
            var end = endDate.Date;
            ValidateDateRange(metric, begin, end);

            var auditWritten = false;
            try
            {
                var account = await _accounts.GetAsync(accountId).ConfigureAwait(false);
                EnsureAccount(account);

                var beginText = begin.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                var endText = end.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                var result = await _api.GetAsync(account, metric.Key, beginText, endText)
                    .ConfigureAwait(false);
                EnsureSuccess(result, metric.Key, beginText, useApiException: false);

                var dataJson = BuildSnapshotJson(metric.Key, beginText, endText, result.Value);
                var snapshot = await _snapshots.FindAsync(accountId, end, metric.Key)
                    .ConfigureAwait(false);
                if (snapshot == null)
                {
                    snapshot = new WeixinAnalyticsSnapshot(accountId, end, metric.Key, dataJson);
                }
                else
                {
                    snapshot.UpdateData(dataJson);
                }

                await _snapshots.SaveAsync(snapshot).ConfigureAwait(false);
                auditWritten = await TryAuditAsync(accountId, operatorName, true,
                    $"metric:{metric.Key};begin:{beginText};end:{endText}",
                    result.ErrorCode, AuditAction).ConfigureAwait(false);
                return snapshot;
            }
            catch (Exception ex) when (!auditWritten)
            {
                await TryAuditAsync(accountId, operatorName, false,
                    $"metric:{metric.Key};begin:{begin:yyyy-MM-dd};end:{end:yyyy-MM-dd};error:{ex.Message}",
                    GetErrorCode(ex),
                    AuditAction).ConfigureAwait(false);
                throw;
            }
        }

        public static IReadOnlyList<string> GetDailyTrendMetrics()
            => DailyTrendMetrics;

        public static WeixinAnalyticsMetricDefinition ResolveMetric(string metricType)
        {
            if (string.IsNullOrWhiteSpace(metricType)
                || !MetricDefinitions.TryGetValue(metricType.Trim(), out var metric))
            {
                throw new InvalidOperationException(
                    "请选择受支持的公众号数据分析指标。");
            }

            return metric;
        }

        public static WeixinAnalyticsDateRange ValidateDailyTrendRequest(
            string beginDate, string endDate)
        {
            if (!TryParseDate(beginDate, out var begin))
            {
                throw new ArgumentException(
                    "数据分析起始日期必须使用 yyyy-MM-dd 格式。", nameof(beginDate));
            }

            if (!TryParseDate(endDate, out var end))
            {
                throw new ArgumentException(
                    "数据分析结束日期必须使用 yyyy-MM-dd 格式。", nameof(endDate));
            }

            if (begin > end)
            {
                throw new ArgumentException(
                    "数据分析起始日期不能晚于结束日期。", nameof(beginDate));
            }

            var yesterday = DateTime.UtcNow.Date.AddDays(-1);
            if (end > yesterday)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(endDate), "微信数据分析结束日期只能选择昨天或更早日期。");
            }

            if ((end - begin).Days + 1 > DailyTrendMaximumDays)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(endDate),
                    $"每日趋势查询范围不能超过 {DailyTrendMaximumDays} 天。");
            }

            return new WeixinAnalyticsDateRange(
                begin,
                end,
                begin.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                end.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        }

        public static void ValidateDateRange(
            WeixinAnalyticsMetricDefinition metric, DateTime begin, DateTime end)
        {
            if (metric == null)
            {
                throw new ArgumentNullException(nameof(metric));
            }

            if (begin > end)
            {
                throw new ArgumentException("数据分析起始日期不能晚于结束日期。");
            }

            var yesterday = DateTime.UtcNow.Date.AddDays(-1);
            if (end > yesterday)
            {
                throw new ArgumentException("微信数据分析结束日期只能选择昨天或更早日期。");
            }

            if ((end - begin).TotalDays >= metric.MaxDateSpan)
            {
                throw new ArgumentException(
                    $"{metric.ApiName} 的日期跨度必须小于 {metric.MaxDateSpan} 天。");
            }
        }

        private async Task<WeixinGatewayResult> GetDailyMetricAsync(
            MpAccount account, string metricType, string dateText)
        {
            var response = await _api.GetAsync(
                account, metricType, dateText, dateText).ConfigureAwait(false);
            EnsureSuccess(response, metricType, dateText);
            return response;
        }

        private async Task SaveSnapshotAsync(
            int accountId, string dateText, string metricType, JObject data)
        {
            var snapshotDate = DateTime.ParseExact(
                dateText, "yyyy-MM-dd", CultureInfo.InvariantCulture);
            var dataJson = BuildSnapshotJson(
                metricType, dateText, dateText, data.ToString(Formatting.None));
            var snapshot = await _snapshots.FindAsync(
                accountId, snapshotDate, metricType).ConfigureAwait(false);
            if (snapshot == null)
            {
                snapshot = new WeixinAnalyticsSnapshot(
                    accountId, snapshotDate, metricType, dataJson);
            }
            else
            {
                snapshot.UpdateData(dataJson);
            }

            await _snapshots.SaveAsync(snapshot).ConfigureAwait(false);
        }

        private static JObject ReadSuccessfulPayload(
            WeixinGatewayResult result, string metricType, string dateText)
        {
            EnsureSuccess(result, metricType, dateText);
            try
            {
                return JObject.Parse(result.Value);
            }
            catch (JsonException ex)
            {
                throw new InvalidOperationException(
                    $"微信数据分析 {metricType} 在 {dateText} 返回了无效 JSON。", ex);
            }
        }

        private static void EnsureSuccess(
            WeixinGatewayResult result, string metricType, string dateText,
            bool useApiException = true)
        {
            if (result == null || !result.Success)
            {
                var errorCode = result?.ErrorCode ?? "-1";
                var message = result?.ErrorMessage ?? "微信数据分析接口未返回成功结果。";
                if (useApiException)
                {
                    throw new WeixinAnalyticsApiException(
                        metricType, dateText, errorCode, message);
                }

                var exception = new InvalidOperationException(
                    $"微信数据分析 {metricType}（{dateText}）刷新失败：{message}（错误代码：{errorCode}）。");
                exception.Data["WeixinErrorCode"] = errorCode;
                throw exception;
            }

            if (string.IsNullOrWhiteSpace(result.Value))
            {
                throw new WeixinAnalyticsApiException(
                    metricType, dateText, result.ErrorCode ?? "-1",
                    "微信数据分析接口返回了空数据。");
            }
        }

        private static string GetErrorCode(Exception exception)
            => exception is WeixinAnalyticsApiException apiException
                ? apiException.ErrorCode
                : exception.Data["WeixinErrorCode"]?.ToString()
                    ?? exception.GetType().Name;

        private static string BuildSnapshotJson(
            string metricType, string beginDate, string endDate, string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException("微信数据分析接口返回了空数据。");
            }

            var data = JToken.Parse(value);
            return new JObject
            {
                ["metricType"] = metricType,
                ["beginDate"] = beginDate,
                ["endDate"] = endDate,
                ["data"] = data
            }.ToString(Formatting.None);
        }

        private async Task<bool> TryAuditAsync(
            int accountId, string operatorName, bool success, string detail,
            string errorCode, string action)
        {
            await _audit.RecordAsync(accountId, operatorName, action,
                success, detail, errorCode).ConfigureAwait(false);
            return true;
        }

        private static bool TryParseDate(string value, out DateTime date)
            => DateTime.TryParseExact(
                value?.Trim(),
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out date);

        private static void EnsureAccount(MpAccount account)
        {
            if (account == null)
            {
                throw new InvalidOperationException("公众号配置不存在。");
            }

            if (!account.Enabled)
            {
                throw new InvalidOperationException("公众号已停用。");
            }
        }
    }

    public sealed class WeixinAnalyticsApiException : InvalidOperationException
    {
        public string MetricType { get; }
        public string Date { get; }
        public string ErrorCode { get; }

        public WeixinAnalyticsApiException(
            string metricType, string date, string errorCode, string message)
            : base($"微信数据分析 {metricType}（{date}）刷新失败：{message}（错误代码：{errorCode}）。")
        {
            MetricType = metricType;
            Date = date;
            ErrorCode = errorCode;
        }
    }
}

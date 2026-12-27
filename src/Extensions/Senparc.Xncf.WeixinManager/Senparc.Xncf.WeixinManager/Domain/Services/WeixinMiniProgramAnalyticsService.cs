/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinMiniProgramAnalyticsService.cs
    File description: Mini Program DataCube analytics workflow.

    Created by: Senparc - 20261227

    Modified by: Senparc - 20261227
    Change description: v1.1.0-preview.9 Expand WeixinManager platform administration and operational workflows.

----------------------------------------------------------------*/

using Newtonsoft.Json.Linq;
using Senparc.Weixin;
using Senparc.Weixin.WxOpen.AdvancedAPIs.DataCube;
using Senparc.Weixin.WxOpen.Containers;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using System;
using System.Globalization;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    /// <summary>Provides the enabled Mini Program account and its server-side access token.</summary>
    public interface IWeixinMiniProgramAccountProvider
    {
        Task<WeixinMiniProgramAccountContext> GetAsync(int accountId);
    }

    /// <summary>Adapts the protected platform-account configuration to analytics operations.</summary>
    public sealed class WeixinMiniProgramAccountProvider : IWeixinMiniProgramAccountProvider
    {
        private readonly WeixinPlatformAccountService _accounts;

        public WeixinMiniProgramAccountProvider(WeixinPlatformAccountService accounts)
        {
            _accounts = accounts ?? throw new ArgumentNullException(nameof(accounts));
        }

        public async Task<WeixinMiniProgramAccountContext> GetAsync(int accountId)
        {
            if (accountId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(accountId), "A Mini Program account is required.");
            }

            var account = await _accounts.GetObjectAsync(
                z => z.Id == accountId
                     && z.PlatformType == PlatformType.WxOpen
                     && z.Enabled).ConfigureAwait(false);
            if (account == null)
            {
                throw new InvalidOperationException("An enabled Mini Program account is required.");
            }

            var secret = _accounts.Unprotect(account.WxOpenAppSecretProtected);
            if (string.IsNullOrWhiteSpace(account.WxOpenAppId)
                || string.IsNullOrWhiteSpace(secret))
            {
                throw new InvalidOperationException(
                    "Configure the Mini Program AppId and AppSecret first.");
            }

            await AccessTokenContainer.RegisterAsync(account.WxOpenAppId, secret)
                .ConfigureAwait(false);
            var token = await AccessTokenContainer.GetAccessTokenResultAsync(
                account.WxOpenAppId, true).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(token?.access_token))
            {
                throw new InvalidOperationException("The Mini Program access token was empty.");
            }

            return new WeixinMiniProgramAccountContext(
                account.Id,
                account.Name,
                account.WxOpenAppId,
                token.access_token);
        }
    }

    /// <summary>Defines the DataCube calls used by the operator analytics page.</summary>
    public interface IWeixinMiniProgramDataCubeApiClient
    {
        Task<JObject> GetDailySummaryAsync(
            string accessTokenOrAppId, string beginDate, string endDate, int timeOut);

        Task<JObject> GetDailyVisitTrendAsync(
            string accessTokenOrAppId, string beginDate, string endDate, int timeOut);

        Task<JObject> GetVisitPageAsync(
            string accessTokenOrAppId, string beginDate, string endDate, int timeOut);
    }

    /// <summary>
    /// Calls only DataCube methods provided by the installed
    /// Senparc.Weixin.WxOpen SDK.
    /// </summary>
    public sealed class SenparcWeixinMiniProgramDataCubeApiClient
        : IWeixinMiniProgramDataCubeApiClient
    {
        public async Task<JObject> GetDailySummaryAsync(
            string accessTokenOrAppId, string beginDate, string endDate, int timeOut)
            => ToPayload(await DataCubeApi.GetWeAnalysisAppidDailySummaryTrendAsync(
                accessTokenOrAppId, beginDate, endDate, timeOut).ConfigureAwait(false));

        public async Task<JObject> GetDailyVisitTrendAsync(
            string accessTokenOrAppId, string beginDate, string endDate, int timeOut)
            => ToPayload(await DataCubeApi.GetWeAnalysisAppidDailyVisitTrendAsync(
                accessTokenOrAppId, beginDate, endDate, timeOut).ConfigureAwait(false));

        public async Task<JObject> GetVisitPageAsync(
            string accessTokenOrAppId, string beginDate, string endDate, int timeOut)
            => ToPayload(await DataCubeApi.GetWeAnalysisAppidVisitPageAsync(
                accessTokenOrAppId, beginDate, endDate, timeOut).ConfigureAwait(false));

        private static JObject ToPayload(object result)
        {
            if (result == null)
            {
                throw new InvalidOperationException("The Mini Program DataCube API returned no response.");
            }

            return JObject.Parse(
                Newtonsoft.Json.JsonConvert.SerializeObject(result));
        }
    }

    /// <summary>Allows analytics tests to observe audit behavior without a database.</summary>
    public interface IWeixinMiniProgramAnalyticsAuditSink
    {
        Task RecordAsync(
            int accountId,
            PlatformType platformType,
            string operatorName,
            string action,
            bool success,
            string detail,
            string errorCode);
    }

    /// <summary>Persists Mini Program analytics operations in the shared audit log.</summary>
    public sealed class WeixinMiniProgramAnalyticsAuditLogSink
        : IWeixinMiniProgramAnalyticsAuditSink
    {
        private readonly WeixinAuditLogService _audit;

        public WeixinMiniProgramAnalyticsAuditLogSink(WeixinAuditLogService audit)
        {
            _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        }

        public Task RecordAsync(
            int accountId,
            PlatformType platformType,
            string operatorName,
            string action,
            bool success,
            string detail,
            string errorCode)
            => _audit.RecordAsync(
                accountId, platformType, operatorName, action, success, detail, errorCode);
    }

    public sealed record WeixinMiniProgramAccountContext(
        int AccountId,
        string AccountName,
        string AppId,
        string AccessToken);

    public sealed record WeixinMiniProgramAnalyticsRequest(
        string BeginDate,
        string EndDate);

    public sealed record WeixinMiniProgramAnalytics(
        int AccountId,
        string AccountName,
        string AppId,
        string BeginDate,
        string EndDate,
        JObject DailySummary,
        JObject DailyVisitTrend,
        JObject VisitPage,
        DateTimeOffset RetrievedAt);

    /// <summary>
    /// Reads real Mini Program DataCube analytics and records every remote
    /// operation without persisting a second copy of WeChat's metrics.
    /// </summary>
    public sealed class WeixinMiniProgramAnalyticsService
    {
        public const int DefaultTimeout = 15_000;
        public const int MaximumRangeDays = 1;
        public const string AnalyticsAction = "mini-program.datacube.analytics";

        private readonly IWeixinMiniProgramAccountProvider _accounts;
        private readonly IWeixinMiniProgramDataCubeApiClient _api;
        private readonly IWeixinMiniProgramAnalyticsAuditSink _audit;

        public WeixinMiniProgramAnalyticsService(
            IWeixinMiniProgramAccountProvider accounts,
            IWeixinMiniProgramDataCubeApiClient api,
            IWeixinMiniProgramAnalyticsAuditSink audit)
        {
            _accounts = accounts ?? throw new ArgumentNullException(nameof(accounts));
            _api = api ?? throw new ArgumentNullException(nameof(api));
            _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        }

        public async Task<WeixinMiniProgramAnalytics> GetAsync(
            int accountId,
            string beginDate,
            string endDate,
            string operatorName)
        {
            var request = ValidateRequest(beginDate, endDate);
            var account = await _accounts.GetAsync(accountId).ConfigureAwait(false);

            try
            {
                var responses = await Task.WhenAll(
                    _api.GetDailySummaryAsync(
                        account.AccessToken,
                        request.BeginDate,
                        request.EndDate,
                        DefaultTimeout),
                    _api.GetDailyVisitTrendAsync(
                        account.AccessToken,
                        request.BeginDate,
                        request.EndDate,
                        DefaultTimeout),
                    _api.GetVisitPageAsync(
                        account.AccessToken,
                        request.BeginDate,
                        request.EndDate,
                        DefaultTimeout)).ConfigureAwait(false);

                foreach (var response in responses)
                {
                    EnsureSuccess(response);
                }

                var result = new WeixinMiniProgramAnalytics(
                    account.AccountId,
                    account.AccountName,
                    account.AppId,
                    request.BeginDate,
                    request.EndDate,
                    responses[0],
                    responses[1],
                    responses[2],
                    DateTimeOffset.UtcNow);

                await _audit.RecordAsync(
                    account.AccountId,
                    PlatformType.WxOpen,
                    operatorName,
                    AnalyticsAction,
                    true,
                    $"begin:{request.BeginDate};end:{request.EndDate}",
                    null).ConfigureAwait(false);
                return result;
            }
            catch (Exception ex)
            {
                await _audit.RecordAsync(
                    account.AccountId,
                    PlatformType.WxOpen,
                    operatorName,
                    AnalyticsAction,
                    false,
                    $"begin:{request.BeginDate};end:{request.EndDate}",
                    ex.GetBaseException().GetType().Name).ConfigureAwait(false);
                throw;
            }
        }

        public static WeixinMiniProgramAnalyticsRequest ValidateRequest(
            string beginDate,
            string endDate)
        {
            if (!TryParseDate(beginDate, out var begin))
            {
                throw new ArgumentException(
                    "The analytics start date must use yyyy-MM-dd.", nameof(beginDate));
            }
            if (!TryParseDate(endDate, out var end))
            {
                throw new ArgumentException(
                    "The analytics end date must use yyyy-MM-dd.", nameof(endDate));
            }
            if (begin > end)
            {
                throw new ArgumentException(
                    "The analytics start date cannot be after the end date.", nameof(beginDate));
            }
            if (end >= DateTime.UtcNow.Date)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(endDate), "Analytics are available only for yesterday or an earlier date.");
            }
            if ((end - begin).Days + 1 > MaximumRangeDays)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(endDate),
                    "The selected DataCube daily metric accepts exactly one date.");
            }

            return new WeixinMiniProgramAnalyticsRequest(
                begin.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                end.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        }

        private static bool TryParseDate(string value, out DateTime date)
            => DateTime.TryParseExact(
                value?.Trim(),
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out date);

        private static void EnsureSuccess(JObject payload)
        {
            if (payload == null)
            {
                throw new InvalidOperationException("The Mini Program DataCube API returned no response.");
            }

            var errorCode = payload["errcode"]?.Value<int?>();
            if (!errorCode.HasValue)
            {
                throw new InvalidOperationException(
                    "The Mini Program DataCube API response did not contain errcode.");
            }
            if (errorCode.Value != 0)
            {
                throw new InvalidOperationException(
                    payload.Value<string>("errmsg")
                    ?? $"The Mini Program DataCube API returned error {errorCode.Value}.");
            }
        }
    }
}

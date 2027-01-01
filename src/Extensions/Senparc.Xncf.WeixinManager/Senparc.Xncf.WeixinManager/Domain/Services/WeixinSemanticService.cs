/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinSemanticService.cs
    File description: Read-only official-account semantic query workflow.

    Created by: Senparc - 20261227

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Enums;
using Senparc.Weixin;
using Senparc.Weixin.MP.AdvancedAPIs;
using Senparc.Weixin.MP.AdvancedAPIs.Semantic;
using Senparc.Weixin.MP.Containers;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    /// <summary>Provides the configured official account and its SDK access token.</summary>
    public interface IWeixinSemanticAccountProvider
    {
        Task<MpAccount> GetAsync(int accountId);

        Task EnsureAccessTokenAsync(MpAccount account);
    }

    /// <summary>Adapts the protected MP account credentials to semantic queries.</summary>
    public sealed class MpAccountSemanticAccountProvider : IWeixinSemanticAccountProvider
    {
        private readonly MpAccountService _accounts;

        public MpAccountSemanticAccountProvider(MpAccountService accounts)
        {
            _accounts = accounts ?? throw new ArgumentNullException(nameof(accounts));
        }

        public Task<MpAccount> GetAsync(int accountId)
            => _accounts.GetObjectAsync(account => account.Id == accountId);

        public async Task EnsureAccessTokenAsync(MpAccount account)
        {
            if (account == null)
            {
                throw new InvalidOperationException("公众号配置不存在。");
            }

            if (!await AccessTokenContainer.CheckRegisteredAsync(account.AppId).ConfigureAwait(false))
            {
                await _accounts.RegisterAccessTokenAsync(account).ConfigureAwait(false);
            }
        }
    }

    /// <summary>Defines the installed Senparc.Weixin.MP SemanticApi surface.</summary>
    public interface IWeixinSemanticApiClient
    {
        Task<BaseSemanticResultJson> QueryAsync(
            string accessTokenOrAppId,
            SemanticPostData request,
            int timeOut);
    }

    /// <summary>Calls SemanticApi without exposing SDK response objects to the UI.</summary>
    public sealed class SenparcWeixinSemanticApiClient : IWeixinSemanticApiClient
    {
        public Task<BaseSemanticResultJson> QueryAsync(
            string accessTokenOrAppId,
            SemanticPostData request,
            int timeOut)
            => SemanticApi.SemanticSendAsync<BaseSemanticResultJson>(
                accessTokenOrAppId, request, timeOut);
    }

    /// <summary>Allows semantic operations to persist account-scoped audit records.</summary>
    public interface IWeixinSemanticAuditSink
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

    /// <summary>Persists semantic query audit records in the shared audit table.</summary>
    public sealed class WeixinSemanticAuditLogSink : IWeixinSemanticAuditSink
    {
        private readonly WeixinAuditLogService _audit;

        public WeixinSemanticAuditLogSink(WeixinAuditLogService audit)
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

    /// <summary>Represents a sanitized SemanticApi response.</summary>
    public sealed record WeixinSemanticQueryResult(
        bool Success,
        string Query,
        string Category,
        string ResultType,
        string SemanticCode,
        string ErrorCode,
        string ErrorMessage);

    /// <summary>
    /// Provides a read-only, validated official-account semantic query workflow.
    /// Query text is sent to WeChat but is never written to the audit log.
    /// </summary>
    public sealed class WeixinSemanticService
    {
        public const int DefaultTimeout = 120000;
        public const int MaximumQueryLength = 200;
        public const int MaximumCategoryLength = 32;
        public const int MaximumLocationLength = 64;

        private static readonly HashSet<string> SupportedCategories =
            new(StringComparer.OrdinalIgnoreCase)
            {
                "app",
                "baike",
                "cookbook",
                "coupon",
                "datetime",
                "flight",
                "hotel",
                "instruction",
                "map",
                "movie",
                "music",
                "nearby",
                "news",
                "novel",
                "restaurant",
                "search",
                "stock",
                "telephone",
                "train",
                "travel",
                "tv",
                "video",
                "weather",
                "website"
            };

        private readonly IWeixinSemanticAccountProvider _accounts;
        private readonly IWeixinSemanticApiClient _api;
        private readonly IWeixinSemanticAuditSink _audit;

        public WeixinSemanticService(
            IWeixinSemanticAccountProvider accounts,
            IWeixinSemanticApiClient api,
            IWeixinSemanticAuditSink audit)
        {
            _accounts = accounts ?? throw new ArgumentNullException(nameof(accounts));
            _api = api ?? throw new ArgumentNullException(nameof(api));
            _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        }

        public async Task<WeixinSemanticQueryResult> QueryAsync(
            int accountId,
            string query,
            string category,
            string city,
            string region,
            float? latitude,
            float? longitude,
            string operatorName)
        {
            const string action = "official-account.semantic.query";
            SemanticPostData request;
            try
            {
                request = ValidateRequest(
                    query, category, city, region, latitude, longitude);
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(accountId, operatorName, action, ex)
                    .ConfigureAwait(false);
                throw;
            }

            MpAccount account;
            try
            {
                account = await GetOperationalAccountAsync(accountId).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(accountId, operatorName, action, ex)
                    .ConfigureAwait(false);
                throw;
            }

            try
            {
                var response = await _api.QueryAsync(
                        account.AppId, request, DefaultTimeout)
                    .ConfigureAwait(false);
                var result = ToResult(response, request);
                await RecordAsync(
                        account,
                        operatorName,
                        action,
                        result.Success,
                        $"category:{request.category};query_length:{request.query.Length};"
                            + $"result_type:{result.ResultType}",
                        result.ErrorCode)
                    .ConfigureAwait(false);
                return result;
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(account, operatorName, action, ex)
                    .ConfigureAwait(false);
                throw;
            }
        }

        public static SemanticPostData ValidateRequest(
            string query,
            string category,
            string city,
            string region,
            float? latitude,
            float? longitude)
        {
            query = NormalizeRequired(query, MaximumQueryLength, nameof(query));
            category = NormalizeCategory(category);
            city = NormalizeOptional(city, MaximumLocationLength, nameof(city));
            region = NormalizeOptional(region, MaximumLocationLength, nameof(region));

            if (region != null && city == null)
            {
                throw new ArgumentException(
                    "区域名称必须与城市名称一起传入。", nameof(region));
            }
            if (latitude.HasValue != longitude.HasValue)
            {
                throw new ArgumentException(
                    "纬度和经度必须同时传入。", nameof(latitude));
            }

            var hasCoordinates = latitude.HasValue && longitude.HasValue;
            if (hasCoordinates && (city != null || region != null))
            {
                throw new ArgumentException(
                    "城市/区域与经纬度只能选择一种位置输入方式。", nameof(city));
            }
            if (hasCoordinates
                && (float.IsNaN(latitude.Value) || float.IsInfinity(latitude.Value)
                    || latitude < -90 || latitude > 90))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(latitude), "纬度必须在 -90 到 90 之间。");
            }
            if (hasCoordinates
                && (float.IsNaN(longitude.Value) || float.IsInfinity(longitude.Value)
                    || longitude < -180 || longitude > 180))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(longitude), "经度必须在 -180 到 180 之间。");
            }

            return new SemanticPostData
            {
                query = query,
                category = category,
                city = city,
                region = region,
                latitude = latitude ?? 0,
                longitude = longitude ?? 0
            };
        }

        public static string NormalizeCategory(string category)
        {
            category = NormalizeRequired(category, MaximumCategoryLength, nameof(category))
                .ToLowerInvariant();
            if (!SupportedCategories.Contains(category))
            {
                throw new ArgumentException(
                    "语义类别不受支持，请选择微信 SemanticApi 支持的类别。",
                    nameof(category));
            }

            return category;
        }

        private async Task<MpAccount> GetOperationalAccountAsync(int accountId)
        {
            if (accountId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(accountId), "公众号配置必须有效。");
            }

            var account = await _accounts.GetAsync(accountId).ConfigureAwait(false);
            if (account == null)
            {
                throw new InvalidOperationException("公众号配置不存在。");
            }
            if (!account.Enabled)
            {
                throw new InvalidOperationException("公众号已停用。");
            }
            if (string.IsNullOrWhiteSpace(account.AppId))
            {
                throw new InvalidOperationException("公众号 AppId 未配置。");
            }

            await _accounts.EnsureAccessTokenAsync(account).ConfigureAwait(false);
            return account;
        }

        private async Task RecordAsync(
            MpAccount account,
            string operatorName,
            string action,
            bool success,
            string detail,
            string errorCode)
            => await _audit.RecordAsync(
                    account.Id,
                    PlatformType.MP,
                    operatorName,
                    action,
                    success,
                    detail,
                    errorCode)
                .ConfigureAwait(false);

        private Task RecordFailureAsync(
            int accountId,
            string operatorName,
            string action,
            Exception exception)
            => _audit.RecordAsync(
                accountId,
                PlatformType.MP,
                operatorName,
                action,
                false,
                $"exception:{exception.GetType().Name}",
                exception.GetType().Name);

        private Task RecordFailureAsync(
            MpAccount account,
            string operatorName,
            string action,
            Exception exception)
            => RecordAsync(
                account,
                operatorName,
                action,
                false,
                $"exception:{exception.GetType().Name}",
                exception.GetType().Name);

        private static WeixinSemanticQueryResult ToResult(
            BaseSemanticResultJson response,
            SemanticPostData request)
        {
            if (response == null)
            {
                return new WeixinSemanticQueryResult(
                    false,
                    request.query,
                    request.category,
                    null,
                    null,
                    "SEMANTIC_API_EMPTY_RESPONSE",
                    "微信语义接口未返回结果。");
            }

            var apiSuccess = response.ErrorCodeValue == 0;
            var semanticSuccess = apiSuccess
                && (string.IsNullOrWhiteSpace(response.ret)
                    || string.Equals(response.ret, "0", StringComparison.OrdinalIgnoreCase));
            var errorCode = semanticSuccess
                ? null
                : apiSuccess
                    ? $"SEMANTIC_{response.ret ?? "UNKNOWN"}"
                    : response.ErrorCodeValue.ToString();
            var errorMessage = semanticSuccess
                ? null
                : apiSuccess
                    ? "微信语义接口未能理解此查询。"
                    : response.errmsg ?? "微信语义接口调用失败。";

            return new WeixinSemanticQueryResult(
                semanticSuccess,
                request.query,
                request.category,
                response.type,
                response.ret,
                errorCode,
                errorMessage);
        }

        private static string NormalizeRequired(string value, int maximumLength, string parameterName)
        {
            value = value?.Trim();
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("参数不能为空。", parameterName);
            }
            if (value.Length > maximumLength)
            {
                throw new ArgumentOutOfRangeException(
                    parameterName, $"参数长度不能超过 {maximumLength} 个字符。");
            }
            if (value.Any(char.IsControl))
            {
                throw new ArgumentException("参数不能包含控制字符。", parameterName);
            }

            return value;
        }

        private static string NormalizeOptional(string value, int maximumLength, string parameterName)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            return NormalizeRequired(value, maximumLength, parameterName);
        }
    }
}

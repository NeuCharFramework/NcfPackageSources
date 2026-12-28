/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinMiniProgramService.cs
    File description: Operator-facing Mini Program diagnostics workflows.

    Created by: Senparc - 20261226

    Modified by: Senparc - 20261227
    Change description: Add real subscription template and message workflows.

    Modified by: Senparc - 20261227
    Change description: Add protected-credential URL Link, URL Scheme, and Short Link workflows.

----------------------------------------------------------------*/

using Newtonsoft.Json.Linq;
using Senparc.Weixin;
using Senparc.Weixin.Entities.TemplateMessage;
using Senparc.Weixin.WxOpen.AdvancedAPIs;
using Senparc.Weixin.WxOpen.AdvancedAPIs.Operation;
using Senparc.Weixin.Open.WxaAPIs.NewTmpl;
using Senparc.Weixin.WxOpen.AdvancedAPIs.UrlScheme;
using Senparc.Weixin.WxOpen.AdvancedAPIs.WxApp;
using Senparc.Weixin.WxOpen.Containers;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    public sealed class WeixinMiniProgramService
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinAuditLogService _audit;

        public WeixinMiniProgramService(
            WeixinPlatformAccountService accounts,
            WeixinAuditLogService audit)
        {
            _accounts = accounts;
            _audit = audit;
        }

        public async Task<WeixinMiniProgramDiagnostics> GetDiagnosticsAsync(
            int accountId, string operatorName)
        {
            var account = await _accounts.GetObjectAsync(
                z => z.Id == accountId && z.PlatformType == PlatformType.WxOpen)
                .ConfigureAwait(false);
            if (account == null)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "MiniProgram.NoConfig", "No Mini Program configuration was found."));
            }
            if (!account.Enabled)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "MiniProgram.Disabled", "The Mini Program configuration is disabled."));
            }

            var secret = _accounts.Unprotect(account.WxOpenAppSecretProtected);
            if (string.IsNullOrWhiteSpace(account.WxOpenAppId) || string.IsNullOrWhiteSpace(secret))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "MiniProgram.ConnectionRequired", "Configure the Mini Program AppId and secret first."));
            }

            try
            {
                await AccessTokenContainer.RegisterAsync(account.WxOpenAppId, secret)
                    .ConfigureAwait(false);
                var token = await AccessTokenContainer.GetAccessTokenResultAsync(
                    account.WxOpenAppId, true).ConfigureAwait(false);
                if (string.IsNullOrWhiteSpace(token?.access_token))
                {
                    throw new InvalidOperationException("Mini Program access token was not returned.");
                }

                var versionResult = await OperationApi.GetVersionListAsync(account.WxOpenAppId)
                    .ConfigureAwait(false);
                var domainResult = await OperationApi.GetDomainInfoAsync(account.WxOpenAppId)
                    .ConfigureAwait(false);
                var versionJson = JObject.Parse(Newtonsoft.Json.JsonConvert.SerializeObject(versionResult));
                var domainJson = JObject.Parse(Newtonsoft.Json.JsonConvert.SerializeObject(domainResult));
                EnsureSuccess(versionJson);
                EnsureSuccess(domainJson);

                await _audit.RecordAsync(
                    account.Id,
                    PlatformType.WxOpen,
                    operatorName,
                    "mini-program.diagnostics",
                    true,
                    $"appid:{account.WxOpenAppId}").ConfigureAwait(false);
                return new WeixinMiniProgramDiagnostics(
                    account.Id,
                    account.Name,
                    account.WxOpenAppId,
                    versionJson,
                    domainJson,
                    DateTimeOffset.UtcNow);
            }
            catch (Exception ex)
            {
                await _audit.RecordAsync(
                    account.Id,
                    PlatformType.WxOpen,
                    operatorName,
                    "mini-program.diagnostics",
                    false,
                    ex.Message).ConfigureAwait(false);
                throw;
            }
        }

        /// <summary>
        /// Reads both the public Mini Program template library and the templates
        /// already installed for the selected account.
        /// </summary>
        public async Task<JObject> GetSubscriptionTemplatesAsync(
            int accountId, int offset, int count, string operatorName, bool library = false)
        {
            ValidatePage(offset, count);
            var account = await GetMiniProgramAccountAsync(accountId).ConfigureAwait(false);
            const string action = "mini-program.subscription-templates";

            try
            {
                var accessToken = await GetAccessTokenAsync(account).ConfigureAwait(false);
                JObject templates;
                if (library)
                {
                    var categories = await NewTmplApi.GetCategoryAsync(accessToken, DefaultTimeoutMilliseconds);
                    EnsureStrictSuccess(ToPayload(categories), "Unable to load Mini Program categories.");
                    if (categories.data == null || categories.data.Count == 0)
                        throw new InvalidOperationException(WeixinManagerResource.Get("MiniProgram.NoCategory", "Configure the Mini Program service category first."));
                    templates = ToPayload(await NewTmplApi.GetPubTemplateTitlesAsync(accessToken,
                        string.Join(",", categories.data.Select(x => x.id)), offset, count, DefaultTimeoutMilliseconds));
                }
                else
                {
                    templates = ToPayload(await NewTmplApi.GetTemplateListAsync(accessToken, DefaultTimeoutMilliseconds));
                }
                EnsureStrictSuccess(templates, "The Mini Program template list request failed.");

                await _audit.RecordAsync(
                    account.Id,
                    PlatformType.WxOpen,
                    operatorName,
                    action,
                    true,
                    $"offset:{offset};count:{count}").ConfigureAwait(false);

                return new JObject
                {
                    ["items"] = templates["data"] ?? new JArray(),
                    ["total"] = templates.Value<int?>("count") ?? (templates["data"] as JArray)?.Count ?? 0
                };
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(account, operatorName, action, ex).ConfigureAwait(false);
                throw;
            }
        }

        /// <summary>
        /// Sends exactly one template-based subscription message using the
        /// installed Senparc.Weixin.WxOpen SDK. The template must already exist
        /// in the account's template list and the SDK response must be successful.
        /// </summary>
        public async Task<JObject> GetSubscriptionKeywordsAsync(int accountId, int tid)
        {
            if (tid <= 0) throw new ArgumentOutOfRangeException(nameof(tid));
            var account = await GetMiniProgramAccountAsync(accountId);
            var token = await GetAccessTokenAsync(account);
            var result = ToPayload(await NewTmplApi.GetPubTemplateKeyWordsByIdAsync(token, tid.ToString(), DefaultTimeoutMilliseconds));
            EnsureStrictSuccess(result, "Unable to load subscription keywords.");
            return result;
        }

        public async Task<string> InstallSubscriptionAsync(int accountId, int tid, int[] keywords, string operatorName)
        {
            if (tid <= 0 || keywords == null || keywords.Length is < 1 or > 5 ||
                keywords.Any(x => x <= 0) || keywords.Distinct().Count() != keywords.Length)
                throw new ArgumentException(WeixinManagerResource.Get("MiniProgram.ChooseKeywords", "Select one to five distinct fields."));
            var account = await GetMiniProgramAccountAsync(accountId);
            const string action = "mini-program.subscription-install";
            try
            {
                var token = await GetAccessTokenAsync(account);
                var result = await NewTmplApi.AddTemplateAsync(token, tid.ToString(), keywords, "", DefaultTimeoutMilliseconds);
                EnsureStrictSuccess(ToPayload(result), "Unable to install the subscription template.");
                if (string.IsNullOrWhiteSpace(result.priTmplId))
                    throw new InvalidOperationException(WeixinManagerResource.Get("MiniProgram.SubscriptionFailed", "Template ID missing."));
                await _audit.RecordAsync(accountId, PlatformType.WxOpen, operatorName, action, true, $"tid:{tid}");
                return result.priTmplId;
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(account, operatorName, action, ex);
                throw;
            }
        }

        public async Task<JObject> SendSubscriptionMessageAsync(
            int accountId,
            string openId,
            string templateId,
            string page,
            string dataJson,
            string operatorName)
        {
            var account = await GetMiniProgramAccountAsync(accountId).ConfigureAwait(false);
            const string action = "mini-program.subscription-send";

            try
            {
                var normalized = ValidateSubscriptionMessage(
                    openId, templateId, page, dataJson);
                var accessToken = await GetAccessTokenAsync(account).ConfigureAwait(false);

                await EnsureTemplateInstalledAsync(
                    accessToken, normalized.TemplateId).ConfigureAwait(false);

                var result = ToPayload(await MessageApi.SendSubscribeAsync(
                    accessToken,
                    normalized.OpenId,
                    normalized.TemplateId,
                    ToTemplateMessageData(normalized.Data),
                    normalized.Page,
                    "formal",
                    "zh_CN",
                    DefaultTimeoutMilliseconds).ConfigureAwait(false));
                EnsureStrictSuccess(result, "The Mini Program subscription message was not accepted.");

                await _audit.RecordAsync(
                    account.Id,
                    PlatformType.WxOpen,
                    operatorName,
                    action,
                    true,
                    $"template:{normalized.TemplateId}").ConfigureAwait(false);
                return result;
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(account, operatorName, action, ex).ConfigureAwait(false);
                throw;
            }
        }

        /// <summary>
        /// Generates a real Mini Program URL Link, URL Scheme, or Short Link
        /// through the installed Senparc.Weixin.WxOpen SDK.
        /// </summary>
        public async Task<JObject> GenerateLinkAsync(
            int accountId,
            string linkType,
            string path,
            string query,
            string title,
            string environmentVersion,
            bool isPermanent,
            DateTimeOffset? expiresAtUtc,
            string operatorName)
        {
            var account = await GetMiniProgramAccountAsync(accountId).ConfigureAwait(false);
            const string action = "mini-program.link-generate";

            try
            {
                var request = ValidateLinkRequest(
                    linkType,
                    path,
                    query,
                    title,
                    environmentVersion,
                    isPermanent,
                    expiresAtUtc);
                var accessToken = await GetAccessTokenAsync(account).ConfigureAwait(false);

                JObject response;
                string link;
                switch (request.LinkType)
                {
                    case WeixinMiniProgramLinkType.UrlLink:
                        response = ToPayload(await UrlLinkApi.GenerateAsync(
                            accessToken,
                            request.Path,
                            request.Query,
                            request.EnvironmentVersion,
                            !request.IsPermanent,
                            request.IsPermanent ? (int?)null : 1,
                            request.ExpiresAtUtc?.ToUnixTimeSeconds(),
                            null,
                            null,
                            null,
                            DefaultTimeoutMilliseconds).ConfigureAwait(false));
                        link = response.Value<string>("url_link");
                        break;
                    case WeixinMiniProgramLinkType.Scheme:
                        response = ToPayload(await UrlSchemeApi.GenerateSchemeAsync(
                            accessToken,
                            new GenerateSchemeJumpWxa(
                                request.Path,
                                request.Query,
                                request.EnvironmentVersion),
                            !request.IsPermanent,
                            request.ExpiresAtUtc?.UtcDateTime,
                            DefaultTimeoutMilliseconds).ConfigureAwait(false));
                        link = response.Value<string>("openlink");
                        break;
                    case WeixinMiniProgramLinkType.ShortLink:
                        var pageUrl = request.Path
                            + (string.IsNullOrWhiteSpace(request.Query)
                                ? string.Empty
                                : "?" + request.Query);
                        response = ToPayload(await ShortLinkApi.GenerateAsync(
                            accessToken,
                            pageUrl,
                            request.Title,
                            request.IsPermanent,
                            DefaultTimeoutMilliseconds).ConfigureAwait(false));
                        link = response.Value<string>("link");
                        break;
                    default:
                        throw new InvalidOperationException("Unsupported Mini Program link type.");
                }

                EnsureStrictSuccess(response, "The Mini Program link request failed.");
                if (string.IsNullOrWhiteSpace(link))
                {
                    throw new InvalidOperationException(
                        "The Mini Program link API did not return a link.");
                }

                await _audit.RecordAsync(
                    account.Id,
                    PlatformType.WxOpen,
                    operatorName,
                    action,
                    true,
                    $"type:{request.LinkType};path:{request.Path};permanent:{request.IsPermanent}")
                    .ConfigureAwait(false);

                return new JObject
                {
                    ["type"] = request.LinkType.ToString(),
                    ["link"] = link,
                    ["path"] = request.Path,
                    ["query"] = request.Query,
                    ["environmentVersion"] = request.EnvironmentVersion,
                    ["isPermanent"] = request.IsPermanent,
                    ["expiresAtUtc"] = request.ExpiresAtUtc?.ToString("O"),
                    ["response"] = response
                };
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(account, operatorName, action, ex).ConfigureAwait(false);
                throw;
            }
        }

        /// <summary>
        /// Validates and normalizes the input shared by the Mini Program link
        /// endpoints without making a network request.
        /// </summary>
        public static WeixinMiniProgramLinkRequest ValidateLinkRequest(
            string linkType,
            string path,
            string query,
            string title,
            string environmentVersion,
            bool isPermanent,
            DateTimeOffset? expiresAtUtc)
        {
            var normalizedType = RequireValue(
                linkType,
                "A Mini Program link type is required.",
                32).ToLowerInvariant();
            var type = normalizedType switch
            {
                "urllink" or "url-link" => WeixinMiniProgramLinkType.UrlLink,
                "scheme" or "urlscheme" or "url-scheme" => WeixinMiniProgramLinkType.Scheme,
                "shortlink" or "short-link" => WeixinMiniProgramLinkType.ShortLink,
                _ => throw new ArgumentException(
                    "Link type must be UrlLink, Scheme, or ShortLink.",
                    nameof(linkType))
            };

            var normalizedPath = RequireValue(
                path,
                "A Mini Program page path is required.",
                MaximumLinkPartLength);
            if (normalizedPath.StartsWith("/", StringComparison.Ordinal)
                || normalizedPath.IndexOfAny(new[] { '?', '#', ' ' }) >= 0
                || normalizedPath.Any(char.IsControl))
            {
                throw new ArgumentException(
                    "The Mini Program page path must not start with '/' or contain query, fragment, or whitespace characters.",
                    nameof(path));
            }

            var normalizedQuery = NormalizeOptional(
                query,
                "The Mini Program query is too long.",
                MaximumLinkPartLength);
            if (!string.IsNullOrEmpty(normalizedQuery)
                && normalizedQuery[0] == '?')
            {
                normalizedQuery = normalizedQuery.Substring(1);
            }
            if (!string.IsNullOrEmpty(normalizedQuery)
                && (normalizedQuery.IndexOf('#') >= 0
                    || normalizedQuery.Any(char.IsControl)
                    || normalizedQuery.Any(char.IsWhiteSpace)))
            {
                throw new ArgumentException(
                    "The Mini Program query must be URL-encoded and must not contain a fragment or whitespace.",
                    nameof(query));
            }

            var normalizedEnvironment = string.IsNullOrWhiteSpace(environmentVersion)
                ? "release"
                : environmentVersion.Trim().ToLowerInvariant();
            if (normalizedEnvironment != "release"
                && normalizedEnvironment != "trial"
                && normalizedEnvironment != "develop")
            {
                throw new ArgumentException(
                    "Environment version must be release, trial, or develop.",
                    nameof(environmentVersion));
            }

            var normalizedTitle = NormalizeOptional(
                title,
                "The Mini Program page title is too long.",
                MaximumShortLinkTitleLength);
            if (type == WeixinMiniProgramLinkType.ShortLink
                && string.IsNullOrWhiteSpace(normalizedTitle))
            {
                throw new ArgumentException(
                    "A page title is required when generating a Short Link.",
                    nameof(title));
            }
            if (type == WeixinMiniProgramLinkType.ShortLink
                && normalizedEnvironment != "release")
            {
                throw new ArgumentException(
                    "Short Links can only target the published release version.",
                    nameof(environmentVersion));
            }

            if (type == WeixinMiniProgramLinkType.ShortLink && expiresAtUtc.HasValue)
            {
                throw new ArgumentException(
                    "Short Links do not accept a caller-supplied expiration time.",
                    nameof(expiresAtUtc));
            }
            if (isPermanent && expiresAtUtc.HasValue)
            {
                throw new ArgumentException(
                    "A permanent link must not include an expiration time.",
                    nameof(expiresAtUtc));
            }
            if (!isPermanent && type != WeixinMiniProgramLinkType.ShortLink)
            {
                if (!expiresAtUtc.HasValue)
                {
                    throw new ArgumentException(
                        "An expiration time is required for a temporary link.",
                        nameof(expiresAtUtc));
                }
                if (expiresAtUtc.Value <= DateTimeOffset.UtcNow.AddMinutes(1))
                {
                    throw new ArgumentException(
                        "The expiration time must be more than one minute in the future.",
                        nameof(expiresAtUtc));
                }
            }

            if (type == WeixinMiniProgramLinkType.ShortLink
                && (normalizedPath.Length
                    + (string.IsNullOrEmpty(normalizedQuery)
                        ? 0
                        : normalizedQuery.Length + 1)) > MaximumShortLinkUrlLength)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(path),
                    "The Short Link page URL cannot exceed 1024 characters.");
            }

            return new WeixinMiniProgramLinkRequest(
                type,
                normalizedPath,
                normalizedQuery,
                normalizedTitle,
                normalizedEnvironment,
                isPermanent,
                expiresAtUtc?.ToUniversalTime());
        }

        /// <summary>
        /// Validates and normalizes the request data used by the template-message
        /// endpoint. This is public so the administrative boundary can be tested
        /// without making a live WeChat request.
        /// </summary>
        public static WeixinMiniProgramSubscriptionMessage ValidateSubscriptionMessage(
            string openId,
            string templateId,
            string page,
            string dataJson)
        {
            var normalizedOpenId = RequireValue(openId, "A Mini Program user OpenId is required.", 128);
            var normalizedTemplateId = RequireValue(templateId, "A template ID is required.", 128);
            var normalizedPage = NormalizeOptional(page, "The Mini Program page is too long.", 512);

            if (string.IsNullOrWhiteSpace(dataJson))
            {
                throw new ArgumentException("Template data is required.", nameof(dataJson));
            }
            if (dataJson.Length > MaximumDataLength)
            {
                throw new ArgumentOutOfRangeException(nameof(dataJson), "Template data is too long.");
            }

            JObject data;
            try
            {
                data = JObject.Parse(dataJson);
            }
            catch (Exception ex)
            {
                throw new ArgumentException("Template data must be a JSON object.", nameof(dataJson), ex);
            }

            var properties = data.Properties().ToList();
            if (properties.Count == 0)
            {
                throw new ArgumentException("Template data must contain at least one field.", nameof(dataJson));
            }
            if (properties.Count > MaximumDataFieldCount)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(dataJson), $"Template data cannot contain more than {MaximumDataFieldCount} fields.");
            }

            foreach (var property in properties)
            {
                if (string.IsNullOrWhiteSpace(property.Name)
                    || property.Value.Type != JTokenType.Object
                    || property.Value["value"] == null
                    || property.Value["value"].Type == JTokenType.Null
                    || (property.Value["value"].Type == JTokenType.String
                        && string.IsNullOrWhiteSpace(property.Value.Value<string>("value"))))
                {
                    throw new ArgumentException(
                        $"Template field '{property.Name}' must contain a non-empty value.",
                        nameof(dataJson));
                }
            }

            return new WeixinMiniProgramSubscriptionMessage(
                normalizedOpenId,
                normalizedTemplateId,
                normalizedPage,
                data);
        }

        private const int DefaultTimeoutMilliseconds = 15_000;
        private const int MaximumTemplatePageSize = 20;
        private const int MaximumDataLength = 32 * 1024;
        private const int MaximumDataFieldCount = 20;
        private const int MaximumLinkPartLength = 1_024;
        private const int MaximumShortLinkTitleLength = 20;
        private const int MaximumShortLinkUrlLength = 1_024;

        private async Task<WeixinPlatformAccount> GetMiniProgramAccountAsync(int accountId)
        {
            if (accountId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(accountId), "A Mini Program account is required.");
            }

            var account = await _accounts.GetObjectAsync(
                z => z.Id == accountId && z.PlatformType == PlatformType.WxOpen)
                .ConfigureAwait(false);
            if (account == null)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "MiniProgram.NoConfig", "No Mini Program configuration was found."));
            }
            if (!account.Enabled)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "MiniProgram.Disabled", "The Mini Program configuration is disabled."));
            }
            if (string.IsNullOrWhiteSpace(account.WxOpenAppId))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "MiniProgram.ConnectionRequired", "Configure the Mini Program AppId and secret first."));
            }

            return account;
        }

        private async Task<string> GetAccessTokenAsync(WeixinPlatformAccount account)
        {
            string secret;
            try
            {
                secret = _accounts.Unprotect(account.WxOpenAppSecretProtected);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    "The Mini Program AppSecret could not be read from protected storage.", ex);
            }

            if (string.IsNullOrWhiteSpace(secret))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "MiniProgram.ConnectionRequired", "Configure the Mini Program AppId and secret first."));
            }

            await AccessTokenContainer.RegisterAsync(account.WxOpenAppId, secret)
                .ConfigureAwait(false);
            var token = await AccessTokenContainer.GetAccessTokenResultAsync(
                account.WxOpenAppId, true).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(token?.access_token))
            {
                throw new InvalidOperationException("The Mini Program access token was empty.");
            }

            return token.access_token;
        }

        private async Task RecordFailureAsync(
            WeixinPlatformAccount account,
            string operatorName,
            string action,
            Exception exception)
        {
            await _audit.RecordAsync(
                account.Id,
                PlatformType.WxOpen,
                operatorName,
                action,
                false,
                "operation-failed",
                exception.GetBaseException().GetType().Name).ConfigureAwait(false);
        }

        private static async Task EnsureTemplateInstalledAsync(
            string accessToken,
            string templateId)
        {
            var installed = await NewTmplApi.GetTemplateListAsync(accessToken, DefaultTimeoutMilliseconds);
            EnsureStrictSuccess(ToPayload(installed), "The Mini Program template list request failed.");
            if (installed.data?.Any(x => string.Equals(x.priTmplId, templateId, StringComparison.Ordinal)) == true)
                return;

            throw new InvalidOperationException(
                "The selected template is not installed in this Mini Program account.");
        }

        private static TemplateMessageData ToTemplateMessageData(JObject data)
        {
            var result = new TemplateMessageData();
            foreach (var property in data.Properties())
            {
                var value = property.Value["value"];
                result[property.Name] = new TemplateMessageDataValue(
                    value.Type == JTokenType.String
                        ? value.Value<string>()
                        : value.ToObject<object>());
            }

            return result;
        }

        private static void ValidatePage(int offset, int count)
        {
            if (offset < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(offset), "Template offset cannot be negative.");
            }
            if (count < 1 || count > MaximumTemplatePageSize)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(count), $"Template count must be between 1 and {MaximumTemplatePageSize}.");
            }
        }

        private static string RequireValue(string value, string message, int maxLength)
        {
            var normalized = value?.Trim();
            if (string.IsNullOrWhiteSpace(normalized))
            {
                throw new ArgumentException(message);
            }
            if (normalized.Length > maxLength)
            {
                throw new ArgumentOutOfRangeException(nameof(value), message);
            }
            return normalized;
        }

        private static string NormalizeOptional(string value, string message, int maxLength)
        {
            var normalized = value?.Trim();
            if (!string.IsNullOrWhiteSpace(normalized) && normalized.Length > maxLength)
            {
                throw new ArgumentOutOfRangeException(nameof(value), message);
            }
            return string.IsNullOrWhiteSpace(normalized) ? null : normalized;
        }

        private static JObject ToPayload(object result)
        {
            if (result == null)
            {
                throw new InvalidOperationException("The Mini Program API returned an empty response.");
            }

            var payload = JObject.Parse(
                Newtonsoft.Json.JsonConvert.SerializeObject(result));
            return payload;
        }

        private static void EnsureSuccess(JObject payload)
        {
            EnsureSuccess(payload, "Mini Program API returned an error.");
        }

        private static void EnsureSuccess(JObject payload, string fallback)
        {
            if ((payload["errcode"]?.Value<int>() ?? 0) != 0)
            {
                throw new InvalidOperationException(
                    payload["errmsg"]?.Value<string>() ?? fallback);
            }
        }

        private static void EnsureStrictSuccess(JObject payload, string fallback)
        {
            if (payload["errcode"] == null)
            {
                throw new InvalidOperationException($"{fallback} The response did not contain an errcode.");
            }

            EnsureSuccess(payload, fallback);
        }
    }

    public sealed record WeixinMiniProgramDiagnostics(
        int AccountId,
        string AccountName,
        string AppId,
        JObject VersionData,
        JObject DomainData,
        DateTimeOffset CheckedAt);

    public sealed record WeixinMiniProgramSubscriptionMessage(
        string OpenId,
        string TemplateId,
        string Page,
        JObject Data);

    public enum WeixinMiniProgramLinkType
    {
        UrlLink,
        Scheme,
        ShortLink
    }

    public sealed record WeixinMiniProgramLinkRequest(
        WeixinMiniProgramLinkType LinkType,
        string Path,
        string Query,
        string Title,
        string EnvironmentVersion,
        bool IsPermanent,
        DateTimeOffset? ExpiresAtUtc);
}

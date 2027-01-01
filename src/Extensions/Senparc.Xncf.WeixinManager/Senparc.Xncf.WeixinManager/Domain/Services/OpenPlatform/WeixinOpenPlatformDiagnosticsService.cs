/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinOpenPlatformDiagnosticsService.cs
    File description: Read-only Open Platform authorized-app domain diagnostics.

    Created by: Senparc - 20261227

----------------------------------------------------------------*/

using Newtonsoft.Json.Linq;
using Senparc.Weixin;
using Senparc.Weixin.Open;
using Senparc.Weixin.Open.WxaAPIs;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services.OpenPlatform
{
    /// <summary>
    /// Reads the server and WebView domain allow-lists for an authorized
    /// Mini Program through the installed Senparc.Weixin.Open SDK.
    /// </summary>
    public sealed class WeixinOpenPlatformDiagnosticsService
    {
        private const int MaximumDomainsPerCategory = 100;
        private const int DefaultTimeoutMilliseconds = 10_000;

        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinOpenPlatformAuthorizerService _authorizers;
        private readonly WeixinOpenPlatformService _openPlatform;
        private readonly WeixinAuditLogService _audit;

        public WeixinOpenPlatformDiagnosticsService(
            WeixinPlatformAccountService accounts,
            WeixinOpenPlatformAuthorizerService authorizers,
            WeixinOpenPlatformService openPlatform,
            WeixinAuditLogService audit)
        {
            _accounts = accounts;
            _authorizers = authorizers;
            _openPlatform = openPlatform;
            _audit = audit;
        }

        public async Task<WeixinOpenPlatformDomainDiagnostics> GetDomainDiagnosticsAsync(
            int accountId,
            int authorizerId,
            string operatorName,
            CancellationToken cancellationToken = default)
        {
            WeixinOpenPlatformValidation.RequirePositiveId(accountId, nameof(accountId));
            WeixinOpenPlatformValidation.RequirePositiveId(authorizerId, nameof(authorizerId));

            var account = await GetConfiguredAccountAsync(accountId).ConfigureAwait(false);
            try
            {
                var authorizer = await _authorizers.GetByIdAsync(
                        account.Id,
                        authorizerId)
                    .ConfigureAwait(false);
                if (authorizer == null)
                {
                    throw new InvalidOperationException(
                        "The authorized app was not found or has already been revoked.");
                }

                cancellationToken.ThrowIfCancellationRequested();
                var accessToken = _authorizers.Unprotect(
                    authorizer.AuthorizerAccessTokenProtected);
                var tokenRefreshed = false;
                if (WeixinOpenPlatformValidation.ShouldRefreshAccessToken(
                        accessToken,
                        authorizer.AccessTokenExpiresAt))
                {
                    await _openPlatform.RefreshAuthorizerAsync(
                            account.Id,
                            authorizer.Id,
                            operatorName,
                            cancellationToken)
                        .ConfigureAwait(false);
                    tokenRefreshed = true;
                    authorizer = await _authorizers.GetByIdAsync(
                            account.Id,
                            authorizer.Id)
                        .ConfigureAwait(false);
                    accessToken = _authorizers.Unprotect(
                        authorizer?.AuthorizerAccessTokenProtected);
                }

                if (string.IsNullOrWhiteSpace(accessToken))
                {
                    throw new InvalidOperationException(
                        "The authorized app access token is unavailable. Refresh the authorization first.");
                }

                cancellationToken.ThrowIfCancellationRequested();
                var domainResponse = await DomainApi.ModifyDomainAsync(
                        accessToken,
                        ModifyDomainAction.get,
                        null,
                        null,
                        null,
                        null,
                        null,
                        null,
                        DefaultTimeoutMilliseconds)
                    .ConfigureAwait(false);
                var domainPayload = ToPayload(domainResponse);
                EnsureSuccess(
                    domainPayload,
                    "The authorized app domain request failed.");

                cancellationToken.ThrowIfCancellationRequested();
                var webViewResponse = await DomainApi.SetWebViewDomainAsync(
                        accessToken,
                        SetWebViewDomainAction.get,
                        null,
                        DefaultTimeoutMilliseconds)
                    .ConfigureAwait(false);
                var webViewPayload = ToPayload(webViewResponse);
                EnsureSuccess(
                    webViewPayload,
                    "The authorized app WebView domain request failed.");
                var icp = await GetIcpDiagnosticsAsync(
                        accessToken,
                        cancellationToken)
                    .ConfigureAwait(false);

                var result = new WeixinOpenPlatformDomainDiagnostics(
                    account.Id,
                    account.Name,
                    authorizer.Id,
                    authorizer.AuthorizerAppId,
                    authorizer.NickName,
                    authorizer.PrincipalName,
                    authorizer.AccessTokenExpiresAt,
                    NormalizeDomains(domainPayload["requestdomain"]),
                    NormalizeDomains(domainPayload["wsrequestdomain"]),
                    NormalizeDomains(domainPayload["uploaddomain"]),
                    NormalizeDomains(domainPayload["downloaddomain"]),
                    NormalizeDomains(domainPayload["udpdomain"]),
                    NormalizeDomains(domainPayload["tcpdomain"]),
                    NormalizeDomains(webViewPayload["webviewdomain"]),
                    icp.Status,
                    icp.Available,
                    icp.SmsVerifyStatus,
                    icp.IsCanceling,
                    icp.AuditCount,
                    icp.OrderAppletCount,
                    icp.OrderAppletNames,
                    icp.Blockers,
                    tokenRefreshed,
                    "Senparc.Weixin.Open.WxaAPIs.DomainApi.ModifyDomainAsync(action=get);"
                    + " Senparc.Weixin.Open.WxaAPIs.DomainApi.SetWebViewDomainAsync(action=get);"
                    + " Senparc.Weixin.Open.WxaAPIs.IcpApi.GetIcpEntranceInfoAsync;"
                    + " Senparc.Weixin.Open.WxaAPIs.IcpApi.GetOnlineIcpOrderAsync",
                    DateTimeOffset.UtcNow);

                await _audit.RecordAsync(
                        account.Id,
                        PlatformType.Open,
                        operatorName,
                        "open-platform.domain-diagnostics",
                        true,
                        BuildAuditDetail(result))
                    .ConfigureAwait(false);
                return result;
            }
            catch (Exception exception)
            {
                await _audit.RecordAsync(
                        account.Id,
                        PlatformType.Open,
                        operatorName,
                        "open-platform.domain-diagnostics",
                        false,
                        $"authorizer:{authorizerId}",
                        GetFailureCode(exception))
                    .ConfigureAwait(false);
                throw;
            }
        }

        private async Task<WeixinPlatformAccount> GetConfiguredAccountAsync(int accountId)
        {
            var account = await _accounts.GetObjectAsync(
                    z => z.Id == accountId && z.PlatformType == PlatformType.Open)
                .ConfigureAwait(false);
            if (account == null)
            {
                throw new InvalidOperationException(
                    "No Open Platform configuration was found.");
            }
            if (!account.Enabled)
            {
                throw new InvalidOperationException(
                    "The Open Platform configuration is disabled.");
            }
            return account;
        }

        private static string BuildAuditDetail(
            WeixinOpenPlatformDomainDiagnostics result)
            => $"authorizer:{result.AuthorizerAppId};"
                + $"request:{result.RequestDomains.Count};"
                + $"webview:{result.WebViewDomains.Count};"
                + $"icp:{result.IcpStatus ?? "unavailable"};"
                + $"refreshed:{result.AccessTokenRefreshed}";

        private static IReadOnlyList<string> NormalizeDomains(JToken token)
        {
            if (token == null || token.Type == JTokenType.Null)
            {
                return Array.Empty<string>();
            }
            if (token.Type != JTokenType.Array)
            {
                throw new InvalidOperationException(
                    "The Open Platform domain response contained an invalid domain list.");
            }

            var domains = token.Values<string>()
                .Where(z => !string.IsNullOrWhiteSpace(z))
                .Select(z => z.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (domains.Count > MaximumDomainsPerCategory)
            {
                throw new InvalidOperationException(
                    "The Open Platform domain response exceeded the safety limit.");
            }
            return domains;
        }

        private static JObject ToPayload(object response)
            => response == null
                ? throw new InvalidOperationException(
                    "The Open Platform domain response was empty.")
                : JObject.Parse(Newtonsoft.Json.JsonConvert.SerializeObject(response));

        private static async Task<WeixinOpenPlatformIcpDiagnostics> GetIcpDiagnosticsAsync(
            string accessToken,
            CancellationToken cancellationToken)
        {
            var blockers = new List<string>();
            string status = null;
            string available = null;
            string smsVerifyStatus = null;
            var isCanceling = false;
            var auditCount = 0;
            var orderAppletCount = 0;
            var orderAppletNames = Array.Empty<string>();

            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                var entrance = ToPayload(await IcpApi.GetIcpEntranceInfoAsync(
                        accessToken,
                        DefaultTimeoutMilliseconds)
                    .ConfigureAwait(false));
                EnsureSuccess(entrance, "The ICP entrance request failed.");
                var info = entrance["info"] as JObject;
                status = info?.Value<string>("status");
                available = info?.Value<string>("available");
                smsVerifyStatus = info?.Value<string>("sms_verify_status");
                isCanceling = info?.Value<bool?>("is_canceling") ?? false;
                var auditData = info?["audit_data"];
                if (auditData?.Type == JTokenType.Array)
                {
                    auditCount = EnsureBoundedArray(auditData, "ICP audit");
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                blockers.Add($"icp-entrance:{GetFailureCode(exception)}");
            }

            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                var order = ToPayload(await IcpApi.GetOnlineIcpOrderAsync(
                        accessToken,
                        DefaultTimeoutMilliseconds)
                    .ConfigureAwait(false));
                EnsureSuccess(order, "The online ICP order request failed.");
                var applets = order["icp_applets"];
                if (applets?.Type == JTokenType.Array)
                {
                    orderAppletCount = EnsureBoundedArray(applets, "ICP applet");
                    orderAppletNames = applets
                        .OfType<JObject>()
                        .Select(z => z["base_info"]?["name"]?.Value<string>())
                        .Where(z => !string.IsNullOrWhiteSpace(z))
                        .Select(z => z.Trim())
                        .Distinct(StringComparer.Ordinal)
                        .Take(MaximumDomainsPerCategory)
                        .ToArray();
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                blockers.Add($"icp-order:{GetFailureCode(exception)}");
            }

            return new WeixinOpenPlatformIcpDiagnostics(
                status,
                available,
                smsVerifyStatus,
                isCanceling,
                auditCount,
                orderAppletCount,
                orderAppletNames,
                blockers);
        }

        private static int EnsureBoundedArray(JToken token, string itemType)
        {
            if (token.Count() > MaximumDomainsPerCategory)
            {
                throw new InvalidOperationException(
                    $"The Open Platform {itemType} response exceeded the safety limit.");
            }
            return token.Count();
        }

        private static void EnsureSuccess(JObject payload, string fallback)
        {
            var errorCode = payload["errcode"]?.Value<int>() ?? 0;
            if (errorCode != 0)
            {
                throw new InvalidOperationException(
                    payload.Value<string>("errmsg") ?? fallback);
            }
        }

        private static string GetFailureCode(Exception exception)
            => exception is InvalidOperationException
                ? "REMOTE_OPERATION_FAILED"
                : "OPERATION_FAILED";
    }

    public static class WeixinOpenPlatformValidation
    {
        public static int RequirePositiveId(int id, string parameterName)
        {
            if (id <= 0)
            {
                throw new InvalidOperationException(
                    $"A positive {parameterName} is required.");
            }
            return id;
        }

        public static bool ShouldRefreshAccessToken(
            string accessToken,
            DateTime? expiresAt,
            DateTime? now = null)
        {
            if (string.IsNullOrWhiteSpace(accessToken))
            {
                return true;
            }
            if (!expiresAt.HasValue)
            {
                return false;
            }

            return expiresAt.Value.ToUniversalTime()
                <= (now ?? DateTime.UtcNow).ToUniversalTime().AddMinutes(1);
        }
    }

    public sealed record WeixinOpenPlatformDomainDiagnostics(
        int AccountId,
        string AccountName,
        int AuthorizerId,
        string AuthorizerAppId,
        string AuthorizerName,
        string PrincipalName,
        DateTime? AccessTokenExpiresAt,
        IReadOnlyList<string> RequestDomains,
        IReadOnlyList<string> WebSocketDomains,
        IReadOnlyList<string> UploadDomains,
        IReadOnlyList<string> DownloadDomains,
        IReadOnlyList<string> UdpDomains,
        IReadOnlyList<string> TcpDomains,
        IReadOnlyList<string> WebViewDomains,
        string IcpStatus,
        string IcpAvailable,
        string IcpSmsVerifyStatus,
        bool IcpIsCanceling,
        int IcpAuditCount,
        int IcpOrderAppletCount,
        IReadOnlyList<string> IcpOrderAppletNames,
        IReadOnlyList<string> IcpBlockers,
        bool AccessTokenRefreshed,
        string ApiEvidence,
        DateTimeOffset RetrievedAt);

    internal sealed record WeixinOpenPlatformIcpDiagnostics(
        string Status,
        string Available,
        string SmsVerifyStatus,
        bool IsCanceling,
        int AuditCount,
        int OrderAppletCount,
        IReadOnlyList<string> OrderAppletNames,
        IReadOnlyList<string> Blockers);
}

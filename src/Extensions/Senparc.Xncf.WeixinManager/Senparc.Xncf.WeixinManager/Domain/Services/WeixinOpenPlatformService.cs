/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinOpenPlatformService.cs
    File description: Operator workflows for Weixin Open Platform authorization.

    Created by: Senparc - 20261226

----------------------------------------------------------------*/

using Newtonsoft.Json.Linq;
using Senparc.Weixin;
using Senparc.Weixin.Open.ComponentAPIs;
using System;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    public sealed class WeixinOpenPlatformService
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinAuditLogService _audit;
        private readonly WeixinOpenPlatformAuthorizerService _authorizers;

        public WeixinOpenPlatformService(
            WeixinPlatformAccountService accounts,
            WeixinAuditLogService audit,
            WeixinOpenPlatformAuthorizerService authorizers)
        {
            _accounts = accounts;
            _audit = audit;
            _authorizers = authorizers;
        }

        public async Task<WeixinOpenPlatformAuthorization> CreateAuthorizationUrlAsync(
            int accountId,
            string componentVerifyTicket,
            string redirectUrl,
            string operatorName)
        {
            var account = await _accounts.GetObjectAsync(
                z => z.Id == accountId && z.PlatformType == PlatformType.Open)
                .ConfigureAwait(false);
            if (account == null)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "OpenPlatform.NoConfig", "No Open Platform configuration was found."));
            }
            if (!account.Enabled)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "OpenPlatform.Disabled", "The Open Platform configuration is disabled."));
            }

            var componentSecret = _accounts.Unprotect(account.ComponentSecretProtected);
            if (string.IsNullOrWhiteSpace(account.ComponentAppId)
                || string.IsNullOrWhiteSpace(componentSecret))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "OpenPlatform.ConnectionRequired",
                    "Configure the component AppId and secret first."));
            }
            if (string.IsNullOrWhiteSpace(componentVerifyTicket))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "OpenPlatform.VerifyTicketRequired",
                    "A fresh component verify ticket is required. It must come from the Weixin callback."));
            }
            if (!Uri.TryCreate(redirectUrl, UriKind.Absolute, out var callback)
                || (callback.Scheme != Uri.UriSchemeHttp && callback.Scheme != Uri.UriSchemeHttps))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "OpenPlatform.RedirectUrlInvalid",
                    "The redirect URL must be an absolute HTTP or HTTPS URL."));
            }

            try
            {
                var accessTokenResult = ComponentApi.GetComponentAccessToken(
                    account.ComponentAppId,
                    componentSecret,
                    componentVerifyTicket.Trim());
                var accessTokenPayload = ToPayload(accessTokenResult);
                EnsureSuccess(accessTokenPayload, "The component access token request failed.");
                var componentAccessToken = accessTokenPayload.Value<string>("component_access_token");
                if (string.IsNullOrWhiteSpace(componentAccessToken))
                {
                    throw new InvalidOperationException("The component access token was empty.");
                }

                var preAuthCodeResult = ComponentApi.GetPreAuthCode(
                    account.ComponentAppId,
                    componentAccessToken);
                var preAuthPayload = ToPayload(preAuthCodeResult);
                EnsureSuccess(preAuthPayload, "The pre-authorization code request failed.");
                var preAuthCode = preAuthPayload.Value<string>("pre_auth_code");
                if (string.IsNullOrWhiteSpace(preAuthCode))
                {
                    throw new InvalidOperationException("The pre-authorization code was empty.");
                }

                var authorizationUrl = ComponentApi.GetComponentLoginPageUrl(
                    account.ComponentAppId,
                    preAuthCode,
                    callback.ToString());

                await _audit.RecordAsync(
                    account.Id,
                    PlatformType.Open,
                    operatorName,
                    "open-platform.authorization-url",
                    true,
                    $"redirect:{callback}").ConfigureAwait(false);
                return new WeixinOpenPlatformAuthorization(
                    account.Id,
                    account.Name,
                    account.ComponentAppId,
                    authorizationUrl,
                    DateTimeOffset.UtcNow);
            }
            catch (Exception ex)
            {
                await _audit.RecordAsync(
                    account.Id,
                    PlatformType.Open,
                    operatorName,
                    "open-platform.authorization-url",
                    false,
                    ex.Message).ConfigureAwait(false);
                throw;
            }
        }

        public async Task<WeixinOpenPlatformAuthorizerResult> CompleteAuthorizationAsync(
            int accountId,
            string componentVerifyTicket,
            string authorizationCode,
            string operatorName)
        {
            var account = await _accounts.GetObjectAsync(
                z => z.Id == accountId && z.PlatformType == PlatformType.Open)
                .ConfigureAwait(false);
            if (account == null)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "OpenPlatform.NoConfig", "No Open Platform configuration was found."));
            }
            if (!account.Enabled)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "OpenPlatform.Disabled", "The Open Platform configuration is disabled."));
            }
            var componentSecret = _accounts.Unprotect(account.ComponentSecretProtected);
            if (string.IsNullOrWhiteSpace(account.ComponentAppId)
                || string.IsNullOrWhiteSpace(componentSecret))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "OpenPlatform.ConnectionRequired",
                    "Configure the component AppId and secret first."));
            }
            if (string.IsNullOrWhiteSpace(componentVerifyTicket)
                || string.IsNullOrWhiteSpace(authorizationCode))
            {
                throw new InvalidOperationException(
                    "The component verify ticket and authorization code are required.");
            }

            try
            {
                var componentAccessToken = GetComponentAccessToken(
                    account.ComponentAppId,
                    componentSecret,
                    componentVerifyTicket);
                var queryResult = ComponentApi.QueryAuth(
                    componentAccessToken,
                    account.ComponentAppId,
                    authorizationCode.Trim());
                var payload = ToPayload(queryResult);
                EnsureSuccess(payload, "The authorizer authorization request failed.");
                var authorizationInfo = payload["authorization_info"] as JObject
                    ?? throw new InvalidOperationException("The authorization_info payload was empty.");
                var authorizerAppId = authorizationInfo.Value<string>("authorizer_appid");
                var refreshToken = authorizationInfo.Value<string>("authorizer_refresh_token");
                var accessToken = authorizationInfo.Value<string>("authorizer_access_token");
                var expiresIn = authorizationInfo.Value<int?>("expires_in");
                if (string.IsNullOrWhiteSpace(authorizerAppId)
                    || string.IsNullOrWhiteSpace(refreshToken))
                {
                    throw new InvalidOperationException("The authorizer token response was incomplete.");
                }

                var authorizerInfo = payload["authorizer_info"] as JObject;
                var saved = await _authorizers.SaveAuthorizationAsync(
                    account.Id,
                    authorizerAppId,
                    refreshToken,
                    accessToken,
                    expiresIn.HasValue ? DateTime.UtcNow.AddSeconds(expiresIn.Value) : null,
                    authorizerInfo?.Value<string>("nick_name"),
                    authorizerInfo?.Value<string>("principal_name"),
                    authorizerInfo?["service_type_info"]?.ToString(),
                    authorizationInfo["func_info"]?.ToString()).ConfigureAwait(false);
                await _audit.RecordAsync(
                    account.Id,
                    PlatformType.Open,
                    operatorName,
                    "open-platform.authorizer-import",
                    true,
                    $"authorizer:{authorizerAppId}").ConfigureAwait(false);
                return new WeixinOpenPlatformAuthorizerResult(
                    saved.Id,
                    saved.AuthorizerAppId,
                    saved.NickName,
                    saved.LastSyncedAt ?? DateTime.UtcNow);
            }
            catch (Exception ex)
            {
                await _audit.RecordAsync(
                    account.Id,
                    PlatformType.Open,
                    operatorName,
                    "open-platform.authorizer-import",
                    false,
                    ex.Message).ConfigureAwait(false);
                throw;
            }
        }

        private static JObject ToPayload(object result)
            => JObject.Parse(Newtonsoft.Json.JsonConvert.SerializeObject(result));

        private static string GetComponentAccessToken(
            string componentAppId,
            string componentSecret,
            string componentVerifyTicket)
        {
            var result = ComponentApi.GetComponentAccessToken(
                componentAppId,
                componentSecret,
                componentVerifyTicket.Trim());
            var payload = ToPayload(result);
            EnsureSuccess(payload, "The component access token request failed.");
            return payload.Value<string>("component_access_token")
                ?? throw new InvalidOperationException("The component access token was empty.");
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
    }

    public sealed record WeixinOpenPlatformAuthorization(
        int AccountId,
        string AccountName,
        string ComponentAppId,
        string AuthorizationUrl,
        DateTimeOffset CreatedAt);

    public sealed record WeixinOpenPlatformAuthorizerResult(
        int Id,
        string AuthorizerAppId,
        string NickName,
        DateTime LastSyncedAt);
}

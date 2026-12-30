/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinMiniProgramTesterService.cs
    File description: Mini Program experience tester binding workflows.

    Created by: Senparc - 20261226

----------------------------------------------------------------*/

using Newtonsoft.Json.Linq;
using Senparc.Weixin;
using Senparc.Weixin.Open.ComponentAPIs;
using Senparc.Weixin.Open.WxaAPIs;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using System;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    public sealed class WeixinMiniProgramTesterService
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinOpenPlatformAuthorizerService _authorizers;
        private readonly WeixinAuditLogService _audit;

        public WeixinMiniProgramTesterService(
            WeixinPlatformAccountService accounts,
            WeixinOpenPlatformAuthorizerService authorizers,
            WeixinAuditLogService audit)
        {
            _accounts = accounts;
            _authorizers = authorizers;
            _audit = audit;
        }

        private enum TesterAction { List, Bind, Unbind }

        public Task<JObject> ListAsync(int accountId, int authorizerId, string operatorName)
            => ExecuteAsync(accountId, authorizerId, null, null, TesterAction.List, operatorName);

        public Task<JObject> BindAsync(
            int accountId,
            int authorizerId,
            string verifyTicket,
            string wechatId,
            string operatorName)
            => ExecuteAsync(accountId, authorizerId, verifyTicket, wechatId, TesterAction.Bind, operatorName);

        public Task<JObject> UnbindAsync(
            int accountId,
            int authorizerId,
            string verifyTicket,
            string wechatId,
            string operatorName)
            => ExecuteAsync(accountId, authorizerId, verifyTicket, wechatId, TesterAction.Unbind, operatorName);

        private async Task<JObject> ExecuteAsync(
            int accountId,
            int authorizerId,
            string verifyTicket,
            string wechatId,
            TesterAction action,
            string operatorName)
        {
            var auditAction = "mini-program.tester-" + action.ToString().ToLowerInvariant();
            if (action != TesterAction.List && string.IsNullOrWhiteSpace(wechatId))
            {
                throw new InvalidOperationException("A WeChat tester ID is required.");
            }

            var account = await _accounts.GetObjectAsync(
                z => z.Id == accountId && z.PlatformType == PlatformType.Open && z.Enabled)
                .ConfigureAwait(false);
            if (account == null)
            {
                throw new InvalidOperationException("An enabled Open Platform account is required.");
            }
            var secret = _accounts.Unprotect(account.ComponentSecretProtected);
            if (string.IsNullOrWhiteSpace(account.ComponentAppId) || string.IsNullOrWhiteSpace(secret))
            {
                throw new InvalidOperationException("Configure the Open Platform component AppId and secret first.");
            }
            var authorizer = await _authorizers.GetObjectAsync(
                z => z.Id == authorizerId && z.PlatformAccountId == accountId && z.Enabled)
                .ConfigureAwait(false);
            if (authorizer == null)
            {
                throw new InvalidOperationException("The selected authorized Mini Program was not found.");
            }
            verifyTicket = _accounts.GetComponentVerifyTicket(account) ?? verifyTicket;
            if (string.IsNullOrWhiteSpace(verifyTicket))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get("OpenPlatform.VerifyTicketRequired", "A verified component VerifyTicket has not been received yet."));
            }

            try
            {
                var componentToken = await ComponentApi.GetComponentAccessTokenAsync(
                    account.ComponentAppId,
                    secret,
                    verifyTicket.Trim());
                var componentPayload = ToPayload(componentToken);
                EnsureSuccess(componentPayload, "The component access token request failed.");
                var componentAccessToken = componentPayload.Value<string>("component_access_token")
                    ?? throw new InvalidOperationException("The component access token was empty.");

                var refreshToken = _authorizers.Unprotect(authorizer.AuthorizerRefreshTokenProtected);
                if (string.IsNullOrWhiteSpace(refreshToken))
                {
                    throw new InvalidOperationException("The authorizer refresh token could not be read.");
                }
                var refreshed = ToPayload(await ComponentApi.ApiAuthorizerTokenAsync(
                    componentAccessToken,
                    account.ComponentAppId,
                    authorizer.AuthorizerAppId,
                    refreshToken));
                EnsureSuccess(refreshed, "The authorizer token refresh failed.");
                var accessToken = refreshed.Value<string>("authorizer_access_token")
                    ?? throw new InvalidOperationException("The authorizer access token was empty.");
                var nextRefreshToken = refreshed.Value<string>("authorizer_refresh_token")
                    ?? throw new InvalidOperationException("The authorizer refresh token was empty.");
                await _authorizers.SaveAuthorizationAsync(
                    authorizer.PlatformAccountId,
                    authorizer.AuthorizerAppId,
                    nextRefreshToken,
                    accessToken,
                    refreshed.Value<int?>("expires_in").HasValue
                        ? DateTime.UtcNow.AddSeconds(refreshed.Value<int>("expires_in"))
                        : null,
                    authorizer.NickName,
                    authorizer.PrincipalName,
                    authorizer.ServiceTypeInfo,
                    authorizer.FuncInfoJson).ConfigureAwait(false);

                var payload = action switch
                {
                    TesterAction.List => ToPayload(await TesterApi.MemberAuthAsync(accessToken)),
                    TesterAction.Bind => ToPayload(await TesterApi.BindTesterSync(accessToken, wechatId.Trim())),
                    TesterAction.Unbind => ToPayload(await TesterApi.UnBindTesterSync(accessToken, wechatId.Trim())),
                    _ => throw new ArgumentOutOfRangeException(nameof(action))
                };
                EnsureSuccess(payload, WeixinManagerResource.Get("MiniProgram.TesterFailed", "Tester operation failed."));
                await _audit.RecordAsync(
                    account.Id,
                    PlatformType.Open,
                    operatorName,
                    auditAction,
                    true,
                    $"authorizer:{authorizer.AuthorizerAppId}").ConfigureAwait(false);
                return payload;
            }
            catch (Exception ex)
            {
                await _audit.RecordAsync(
                    account.Id,
                    PlatformType.Open,
                    operatorName,
                    auditAction,
                    false,
                    $"authorizer:{authorizer.AuthorizerAppId}", ex.GetType().Name).ConfigureAwait(false);
                throw;
            }
        }

        private static JObject ToPayload(object result)
            => JObject.Parse(Newtonsoft.Json.JsonConvert.SerializeObject(result));

        private static void EnsureSuccess(JObject payload, string fallback)
        {
            if ((payload["errcode"]?.Value<int>() ?? 0) != 0)
            {
                throw new InvalidOperationException(payload.Value<string>("errmsg") ?? fallback);
            }
        }
    }
}

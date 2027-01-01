/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinOpenPlatformService.cs
    File description: Verified Weixin Open Platform callback and credential workflows.

    Created by: Senparc - 20261227

    Modified by: Senparc - 20261227
    Change description: Fix QueryAuth argument order against Senparc.Weixin.Open 4.25.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.DataProtection;
using Newtonsoft.Json.Linq;
using Senparc.NeuChar.Entities;
using Senparc.Weixin;
using Senparc.Weixin.Open;
using Senparc.Weixin.Open.ComponentAPIs;
using Senparc.Weixin.Open.Entities.Request;
using Senparc.Weixin.Open.MessageHandlers;
using Senparc.Weixin.Tencent;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using OpenRequestMessageBase = Senparc.Weixin.Open.RequestMessageBase;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    public sealed class WeixinOpenPlatformService
    {
        private const int AuthorizerPageSize = 500;
        private const int MaximumAuthorizers = 5000;
        private const int MaximumCallbackBodyBytes = 1_048_576;
        private const int StateLifetimeSeconds = 900;

        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinAuditLogService _audit;
        private readonly WeixinOpenPlatformAuthorizerService _authorizers;
        private readonly IDataProtector _stateProtector;

        public WeixinOpenPlatformService(
            WeixinPlatformAccountService accounts,
            WeixinAuditLogService audit,
            WeixinOpenPlatformAuthorizerService authorizers,
            IDataProtectionProvider dataProtectionProvider)
        {
            _accounts = accounts;
            _audit = audit;
            _authorizers = authorizers;
            _stateProtector = dataProtectionProvider.CreateProtector(
                "Senparc.Xncf.WeixinManager.OpenPlatform.AuthorizationState.v1");
        }

        public async Task<WeixinOpenPlatformAuthorization> CreateAuthorizationUrlAsync(
            int accountId,
            string redirectUrl,
            string operatorName)
        {
            var account = await GetConfiguredAccountAsync(accountId).ConfigureAwait(false);
            var componentVerifyTicket = _accounts.GetComponentVerifyTicket(account);
            if (string.IsNullOrWhiteSpace(componentVerifyTicket))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "OpenPlatform.VerifyTicketRequired",
                    "A verified component VerifyTicket has not been received yet."));
            }

            var callback = ValidateRedirectUrl(redirectUrl);
            var state = CreateAuthorizationState(account.Id);
            var callbackWithState = AddQueryParameter(callback, "state", state);

            try
            {
                var componentAccessToken = await GetComponentAccessTokenAsync(
                    account,
                    componentVerifyTicket).ConfigureAwait(false);
                var preAuthCodeResult = await ComponentApi.GetPreAuthCodeAsync(
                    account.ComponentAppId,
                    componentAccessToken).ConfigureAwait(false);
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
                    callbackWithState.ToString());
                await _audit.RecordAsync(
                    account.Id,
                    PlatformType.Open,
                    operatorName,
                    "open-platform.authorization-url",
                    true,
                    $"redirect:{callback.Host}{callback.AbsolutePath}").ConfigureAwait(false);
                return new WeixinOpenPlatformAuthorization(
                    account.Id,
                    account.Name,
                    account.ComponentAppId,
                    authorizationUrl,
                    DateTimeOffset.UtcNow);
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(
                    account.Id,
                    operatorName,
                    "open-platform.authorization-url",
                    ex).ConfigureAwait(false);
                throw;
            }
        }

        public async Task<WeixinOpenPlatformAuthorizerResult> CompleteAuthorizationAsync(
            int accountId,
            string authorizationCode,
            string operatorName)
        {
            var account = await GetConfiguredAccountAsync(accountId).ConfigureAwait(false);
            var componentVerifyTicket = _accounts.GetComponentVerifyTicket(account);
            if (string.IsNullOrWhiteSpace(componentVerifyTicket))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "OpenPlatform.VerifyTicketRequired",
                    "A verified component VerifyTicket has not been received yet."));
            }

            authorizationCode = WeixinOpenPlatformCallbackValidation.RequireAuthorizationCode(
                authorizationCode);
            try
            {
                var componentAccessToken = await GetComponentAccessTokenAsync(
                    account,
                    componentVerifyTicket).ConfigureAwait(false);
                var queryAuth = BuildQueryAuthRequest(
                    account.ComponentAppId,
                    componentAccessToken,
                    authorizationCode);
                var queryResult = await ComponentApi.QueryAuthAsync(
                    queryAuth.ComponentAppId,
                    queryAuth.ComponentAccessToken,
                    queryAuth.AuthorizationCode).ConfigureAwait(false);
                return await SaveAuthorizationInfoAsync(
                    account,
                    queryResult,
                    operatorName,
                    "open-platform.authorizer-import").ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(
                    account.Id,
                    operatorName,
                    "open-platform.authorizer-import",
                    ex).ConfigureAwait(false);
                throw;
            }
        }

        public async Task<WeixinOpenPlatformAuthorizerResult> CompleteAuthorizationCallbackAsync(
            int accountId,
            string authorizationCode,
            string state,
            int? expiresIn,
            string operatorName)
        {
            if (!ValidateAuthorizationState(accountId, state))
            {
                throw new InvalidOperationException(
                    "The authorization callback state was missing, invalid, or expired.");
            }
            if (expiresIn.HasValue && (expiresIn.Value <= 0 || expiresIn.Value > 86400))
            {
                throw new InvalidOperationException(
                    "The authorization callback expiry value was invalid.");
            }

            return await CompleteAuthorizationAsync(
                accountId,
                authorizationCode,
                operatorName).ConfigureAwait(false);
        }

        public async Task<WeixinOpenPlatformAuthorizerInfoResult> GetAuthorizerInfoAsync(
            int accountId,
            int authorizerId,
            string operatorName,
            CancellationToken cancellationToken = default)
        {
            var account = await GetConfiguredAccountAsync(accountId).ConfigureAwait(false);
            try
            {
                var authorizer = await GetAuthorizerForOperationAsync(
                        account.Id,
                        authorizerId)
                    .ConfigureAwait(false);
                var componentVerifyTicket = _accounts.GetComponentVerifyTicket(account);
                if (string.IsNullOrWhiteSpace(componentVerifyTicket))
                {
                    throw new InvalidOperationException(WeixinManagerResource.Get(
                        "OpenPlatform.VerifyTicketRequired",
                        "A verified component VerifyTicket has not been received yet."));
                }

                cancellationToken.ThrowIfCancellationRequested();
                var componentAccessToken = await GetComponentAccessTokenAsync(
                    account,
                    componentVerifyTicket).ConfigureAwait(false);
                var response = await ComponentApi.GetAuthorizerInfoAsync(
                    componentAccessToken,
                    account.ComponentAppId,
                    authorizer.AuthorizerAppId).ConfigureAwait(false);
                var payload = ToPayload(response);
                EnsureSuccess(payload, "The authorizer information request failed.");
                var authorizerInfo = payload["authorizer_info"] as JObject
                    ?? throw new InvalidOperationException(
                        "The authorizer information response was incomplete.");
                var authorizationInfo = payload["authorization_info"] as JObject;
                var saved = await _authorizers.UpdateInfoAsync(
                    account.Id,
                    authorizer.AuthorizerAppId,
                    authorizerInfo.Value<string>("nick_name"),
                    authorizerInfo.Value<string>("principal_name"),
                    authorizerInfo["service_type_info"]?.ToString(),
                    authorizationInfo?["func_info"]?.ToString()).ConfigureAwait(false);
                await _audit.RecordAsync(
                    account.Id,
                    PlatformType.Open,
                    operatorName,
                    "open-platform.authorizer-info",
                    true,
                    $"authorizer:{saved.AuthorizerAppId}").ConfigureAwait(false);
                return ToAuthorizerInfoResult(saved);
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(
                    account.Id,
                    operatorName,
                    "open-platform.authorizer-info",
                    ex).ConfigureAwait(false);
                throw;
            }
        }

        public async Task<WeixinOpenPlatformAuthorizerRefreshResult> RefreshAuthorizerAsync(
            int accountId,
            int authorizerId,
            string operatorName,
            CancellationToken cancellationToken = default)
        {
            var account = await GetConfiguredAccountAsync(accountId).ConfigureAwait(false);
            try
            {
                var authorizer = await GetAuthorizerForOperationAsync(
                        account.Id,
                        authorizerId)
                    .ConfigureAwait(false);
                var componentVerifyTicket = _accounts.GetComponentVerifyTicket(account);
                if (string.IsNullOrWhiteSpace(componentVerifyTicket))
                {
                    throw new InvalidOperationException(WeixinManagerResource.Get(
                        "OpenPlatform.VerifyTicketRequired",
                        "A verified component VerifyTicket has not been received yet."));
                }

                cancellationToken.ThrowIfCancellationRequested();
                var componentAccessToken = await GetComponentAccessTokenAsync(
                    account,
                    componentVerifyTicket).ConfigureAwait(false);
                var saved = await RefreshAuthorizerTokenAsync(
                    account,
                    componentAccessToken,
                    authorizer,
                    null,
                    cancellationToken).ConfigureAwait(false);
                await _audit.RecordAsync(
                    account.Id,
                    PlatformType.Open,
                    operatorName,
                    "open-platform.authorizer-refresh",
                    true,
                    $"authorizer:{saved.AuthorizerAppId}").ConfigureAwait(false);
                return saved;
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(
                    account.Id,
                    operatorName,
                    "open-platform.authorizer-refresh",
                    ex).ConfigureAwait(false);
                throw;
            }
        }

        public async Task<WeixinOpenPlatformCallbackResult> ReceiveCallbackAsync(
            int accountId,
            string timestamp,
            string nonce,
            string msgSignature,
            string body,
            string operatorName,
            CancellationToken cancellationToken = default)
        {
            var account = await GetConfiguredAccountAsync(accountId).ConfigureAwait(false);
            ValidateEncryptedCallbackArguments(timestamp, nonce, msgSignature, body);
            if (Encoding.UTF8.GetByteCount(body) > MaximumCallbackBodyBytes)
            {
                throw new InvalidOperationException("The Open Platform callback body is too large.");
            }

            var token = _accounts.Unprotect(account.ComponentTokenProtected);
            var encodingAesKey = _accounts.Unprotect(account.ComponentEncodingAESKeyProtected);
            if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(encodingAesKey))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "OpenPlatform.CallbackConnectionRequired",
                    "Configure the component callback Token and EncodingAESKey first."));
            }

            try
            {
                await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(body));
                var postModel = new PostModel
                {
                    AppId = account.ComponentAppId,
                    Token = token,
                    EncodingAESKey = encodingAesKey,
                    Timestamp = timestamp,
                    Nonce = nonce,
                    Msg_Signature = msgSignature,
                    Encrypt_Type = "aes"
                };
                var handler = new CallbackMessageHandler(stream, postModel);
                if (handler.CancelExecute || handler.RequestMessage == null)
                {
                    throw new InvalidOperationException(
                        WeixinManagerResource.Get(
                            "OpenPlatform.CallbackSignatureInvalid",
                            "The Open Platform callback signature or encryption was invalid."));
                }

                var request = handler.RequestMessage as OpenRequestMessageBase
                    ?? throw new InvalidOperationException(
                        "The Open Platform callback message type was invalid.");
                if (!string.Equals(request.AppId, account.ComponentAppId,
                        StringComparison.Ordinal))
                {
                    throw new InvalidOperationException(
                        "The callback AppId did not match the configured component AppId.");
                }

                var result = await HandleCallbackMessageAsync(
                    account,
                    request,
                    operatorName,
                    cancellationToken).ConfigureAwait(false);
                await _audit.RecordAsync(
                    account.Id,
                    PlatformType.Open,
                    operatorName,
                    "open-platform.callback",
                    true,
                    $"type:{result.InfoType}").ConfigureAwait(false);
                return result;
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(
                    account.Id,
                    operatorName,
                    "open-platform.callback",
                    ex).ConfigureAwait(false);
                throw;
            }
        }

        public async Task<string> VerifyCallbackAsync(
            int accountId,
            string timestamp,
            string nonce,
            string msgSignature,
            string echostr,
            string operatorName)
        {
            var account = await GetConfiguredAccountAsync(accountId).ConfigureAwait(false);
            ValidateEncryptedCallbackArguments(timestamp, nonce, msgSignature, echostr);
            if (echostr.Contains("]]>", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("The callback verification value is invalid.");
            }

            var token = _accounts.Unprotect(account.ComponentTokenProtected);
            var encodingAesKey = _accounts.Unprotect(account.ComponentEncodingAESKeyProtected);
            if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(encodingAesKey))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "OpenPlatform.CallbackConnectionRequired",
                    "Configure the component callback Token and EncodingAESKey first."));
            }

            try
            {
                var encryptedXml = new XDocument(
                    new XElement("xml", new XElement("Encrypt", new XCData(echostr))))
                    .ToString(SaveOptions.DisableFormatting);
                var decrypted = string.Empty;
                var result = new WXBizMsgCrypt(token, encodingAesKey, account.ComponentAppId)
                    .DecryptMsg(msgSignature, timestamp, nonce, encryptedXml, ref decrypted);
                if (result != 0 || string.IsNullOrWhiteSpace(decrypted))
                {
                    throw new InvalidOperationException(
                        WeixinManagerResource.Get(
                            "OpenPlatform.CallbackSignatureInvalid",
                            "The Open Platform callback signature or encryption was invalid."));
                }

                await _audit.RecordAsync(
                    account.Id,
                    PlatformType.Open,
                    operatorName,
                    "open-platform.callback-verification",
                    true,
                    "handshake").ConfigureAwait(false);
                return decrypted;
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(
                    account.Id,
                    operatorName,
                    "open-platform.callback-verification",
                    ex).ConfigureAwait(false);
                throw;
            }
        }

        public async Task<WeixinOpenPlatformRefreshResult> RefreshAuthorizersAsync(
            int accountId,
            string operatorName,
            CancellationToken cancellationToken = default)
        {
            var account = await GetConfiguredAccountAsync(accountId).ConfigureAwait(false);
            var componentVerifyTicket = _accounts.GetComponentVerifyTicket(account);
            if (string.IsNullOrWhiteSpace(componentVerifyTicket))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "OpenPlatform.VerifyTicketRequired",
                    "A verified component VerifyTicket has not been received yet."));
            }

            try
            {
                var componentAccessToken = await GetComponentAccessTokenAsync(
                    account,
                    componentVerifyTicket).ConfigureAwait(false);
                var listed = await GetAuthorizerListAsync(
                    account,
                    componentAccessToken,
                    cancellationToken).ConfigureAwait(false);
                var refreshed = 0;
                var failures = new List<string>();
                var listedAppIds = new HashSet<string>(StringComparer.Ordinal);

                foreach (var authorizer in listed)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var appId = authorizer.authorizer_appid?.Trim();
                    var refreshToken = authorizer.refresh_token?.Trim();
                    if (string.IsNullOrWhiteSpace(appId) || string.IsNullOrWhiteSpace(refreshToken))
                    {
                        failures.Add("The authorizer list contained an incomplete entry.");
                        continue;
                    }

                    listedAppIds.Add(appId);
                    var existing = await _authorizers.GetAsync(account.Id, appId)
                        .ConfigureAwait(false);
                    if (existing == null)
                    {
                        existing = await _authorizers.SaveAuthorizationAsync(
                            account.Id,
                            appId,
                            refreshToken,
                            null,
                            null,
                            null,
                            null,
                            null,
                            null).ConfigureAwait(false);
                    }

                    try
                    {
                        await RefreshAuthorizerTokenAsync(
                            account,
                            componentAccessToken,
                            existing,
                            refreshToken,
                            cancellationToken).ConfigureAwait(false);
                        refreshed++;
                    }
                    catch (Exception ex)
                    {
                        failures.Add($"{appId}: {GetFailureCode(ex)}");
                    }
                }

                if (failures.Count > 0)
                {
                    throw new WeixinOpenPlatformRefreshException(
                        listed.Count,
                        refreshed,
                        failures);
                }

                var stored = await _authorizers.GetEnabledAsync(account.Id).ConfigureAwait(false);
                foreach (var item in stored.Where(z => !listedAppIds.Contains(z.AuthorizerAppId)))
                {
                    await _authorizers.DisableAsync(account.Id, item.AuthorizerAppId)
                        .ConfigureAwait(false);
                }

                var result = new WeixinOpenPlatformRefreshResult(
                    account.Id,
                    listed.Count,
                    refreshed,
                    DateTimeOffset.UtcNow);
                await _audit.RecordAsync(
                    account.Id,
                    PlatformType.Open,
                    operatorName,
                    "open-platform.authorizer-refresh",
                    true,
                    $"listed:{result.ListedCount};refreshed:{result.RefreshedCount}").ConfigureAwait(false);
                return result;
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(
                    account.Id,
                    operatorName,
                    "open-platform.authorizer-refresh",
                    ex).ConfigureAwait(false);
                throw;
            }
        }

        private async Task<WeixinOpenPlatformCallbackResult> HandleCallbackMessageAsync(
            WeixinPlatformAccount account,
            OpenRequestMessageBase request,
            string operatorName,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            switch (request.InfoType)
            {
                case RequestInfoType.component_verify_ticket:
                    var ticketMessage = request as RequestMessageComponentVerifyTicket;
                    var ticket = WeixinOpenPlatformCallbackValidation.RequireVerifyTicket(
                        ticketMessage?.ComponentVerifyTicket);
                    var savedAccount = await _accounts.SaveComponentVerifyTicketAsync(
                        account.Id,
                        ticket).ConfigureAwait(false);
                    return new WeixinOpenPlatformCallbackResult(
                        savedAccount.Id,
                        request.InfoType.ToString(),
                        null,
                        savedAccount.ComponentVerifyTicketReceivedAt.Value);

                case RequestInfoType.authorized:
                case RequestInfoType.updateauthorized:
                    var authorizationMessage = request as RequestMessageAuthorized;
                    var updateAuthorizationMessage = request as RequestMessageUpdateAuthorized;
                    var authorizerAppIdFromCallback = authorizationMessage?.AuthorizerAppid
                        ?? updateAuthorizationMessage?.AuthorizerAppid;
                    var authorizationCodeFromCallback = authorizationMessage?.AuthorizationCode
                        ?? updateAuthorizationMessage?.AuthorizationCode;
                    var authorizationCodeExpiredAt = authorizationMessage?.AuthorizationCodeExpiredTime
                        ?? updateAuthorizationMessage?.AuthorizationCodeExpiredTime
                        ?? default;
                    if (string.IsNullOrWhiteSpace(authorizerAppIdFromCallback))
                    {
                        throw new InvalidOperationException(
                            "The authorization callback did not contain an authorizer AppId.");
                    }
                    if (authorizationCodeExpiredAt != default
                        && authorizationCodeExpiredAt <= DateTimeOffset.UtcNow)
                    {
                        throw new InvalidOperationException(
                            "The authorization callback code has expired.");
                    }

                    var authorizationResult = await CompleteAuthorizationAsync(
                        account.Id,
                        authorizationCodeFromCallback,
                        operatorName).ConfigureAwait(false);
                    if (!string.Equals(
                            authorizationResult.AuthorizerAppId,
                            authorizerAppIdFromCallback,
                            StringComparison.Ordinal))
                    {
                        throw new InvalidOperationException(
                            "The authorization callback AppId did not match QueryAuth.");
                    }
                    return new WeixinOpenPlatformCallbackResult(
                        account.Id,
                        request.InfoType.ToString(),
                        authorizationResult.AuthorizerAppId,
                        authorizationResult.LastSyncedAt);

                case RequestInfoType.unauthorized:
                    var unauthorizedMessage = request as RequestMessageUnauthorized;
                    var authorizerAppId = unauthorizedMessage?.AuthorizerAppid?.Trim();
                    if (string.IsNullOrWhiteSpace(authorizerAppId))
                    {
                        throw new InvalidOperationException(
                            "The unauthorized callback did not contain an authorizer AppId.");
                    }

                    // Senparc.Weixin.Open 4.25 has no provider-side revoke API;
                    // this verified callback is the authoritative revoke signal.
                    var disabled = await _authorizers.DisableAsync(account.Id, authorizerAppId)
                        .ConfigureAwait(false);
                    await _audit.RecordAsync(
                        account.Id,
                        PlatformType.Open,
                        operatorName,
                        "open-platform.authorizer-revoked",
                        disabled,
                        $"authorizer:{authorizerAppId};stored:{disabled}",
                        disabled ? null : "AUTHORIZER_NOT_REGISTERED").ConfigureAwait(false);
                    return new WeixinOpenPlatformCallbackResult(
                        account.Id,
                        request.InfoType.ToString(),
                        authorizerAppId,
                        DateTime.UtcNow);

                default:
                    throw new InvalidOperationException(
                        $"The Open Platform callback type '{request.InfoType}' is not supported.");
            }
        }

        private async Task<WeixinOpenPlatformAuthorizerResult> SaveAuthorizationInfoAsync(
            WeixinPlatformAccount account,
            QueryAuthResult queryResult,
            string operatorName,
            string auditAction)
        {
            var payload = ToPayload(queryResult);
            EnsureSuccess(payload, "The authorizer authorization request failed.");
            var authorizationInfo = payload["authorization_info"] as JObject
                ?? throw new InvalidOperationException("The authorization_info payload was empty.");
            var authorizerAppId = authorizationInfo.Value<string>("authorizer_appid");
            var refreshToken = authorizationInfo.Value<string>("authorizer_refresh_token");
            var accessToken = authorizationInfo.Value<string>("authorizer_access_token");
            var expiresIn = authorizationInfo.Value<int?>("expires_in");
            if (string.IsNullOrWhiteSpace(authorizerAppId)
                || string.IsNullOrWhiteSpace(refreshToken)
                || string.IsNullOrWhiteSpace(accessToken)
                || !expiresIn.HasValue
                || expiresIn.Value <= 0)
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
                auditAction,
                true,
                $"authorizer:{authorizerAppId}").ConfigureAwait(false);
            return new WeixinOpenPlatformAuthorizerResult(
                saved.Id,
                saved.AuthorizerAppId,
                saved.NickName,
                saved.LastSyncedAt ?? DateTime.UtcNow);
        }

        private async Task<WeixinOpenPlatformAuthorizer> GetAuthorizerForOperationAsync(
            int accountId,
            int authorizerId)
        {
            if (authorizerId <= 0)
            {
                throw new InvalidOperationException("A valid authorizer id is required.");
            }

            return await _authorizers.GetByIdAsync(accountId, authorizerId)
                       .ConfigureAwait(false)
                   ?? throw new InvalidOperationException(
                       "The authorized app was not found or has already been revoked.");
        }

        private async Task<WeixinOpenPlatformAuthorizerRefreshResult> RefreshAuthorizerTokenAsync(
            WeixinPlatformAccount account,
            string componentAccessToken,
            WeixinOpenPlatformAuthorizer authorizer,
            string refreshTokenOverride,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var refreshToken = string.IsNullOrWhiteSpace(refreshTokenOverride)
                ? _authorizers.UnprotectRefreshToken(authorizer)
                : refreshTokenOverride.Trim();
            if (string.IsNullOrWhiteSpace(refreshToken))
            {
                throw new InvalidOperationException(
                    "The authorizer refresh token could not be read.");
            }

            var tokenResult = await ComponentApi.ApiAuthorizerTokenAsync(
                componentAccessToken,
                account.ComponentAppId,
                authorizer.AuthorizerAppId,
                refreshToken).ConfigureAwait(false);
            var tokenPayload = ToPayload(tokenResult);
            EnsureSuccess(tokenPayload, "The authorizer token refresh failed.");
            var accessToken = tokenPayload.Value<string>("authorizer_access_token");
            var rotatedRefreshToken = tokenPayload.Value<string>("authorizer_refresh_token");
            var expiresIn = tokenPayload.Value<int?>("expires_in");
            if (string.IsNullOrWhiteSpace(accessToken)
                || !expiresIn.HasValue
                || expiresIn.Value <= 0)
            {
                throw new InvalidOperationException(
                    "The authorizer token refresh response was incomplete.");
            }

            var saved = await _authorizers.UpdateTokensAsync(
                account.Id,
                authorizer.AuthorizerAppId,
                string.IsNullOrWhiteSpace(rotatedRefreshToken)
                    ? refreshToken
                    : rotatedRefreshToken,
                accessToken,
                DateTime.UtcNow.AddSeconds(expiresIn.Value)).ConfigureAwait(false);
            return new WeixinOpenPlatformAuthorizerRefreshResult(
                saved.Id,
                saved.AuthorizerAppId,
                saved.NickName,
                saved.AccessTokenExpiresAt,
                saved.LastSyncedAt ?? DateTime.UtcNow);
        }

        private static WeixinOpenPlatformAuthorizerInfoResult ToAuthorizerInfoResult(
            WeixinOpenPlatformAuthorizer authorizer)
            => new(
                authorizer.Id,
                authorizer.AuthorizerAppId,
                authorizer.NickName,
                authorizer.PrincipalName,
                authorizer.ServiceTypeInfo,
                authorizer.FuncInfoJson,
                authorizer.AccessTokenExpiresAt,
                authorizer.LastSyncedAt ?? DateTime.UtcNow);

        private async Task<List<AuthorizerAccountInfo>> GetAuthorizerListAsync(
            WeixinPlatformAccount account,
            string componentAccessToken,
            CancellationToken cancellationToken)
        {
            var result = new List<AuthorizerAccountInfo>();
            var offset = 0;
            var total = int.MaxValue;
            while (offset < total)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var response = await ComponentApi.GetAuthorizerListAsync(
                    account.ComponentAppId,
                    componentAccessToken,
                    offset,
                    AuthorizerPageSize).ConfigureAwait(false);
                if (response == null)
                {
                    throw new InvalidOperationException(
                        "The authorizer list response was empty.");
                }
                var payload = ToPayload(response);
                EnsureSuccess(payload, "The authorizer list request failed.");
                var totalValue = payload["total_count"];
                if (totalValue == null
                    || !int.TryParse(totalValue.ToString(), out total)
                    || total < 0
                    || total > MaximumAuthorizers)
                {
                    throw new InvalidOperationException(
                        "The authorizer list response did not contain a valid total count.");
                }
                var page = response.list ?? new List<AuthorizerAccountInfo>();
                result.AddRange(page);
                if (result.Count > MaximumAuthorizers
                    || result.Count > total
                    || page.Count > AuthorizerPageSize
                    || page.Count == 0 && offset < total)
                {
                    throw new InvalidOperationException(
                        "The authorizer list exceeded the configured safety limit.");
                }
                offset += page.Count;
                if (page.Count < AuthorizerPageSize && offset < total)
                {
                    throw new InvalidOperationException(
                        "The authorizer list response was incomplete.");
                }
            }
            return result;
        }

        private async Task<WeixinPlatformAccount> GetConfiguredAccountAsync(int accountId)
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
            if (string.IsNullOrWhiteSpace(account.ComponentAppId)
                || string.IsNullOrWhiteSpace(
                    _accounts.Unprotect(account.ComponentSecretProtected)))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "OpenPlatform.ConnectionRequired",
                    "Configure the component AppId and secret first."));
            }
            return account;
        }

        private async Task<string> GetComponentAccessTokenAsync(
            WeixinPlatformAccount account,
            string componentVerifyTicket)
        {
            var componentSecret = _accounts.Unprotect(account.ComponentSecretProtected);
            var result = await ComponentApi.GetComponentAccessTokenAsync(
                account.ComponentAppId,
                componentSecret,
                componentVerifyTicket.Trim()).ConfigureAwait(false);
            var payload = ToPayload(result);
            EnsureSuccess(payload, "The component access token request failed.");
            return payload.Value<string>("component_access_token")
                ?? throw new InvalidOperationException("The component access token was empty.");
        }

        private string CreateAuthorizationState(int accountId)
            => _stateProtector.Protect(
                $"{accountId}|{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}|{Guid.NewGuid():N}");

        public bool ValidateAuthorizationState(int accountId, string state)
        {
            if (string.IsNullOrWhiteSpace(state))
            {
                return false;
            }
            try
            {
                var parts = _stateProtector.Unprotect(state).Split('|');
                if (parts.Length != 3
                    || !int.TryParse(parts[0], out var stateAccountId)
                    || !long.TryParse(parts[1], out var issuedAt)
                    || string.IsNullOrWhiteSpace(parts[2]))
                {
                    return false;
                }
                var age = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - issuedAt;
                return stateAccountId == accountId
                    && age >= 0
                    && age <= StateLifetimeSeconds;
            }
            catch
            {
                return false;
            }
        }

        private async Task RecordFailureAsync(
            int accountId,
            string operatorName,
            string action,
            Exception exception)
        {
            await _audit.RecordAsync(
                accountId,
                PlatformType.Open,
                operatorName,
                action,
                false,
                exception is WeixinOpenPlatformRefreshException
                    ? exception.Message
                    : "Open Platform credential operation failed.").ConfigureAwait(false);
        }

        private static string GetFailureCode(Exception exception)
            => exception is InvalidOperationException
                ? "REMOTE_OPERATION_FAILED"
                : "OPERATION_FAILED";

        private static Uri ValidateRedirectUrl(string redirectUrl)
        {
            if (!Uri.TryCreate(redirectUrl, UriKind.Absolute, out var callback)
                || (callback.Scheme != Uri.UriSchemeHttp
                    && callback.Scheme != Uri.UriSchemeHttps)
                || !string.IsNullOrWhiteSpace(callback.Fragment)
                || callback.UserInfo.Length > 0
                || HasQueryParameter(callback, "state"))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "OpenPlatform.RedirectUrlInvalid",
                    "The redirect URL must be an absolute HTTP or HTTPS URL."));
            }
            return callback;
        }

        private static bool HasQueryParameter(Uri uri, string name)
            => uri.Query.TrimStart('?')
                .Split('&', StringSplitOptions.RemoveEmptyEntries)
                .Select(z => z.Split('=', 2)[0])
                .Any(z => string.Equals(
                    Uri.UnescapeDataString(z),
                    name,
                    StringComparison.OrdinalIgnoreCase));

        private static Uri AddQueryParameter(Uri uri, string key, string value)
        {
            var builder = new UriBuilder(uri);
            var query = builder.Query.TrimStart('?');
            var separator = string.IsNullOrEmpty(query) ? string.Empty : "&";
            builder.Query = $"{query}{separator}{Uri.EscapeDataString(key)}={Uri.EscapeDataString(value)}";
            return builder.Uri;
        }

        private static void ValidateEncryptedCallbackArguments(
            string timestamp,
            string nonce,
            string signature,
            string body)
        {
            if (string.IsNullOrWhiteSpace(timestamp)
                || timestamp.Length > 32
                || string.IsNullOrWhiteSpace(nonce)
                || nonce.Length > 128
                || string.IsNullOrWhiteSpace(signature)
                || signature.Length > 128
                || string.IsNullOrWhiteSpace(body))
            {
                throw new InvalidOperationException(
                    WeixinManagerResource.Get(
                        "OpenPlatform.CallbackDataInvalid",
                        "The Open Platform callback data is incomplete."));
            }
        }

        private static JObject ToPayload(object result)
            => JObject.Parse(Newtonsoft.Json.JsonConvert.SerializeObject(result));

        internal static QueryAuthRequest BuildQueryAuthRequest(
            string componentAppId,
            string componentAccessToken,
            string authorizationCode)
            => new(componentAppId, componentAccessToken, authorizationCode);

        private static void EnsureSuccess(JObject payload, string fallback)
        {
            var errorCode = payload["errcode"]?.Value<int>() ?? 0;
            if (errorCode != 0)
            {
                throw new InvalidOperationException(
                    payload.Value<string>("errmsg") ?? fallback);
            }
        }

        private sealed class CallbackMessageHandler : ThirdPartyMessageHandler
        {
            public CallbackMessageHandler(Stream inputStream, PostModel postModel)
                : base(inputStream, postModel)
            {
            }
        }
    }

    public static class WeixinOpenPlatformCallbackValidation
    {
        public static string RequireVerifyTicket(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException("The component VerifyTicket was empty.");
            }
            var trimmed = value.Trim();
            if (trimmed.Length > 4000)
            {
                throw new InvalidOperationException("The component VerifyTicket is too long.");
            }
            return trimmed;
        }

        public static string RequireAuthorizationCode(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException("The authorization code was empty.");
            }
            var trimmed = value.Trim();
            if (trimmed.Length > 512)
            {
                throw new InvalidOperationException("The authorization code is too long.");
            }
            return trimmed;
        }
    }

    public sealed class WeixinOpenPlatformRefreshException : InvalidOperationException
    {
        public WeixinOpenPlatformRefreshException(
            int listedCount,
            int refreshedCount,
            IReadOnlyList<string> failures)
            : base($"Authorizer refresh completed with {failures.Count} failure(s); "
                + $"listed={listedCount}; refreshed={refreshedCount}.")
        {
            ListedCount = listedCount;
            RefreshedCount = refreshedCount;
            Failures = failures;
        }

        public int ListedCount { get; }
        public int RefreshedCount { get; }
        public IReadOnlyList<string> Failures { get; }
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

    public sealed record WeixinOpenPlatformCallbackResult(
        int AccountId,
        string InfoType,
        string AuthorizerAppId,
        DateTime LastSyncedAt);

    public sealed record WeixinOpenPlatformRefreshResult(
        int AccountId,
        int ListedCount,
        int RefreshedCount,
        DateTimeOffset CompletedAt);

    public sealed record WeixinOpenPlatformAuthorizerInfoResult(
        int Id,
        string AuthorizerAppId,
        string NickName,
        string PrincipalName,
        string ServiceTypeInfo,
        string FuncInfoJson,
        DateTime? AccessTokenExpiresAt,
        DateTime LastSyncedAt);

    public sealed record WeixinOpenPlatformAuthorizerRefreshResult(
        int Id,
        string AuthorizerAppId,
        string NickName,
        DateTime? AccessTokenExpiresAt,
        DateTime LastSyncedAt);

    internal sealed record QueryAuthRequest(
        string ComponentAppId,
        string ComponentAccessToken,
        string AuthorizationCode);
}

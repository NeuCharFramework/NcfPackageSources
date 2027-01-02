/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinMiniProgramReleaseService.cs
    File description: Mini Program template, review and release workflows.

    Created by: Senparc - 20261226

    Modified by: Senparc - 20261231
    Change description: v1.1.2-preview.12 Preserve exact audit IDs and reject ambiguous approvals.

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using Newtonsoft.Json.Linq;
using Senparc.Weixin;
using Senparc.Weixin.Open.ComponentAPIs;
using Senparc.Weixin.Open.WxaAPIs;
using Senparc.Weixin.Open.WxaAPIs.Code;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    public sealed class WeixinMiniProgramReleaseService
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinOpenPlatformAuthorizerService _authorizers;
        private readonly WeixinAuditLogService _audit;

        public WeixinMiniProgramReleaseService(
            WeixinPlatformAccountService accounts,
            WeixinOpenPlatformAuthorizerService authorizers,
            WeixinAuditLogService audit)
        {
            _accounts = accounts;
            _authorizers = authorizers;
            _audit = audit;
        }

        public async Task<JObject> GetTemplateListAsync(
            int accountId,
            string componentVerifyTicket,
            string operatorName)
        {
            var account = await GetOpenAccountAsync(accountId).ConfigureAwait(false);
            try
            {
                var componentAccessToken = await GetComponentAccessTokenAsync(account, componentVerifyTicket);
                var payload = ToPayload(await CodeTemplateApi.GetTemplateListAsync(componentAccessToken));
                EnsureSuccess(payload, "The Mini Program template list request failed.");
                await _audit.RecordAsync(
                    account.Id,
                    PlatformType.Open,
                    operatorName,
                    "mini-program.template-list",
                    true,
                    "template-list").ConfigureAwait(false);
                return payload;
            }
            catch (Exception ex)
            {
                await _audit.RecordAsync(
                    account.Id,
                    PlatformType.Open,
                    operatorName,
                    "mini-program.template-list",
                    false,
                    ex.Message).ConfigureAwait(false);
                throw;
            }
        }

        public async Task<JObject> CommitAsync(
            int accountId,
            int authorizerId,
            string componentVerifyTicket,
            int templateId,
            string extJson,
            string userVersion,
            string userDescription,
            string operatorName)
        {
            if (templateId <= 0)
            {
                throw new InvalidOperationException("A valid template ID is required.");
            }
            if (string.IsNullOrWhiteSpace(userVersion))
            {
                throw new InvalidOperationException("A Mini Program version is required.");
            }
            if (!string.IsNullOrWhiteSpace(extJson))
            {
                try
                {
                    JToken.Parse(extJson);
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException("The ext_json value is not valid JSON.", ex);
                }
            }

            var account = await GetOpenAccountAsync(accountId).ConfigureAwait(false);
            var authorizer = await _authorizers.GetObjectAsync(
                z => z.Id == authorizerId
                     && z.PlatformAccountId == accountId
                     && z.Enabled).ConfigureAwait(false);
            if (authorizer == null)
            {
                throw new InvalidOperationException("The selected authorized Mini Program was not found.");
            }

            try
            {
                var componentAccessToken = await GetComponentAccessTokenAsync(account, componentVerifyTicket);
                var authorizerToken = await RefreshAuthorizerTokenAsync(
                    account,
                    componentAccessToken,
                    authorizer);
                await SaveRefreshedTokenAsync(authorizer, authorizerToken).ConfigureAwait(false);
                var payload = ToPayload(await CodeApi.CommitAsync(
                    authorizerToken.AccessToken,
                    templateId,
                    extJson ?? string.Empty,
                    userVersion.Trim(),
                    userDescription ?? string.Empty));
                EnsureSuccess(payload, "The Mini Program version commit failed.");
                await _audit.RecordAsync(
                    account.Id,
                    PlatformType.Open,
                    operatorName,
                    "mini-program.commit",
                    true,
                    $"authorizer:{authorizer.AuthorizerAppId};template:{templateId};version:{userVersion.Trim()}")
                    .ConfigureAwait(false);
                return payload;
            }
            catch (Exception ex)
            {
                await _audit.RecordAsync(
                    account.Id,
                    PlatformType.Open,
                    operatorName,
                    "mini-program.commit",
                    false,
                    ex.Message).ConfigureAwait(false);
                throw;
            }
        }

        public Task<JObject> GetReviewOptionsAsync(int accountId, int authorizerId, string operatorName)
            => ExecuteAuthorizedAsync(accountId, authorizerId, null, operatorName, "mini-program.review-options",
                async token =>
                {
                    var pages = await CodeApi.GetPageAsync(token);
                    EnsureSuccess(ToPayload(pages), "Unable to load review pages.");
                    var categories = await CodeApi.GetCategoryAsync(token);
                    EnsureSuccess(ToPayload(categories), "Unable to load review categories.");
                    return new { pages = pages.page_list, categories = categories.category_list };
                });

        public async Task<JObject> SubmitAuditAsync(
            int accountId,
            int authorizerId,
            string componentVerifyTicket,
            string pageAddress,
            string firstClass,
            string secondClass,
            string thirdClass,
            string operatorName, int firstId, int secondId, int thirdId, string title)
        {
            var account = await GetOpenAccountAsync(accountId).ConfigureAwait(false);
            var authorizer = await GetAuthorizerAsync(accountId, authorizerId).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(pageAddress) || string.IsNullOrWhiteSpace(title) || title.Trim().Length > 32
                || firstId <= 0 || secondId <= 0 || thirdId < 0
                || string.IsNullOrWhiteSpace(firstClass) || string.IsNullOrWhiteSpace(secondClass))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get("MiniProgram.ReviewFields", "Choose a page and category and enter a title."));
            }

            try
            {
                var componentAccessToken = await GetComponentAccessTokenAsync(account, componentVerifyTicket);
                var authorizerToken = await RefreshAuthorizerTokenAsync(
                    account,
                    componentAccessToken,
                    authorizer);
                await SaveRefreshedTokenAsync(authorizer, authorizerToken).ConfigureAwait(false);
                var page = new SubmitAuditPageInfo
                {
                    address = pageAddress.Trim(),
                    title = title.Trim(),
                    first_id = firstId,
                    second_id = secondId,
                    third_id = thirdId,
                    first_class = firstClass?.Trim(),
                    second_class = secondClass?.Trim(),
                    third_class = thirdClass?.Trim()
                };
                var payload = ToPayload(await CodeApi.SubmitAuditAsync(
                    authorizerToken.AccessToken,
                    new List<SubmitAuditPageInfo> { page }));
                EnsureSuccess(payload, "The Mini Program review submission failed.");
                NormalizeAuditId(payload);
                await _audit.RecordAsync(
                    account.Id,
                    PlatformType.Open,
                    operatorName,
                    "mini-program.submit-audit",
                    true,
                    $"authorizer:{authorizer.AuthorizerAppId};page:{pageAddress.Trim()}")
                    .ConfigureAwait(false);
                return payload;
            }
            catch (Exception ex)
            {
                await _audit.RecordAsync(
                    account.Id,
                    PlatformType.Open,
                    operatorName,
                    "mini-program.submit-audit",
                    false,
                    ex.Message).ConfigureAwait(false);
                throw;
            }
        }

        public async Task<JObject> GetLatestAuditStatusAsync(
            int accountId,
            int authorizerId,
            string componentVerifyTicket,
            string operatorName)
        {
            var account = await GetOpenAccountAsync(accountId).ConfigureAwait(false);
            var authorizer = await GetAuthorizerAsync(accountId, authorizerId).ConfigureAwait(false);
            try
            {
                var componentAccessToken = await GetComponentAccessTokenAsync(account, componentVerifyTicket);
                var authorizerToken = await RefreshAuthorizerTokenAsync(
                    account,
                    componentAccessToken,
                    authorizer);
                await SaveRefreshedTokenAsync(authorizer, authorizerToken).ConfigureAwait(false);
                var payload = ToPayload(await CodeApi.GetLatestAuditStatusAsync(authorizerToken.AccessToken));
                EnsureSuccess(payload, "The Mini Program review status request failed.");
                NormalizeAuditId(payload);
                await _audit.RecordAsync(
                    account.Id,
                    PlatformType.Open,
                    operatorName,
                    "mini-program.audit-status",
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
                    "mini-program.audit-status",
                    false,
                    ex.Message).ConfigureAwait(false);
                throw;
            }
        }

        public async Task<JObject> ReleaseAsync(
            int accountId,
            int authorizerId,
            string componentVerifyTicket,
            string operatorName,
            string auditId)
        {
            var account = await GetOpenAccountAsync(accountId).ConfigureAwait(false);
            var authorizer = await GetAuthorizerAsync(accountId, authorizerId).ConfigureAwait(false);
            try
            {
                var componentAccessToken = await GetComponentAccessTokenAsync(account, componentVerifyTicket);
                var authorizerToken = await RefreshAuthorizerTokenAsync(
                    account,
                    componentAccessToken,
                    authorizer);
                await SaveRefreshedTokenAsync(authorizer, authorizerToken).ConfigureAwait(false);
                await VerifyApprovalAsync(authorizerToken.AccessToken, auditId);
                var payload = ToPayload(await CodeApi.ReleaseAsync(authorizerToken.AccessToken));
                EnsureSuccess(payload, "The Mini Program release failed.");
                await _audit.RecordAsync(
                    account.Id,
                    PlatformType.Open,
                    operatorName,
                    "mini-program.release",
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
                    "mini-program.release",
                    false,
                    ex.Message).ConfigureAwait(false);
                throw;
            }
        }

        public Task<JObject> GetGrayReleasePlanAsync(
            int accountId,
            int authorizerId,
            string componentVerifyTicket,
            string operatorName)
            => ExecuteAuthorizedAsync(
                accountId,
                authorizerId,
                componentVerifyTicket,
                operatorName,
                "mini-program.gray-plan",
                async token => await CodeApi.GetGrayReleasePlanAsync(token));

        public Task<JObject> StartGrayReleaseAsync(
            int accountId,
            int authorizerId,
            string componentVerifyTicket,
            int grayPercentage,
            string operatorName,
            string auditId)
        {
            if (grayPercentage is < 1 or > 100)
            {
                throw new InvalidOperationException("Gray release percentage must be between 1 and 100.");
            }

            return ExecuteAuthorizedAsync(
                accountId,
                authorizerId,
                componentVerifyTicket,
                operatorName,
                "mini-program.gray-start",
                async token =>
                {
                    await VerifyApprovalAsync(token, auditId);
                    return await CodeApi.GrayReleaseAsync(token, grayPercentage);
                },
                $"percentage:{grayPercentage}");
        }

        private static async Task VerifyApprovalAsync(string token, string auditId)
        {
            var review = ToPayload(await CodeApi.GetLatestAuditStatusAsync(token));
            EnsureSuccess(review, "The Mini Program review status request failed.");
            RequireApproval(review, auditId);
        }

        internal static string NormalizeAuditId(JObject review)
        {
            var id = review?["auditid"];
            if (id?.Type is not (JTokenType.Integer or JTokenType.String)) return null;
            // Integer audit IDs can exceed JavaScript's safe integer range.
            var text = id.Value<string>();
            review["auditid"] = text;
            return text;
        }

        internal static void RequireApproval(JObject review, string auditId)
        {
            if (string.IsNullOrWhiteSpace(auditId) || review?["status"]?.Type != JTokenType.Integer ||
                review["status"].ToString() != "0" ||
                !string.Equals(NormalizeAuditId(review), auditId, StringComparison.Ordinal))
                throw new InvalidOperationException(WeixinManagerResource.Get("MiniProgram.RecheckAudit",
                    "Check the latest review status and confirm the approved review ID before releasing."));
        }

        public Task<JObject> RevertGrayReleaseAsync(
            int accountId,
            int authorizerId,
            string componentVerifyTicket,
            string operatorName)
            => ExecuteAuthorizedAsync(
                accountId,
                authorizerId,
                componentVerifyTicket,
                operatorName,
                "mini-program.gray-revert",
                async token => await CodeApi.RevertGrayReleaseAsync(token));

        private async Task<JObject> ExecuteAuthorizedAsync(
            int accountId,
            int authorizerId,
            string componentVerifyTicket,
            string operatorName,
            string action,
            Func<string, Task<object>> request,
            string detail = null)
        {
            var account = await GetOpenAccountAsync(accountId).ConfigureAwait(false);
            var authorizer = await GetAuthorizerAsync(accountId, authorizerId).ConfigureAwait(false);
            try
            {
                var componentAccessToken = await GetComponentAccessTokenAsync(account, componentVerifyTicket);
                var authorizerToken = await RefreshAuthorizerTokenAsync(account, componentAccessToken, authorizer);
                await SaveRefreshedTokenAsync(authorizer, authorizerToken).ConfigureAwait(false);
                var payload = ToPayload(await request(authorizerToken.AccessToken));
                EnsureSuccess(payload, "The Mini Program operation failed.");
                await _audit.RecordAsync(
                    account.Id,
                    PlatformType.Open,
                    operatorName,
                    action,
                    true,
                    $"authorizer:{authorizer.AuthorizerAppId};{detail ?? action}").ConfigureAwait(false);
                return payload;
            }
            catch (Exception ex)
            {
                await _audit.RecordAsync(
                    account.Id,
                    PlatformType.Open,
                    operatorName,
                    action,
                    false,
                    ex.Message).ConfigureAwait(false);
                throw;
            }
        }

        private async Task<WeixinPlatformAccount> GetOpenAccountAsync(int accountId)
        {
            var account = await _accounts.GetObjectAsync(
                z => z.Id == accountId && z.PlatformType == PlatformType.Open)
                .ConfigureAwait(false);
            if (account == null || !account.Enabled)
            {
                throw new InvalidOperationException("An enabled Open Platform account is required.");
            }
            if (string.IsNullOrWhiteSpace(account.ComponentAppId)
                || string.IsNullOrWhiteSpace(_accounts.Unprotect(account.ComponentSecretProtected)))
            {
                throw new InvalidOperationException("Configure the Open Platform component AppId and secret first.");
            }
            return account;
        }

        private async Task<WeixinOpenPlatformAuthorizer> GetAuthorizerAsync(
            int accountId, int authorizerId)
            => await _authorizers.GetObjectAsync(
                z => z.Id == authorizerId
                     && z.PlatformAccountId == accountId
                     && z.Enabled).ConfigureAwait(false)
                ?? throw new InvalidOperationException("The selected authorized Mini Program was not found.");

        private async Task<string> GetComponentAccessTokenAsync(
            WeixinPlatformAccount account,
            string componentVerifyTicket)
        {
            componentVerifyTicket = _accounts.GetComponentVerifyTicket(account) ?? componentVerifyTicket;
            if (string.IsNullOrWhiteSpace(componentVerifyTicket))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get("OpenPlatform.VerifyTicketRequired", "A verified component VerifyTicket has not been received yet."));
            }
            var result = await ComponentApi.GetComponentAccessTokenAsync(
                account.ComponentAppId,
                _accounts.Unprotect(account.ComponentSecretProtected),
                componentVerifyTicket.Trim());
            var payload = ToPayload(result);
            EnsureSuccess(payload, "The component access token request failed.");
            return payload.Value<string>("component_access_token")
                ?? throw new InvalidOperationException("The component access token was empty.");
        }

        private async Task<AuthorizerToken> RefreshAuthorizerTokenAsync(
            WeixinPlatformAccount account,
            string componentAccessToken,
            WeixinOpenPlatformAuthorizer authorizer)
        {
            var refreshToken = _authorizers.Unprotect(authorizer.AuthorizerRefreshTokenProtected);
            if (string.IsNullOrWhiteSpace(refreshToken))
            {
                throw new InvalidOperationException("The authorizer refresh token could not be read.");
            }
            var result = await ComponentApi.ApiAuthorizerTokenAsync(
                componentAccessToken,
                account.ComponentAppId,
                authorizer.AuthorizerAppId,
                refreshToken);
            var payload = ToPayload(result);
            EnsureSuccess(payload, "The authorizer token refresh failed.");
            var accessToken = payload.Value<string>("authorizer_access_token");
            var nextRefreshToken = payload.Value<string>("authorizer_refresh_token");
            if (string.IsNullOrWhiteSpace(accessToken) || string.IsNullOrWhiteSpace(nextRefreshToken))
            {
                throw new InvalidOperationException("The authorizer token refresh response was incomplete.");
            }
            return new AuthorizerToken(
                accessToken,
                nextRefreshToken,
                payload.Value<int?>("expires_in"));
        }

        private Task SaveRefreshedTokenAsync(
            WeixinOpenPlatformAuthorizer authorizer,
            AuthorizerToken token)
            => _authorizers.SaveAuthorizationAsync(
                authorizer.PlatformAccountId,
                authorizer.AuthorizerAppId,
                token.RefreshToken,
                token.AccessToken,
                token.ExpiresIn.HasValue
                    ? DateTime.UtcNow.AddSeconds(token.ExpiresIn.Value)
                    : null,
                authorizer.NickName,
                authorizer.PrincipalName,
                authorizer.ServiceTypeInfo,
                authorizer.FuncInfoJson);

        private static JObject ToPayload(object result)
            => JObject.Parse(Newtonsoft.Json.JsonConvert.SerializeObject(result));

        private static void EnsureSuccess(JObject payload, string fallback)
        {
            if ((payload["errcode"]?.Value<int>() ?? 0) != 0)
            {
                throw new InvalidOperationException(payload.Value<string>("errmsg") ?? fallback);
            }
        }

        private sealed record AuthorizerToken(
            string AccessToken,
            string RefreshToken,
            int? ExpiresIn);
    }
}

/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinOpenPlatformCodeTemplateService.cs
    File description: Manages Open Platform mini-program code templates.

    Created by: Senparc - 20261227

----------------------------------------------------------------*/

using Newtonsoft.Json.Linq;
using Senparc.Weixin;
using Senparc.Weixin.Open;
using Senparc.Weixin.Open.ComponentAPIs;
using Senparc.Weixin.Open.WxaAPIs;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services.OpenPlatform
{
    public sealed class WeixinOpenPlatformCodeTemplateService
    {
        private const int MaximumItems = 5000;

        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinAuditLogService _audit;

        public WeixinOpenPlatformCodeTemplateService(
            WeixinPlatformAccountService accounts,
            WeixinAuditLogService audit)
        {
            _accounts = accounts;
            _audit = audit;
        }

        public async Task<WeixinOpenPlatformCodeTemplateListResult> ListAsync(
            int accountId,
            string operatorName,
            CancellationToken cancellationToken = default)
        {
            var account = await GetConfiguredAccountAsync(accountId).ConfigureAwait(false);
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                var componentAccessToken = await GetComponentAccessTokenAsync(account)
                    .ConfigureAwait(false);
                var draftResponse = await CodeTemplateApi.GetTemplateDraftListAsync(
                    componentAccessToken).ConfigureAwait(false);
                EnsureSuccess(draftResponse, "The code template draft list request failed.");
                var templateResponse = await CodeTemplateApi.GetTemplateListAsync(
                    componentAccessToken).ConfigureAwait(false);
                EnsureSuccess(templateResponse, "The code template list request failed.");
                var drafts = draftResponse.draft_list ?? new List<DraftInfo>();
                var templates = templateResponse.template_list ?? new List<TemplateInfo>();
                EnsureBounded(drafts.Count, "draft");
                EnsureBounded(templates.Count, "template");

                cancellationToken.ThrowIfCancellationRequested();
                var result = new WeixinOpenPlatformCodeTemplateListResult(
                    account.Id,
                    drafts.Select(ToDraft).ToList(),
                    templates.Select(ToTemplate).ToList(),
                    DateTimeOffset.UtcNow);
                await _audit.RecordAsync(
                    account.Id,
                    PlatformType.Open,
                    operatorName,
                    "open-platform.code-template-list",
                    true,
                    $"drafts:{result.Drafts.Count};templates:{result.Templates.Count}")
                    .ConfigureAwait(false);
                return result;
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(
                    account.Id,
                    operatorName,
                    "open-platform.code-template-list",
                    ex).ConfigureAwait(false);
                throw;
            }
        }

        public async Task<WeixinOpenPlatformCodeTemplateMutationResult> AddAsync(
            int accountId,
            int draftId,
            string operatorName,
            CancellationToken cancellationToken = default)
        {
            var account = await GetConfiguredAccountAsync(accountId).ConfigureAwait(false);
            try
            {
                draftId = WeixinOpenPlatformCodeTemplateValidation.RequirePositiveId(
                    draftId,
                    nameof(draftId));
                cancellationToken.ThrowIfCancellationRequested();
                var componentAccessToken = await GetComponentAccessTokenAsync(account)
                    .ConfigureAwait(false);
                var draftResponse = await CodeTemplateApi.GetTemplateDraftListAsync(
                    componentAccessToken).ConfigureAwait(false);
                EnsureSuccess(draftResponse, "The code template draft list request failed.");
                var drafts = draftResponse.draft_list ?? new List<DraftInfo>();
                EnsureBounded(drafts.Count, "draft");
                if (!drafts
                    .Any(z => z.draft_id == draftId))
                {
                    throw new InvalidOperationException(
                        "The requested draft was not found in the current draft list.");
                }

                cancellationToken.ThrowIfCancellationRequested();
                var response = await CodeTemplateApi.AddToTemplateAsync(
                    componentAccessToken,
                    draftId).ConfigureAwait(false);
                EnsureSuccess(response, "The code template add request failed.");
                await _audit.RecordAsync(
                    account.Id,
                    PlatformType.Open,
                    operatorName,
                    "open-platform.code-template-add",
                    true,
                    $"draft:{draftId}").ConfigureAwait(false);
                return new WeixinOpenPlatformCodeTemplateMutationResult(
                    account.Id,
                    draftId,
                    "add",
                    DateTimeOffset.UtcNow);
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(
                    account.Id,
                    operatorName,
                    "open-platform.code-template-add",
                    ex,
                    $"draft:{draftId}").ConfigureAwait(false);
                throw;
            }
        }

        public async Task<WeixinOpenPlatformCodeTemplateMutationResult> DeleteAsync(
            int accountId,
            int templateId,
            string confirmation,
            string operatorName,
            CancellationToken cancellationToken = default)
        {
            var account = await GetConfiguredAccountAsync(accountId).ConfigureAwait(false);
            try
            {
                templateId = WeixinOpenPlatformCodeTemplateValidation.RequireDeleteConfirmation(
                    templateId,
                    confirmation);
                cancellationToken.ThrowIfCancellationRequested();
                var componentAccessToken = await GetComponentAccessTokenAsync(account)
                    .ConfigureAwait(false);
                var templateResponse = await CodeTemplateApi.GetTemplateListAsync(
                    componentAccessToken).ConfigureAwait(false);
                EnsureSuccess(templateResponse, "The code template list request failed.");
                var templates = templateResponse.template_list ?? new List<TemplateInfo>();
                EnsureBounded(templates.Count, "template");
                if (!templates
                    .Any(z => z.template_id == templateId))
                {
                    throw new InvalidOperationException(
                        "The requested template was not found in the current template list.");
                }

                cancellationToken.ThrowIfCancellationRequested();
                var response = await CodeTemplateApi.DeleteTemplateAsync(
                    componentAccessToken,
                    templateId).ConfigureAwait(false);
                EnsureSuccess(response, "The code template delete request failed.");
                await _audit.RecordAsync(
                    account.Id,
                    PlatformType.Open,
                    operatorName,
                    "open-platform.code-template-delete",
                    true,
                    $"template:{templateId}").ConfigureAwait(false);
                return new WeixinOpenPlatformCodeTemplateMutationResult(
                    account.Id,
                    templateId,
                    "delete",
                    DateTimeOffset.UtcNow);
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(
                    account.Id,
                    operatorName,
                    "open-platform.code-template-delete",
                    ex,
                    $"template:{templateId}").ConfigureAwait(false);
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
            WeixinPlatformAccount account)
        {
            var verifyTicket = _accounts.GetComponentVerifyTicket(account);
            if (string.IsNullOrWhiteSpace(verifyTicket))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "OpenPlatform.VerifyTicketRequired",
                    "A verified component VerifyTicket has not been received yet."));
            }

            var componentSecret = _accounts.Unprotect(account.ComponentSecretProtected);
            var response = await ComponentApi.GetComponentAccessTokenAsync(
                account.ComponentAppId,
                componentSecret,
                verifyTicket.Trim()).ConfigureAwait(false);
            var payload = ToPayload(response);
            EnsureSuccess(payload, "The component access token request failed.");
            return payload.Value<string>("component_access_token")
                ?? throw new InvalidOperationException("The component access token was empty.");
        }

        private async Task RecordFailureAsync(
            int accountId,
            string operatorName,
            string action,
            Exception exception,
            string detail = null)
        {
            await _audit.RecordAsync(
                accountId,
                PlatformType.Open,
                operatorName,
                action,
                false,
                detail ?? "Open Platform code template operation failed.",
                GetFailureCode(exception)).ConfigureAwait(false);
        }

        private static WeixinOpenPlatformCodeTemplateItem ToDraft(DraftInfo item)
            => new(
                item.draft_id,
                item.user_version,
                item.user_desc,
                item.create_time,
                true);

        private static WeixinOpenPlatformCodeTemplateItem ToTemplate(TemplateInfo item)
            => new(
                item.template_id,
                item.user_version,
                item.user_desc,
                item.create_time,
                false);

        private static void EnsureBounded(int count, string itemType)
        {
            if (count > MaximumItems)
            {
                throw new InvalidOperationException(
                    $"The code template {itemType} list exceeded the configured safety limit.");
            }
        }

        private static JObject ToPayload(object result)
            => result == null
                ? throw new InvalidOperationException("The Open Platform response was empty.")
                : JObject.Parse(Newtonsoft.Json.JsonConvert.SerializeObject(result));

        private static void EnsureSuccess(object result, string fallback)
            => EnsureSuccess(ToPayload(result), fallback);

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

    public static class WeixinOpenPlatformCodeTemplateValidation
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

        public static int RequireDeleteConfirmation(int templateId, string confirmation)
        {
            templateId = RequirePositiveId(templateId, nameof(templateId));
            if (!string.Equals(
                    confirmation?.Trim(),
                    templateId.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Type the template ID exactly to confirm deletion.");
            }
            return templateId;
        }
    }

    public sealed record WeixinOpenPlatformCodeTemplateListResult(
        int AccountId,
        IReadOnlyList<WeixinOpenPlatformCodeTemplateItem> Drafts,
        IReadOnlyList<WeixinOpenPlatformCodeTemplateItem> Templates,
        DateTimeOffset RetrievedAt);

    public sealed record WeixinOpenPlatformCodeTemplateItem(
        int Id,
        string UserVersion,
        string UserDescription,
        string CreateTime,
        bool IsDraft);

    public sealed record WeixinOpenPlatformCodeTemplateMutationResult(
        int AccountId,
        int ItemId,
        string Operation,
        DateTimeOffset CompletedAt);
}

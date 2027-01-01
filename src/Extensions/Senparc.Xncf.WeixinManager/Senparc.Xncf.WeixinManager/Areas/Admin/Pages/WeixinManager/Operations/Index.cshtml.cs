/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Index.cshtml.cs
    File description: Official-account business operations center.

    Created by: Senparc - 20261224

    Modified by: Senparc - 20261231
    Change description: v1.1.2-preview.12 Expose account-scoped template lookup without provider error details.

    Modified by: Senparc - 20261231
    Change description: Reject incomplete template sends and treat WeChat failures as request failures.

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Service;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager.Operations
{
    public class IndexModel : Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager.BaseAdminWeixinManagerModel
    {
        private readonly MpAccountService _accounts;
        private readonly WeixinOperationsService _operations;
        private readonly ServiceBase<WeixinAutoReplyRule> _rules;
        private readonly ServiceBase<WeixinMessageRecord> _messages;
        private readonly ServiceBase<WeixinTemplateMessageTask> _templates;
        private readonly ServiceBase<WeixinGroupMessageTask> _groups;
        private readonly ServiceBase<WeixinAnalyticsSnapshot> _analytics;
        private readonly ServiceBase<WeixinQrCodeCampaign> _campaigns;

        public IReadOnlyList<MpAccount> Accounts { get; private set; } = Array.Empty<MpAccount>();
        public int AccountId { get; private set; }

        public IndexModel(
            Lazy<XncfModuleService> xncfModuleService,
            MpAccountService accounts,
            WeixinOperationsService operations,
            ServiceBase<WeixinAutoReplyRule> rules,
            ServiceBase<WeixinMessageRecord> messages,
            ServiceBase<WeixinTemplateMessageTask> templates,
            ServiceBase<WeixinGroupMessageTask> groups,
            ServiceBase<WeixinAnalyticsSnapshot> analytics,
            ServiceBase<WeixinQrCodeCampaign> campaigns)
            : base(xncfModuleService)
        {
            _accounts = accounts;
            _operations = operations;
            _rules = rules;
            _messages = messages;
            _templates = templates;
            _groups = groups;
            _analytics = analytics;
            _campaigns = campaigns;
        }

        public async Task OnGetAsync(int accountId = 0)
        {
            Accounts = await _accounts.GetObjectListAsync(0, 0, z => z.Enabled, z => z.Id, OrderingType.Descending)
                .ConfigureAwait(false);
            AccountId = accountId > 0
                ? Accounts.FirstOrDefault(x => x.Id == accountId)?.Id ?? 0
                : Accounts.FirstOrDefault()?.Id ?? 0;
        }

        public async Task<IActionResult> OnPostPrivateTemplatesAjaxAsync([FromBody] IdRequest request)
        {
            if (request?.AccountId > 0)
            {
                try
                {
                    return Ok(await _operations.GetPrivateTemplatesAsync(request.AccountId, User?.Identity?.Name)
                        .ConfigureAwait(false));
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // SDK exception text can contain credential-bearing URLs.
                }
            }
            return Ok(new { }, false, WeixinManagerResource.Get("Operations.LoadFailed"));
        }

        public async Task<IActionResult> OnGetTemplateIndustryAjaxAsync(int accountId)
            => await RunOperationsAsync(() => _operations.GetTemplateIndustryAsync(accountId, User?.Identity?.Name));

        public async Task<IActionResult> OnPostSetTemplateIndustryAjaxAsync([FromBody] TemplateIndustryRequest request)
            => await RunOperationsAsync(async () =>
            {
                await _operations.SetTemplateIndustryAsync(
                    request.AccountId, request.PrimaryIndustry, request.SecondaryIndustry, User?.Identity?.Name)
                    .ConfigureAwait(false);
                return new { saved = true };
            });

        public async Task<IActionResult> OnPostAddTemplateAjaxAsync([FromBody] TemplateAdminRequest request)
            => await RunOperationsAsync(async () => new
            {
                templateId = await _operations.AddPrivateTemplateAsync(
                    request.AccountId, request.TemplateIdShort, User?.Identity?.Name).ConfigureAwait(false)
            });

        public async Task<IActionResult> OnPostDeleteTemplateAjaxAsync([FromBody] TemplateAdminRequest request)
            => await RunOperationsAsync(async () =>
            {
                await _operations.DeletePrivateTemplateAsync(
                    request.AccountId, request.TemplateId, User?.Identity?.Name).ConfigureAwait(false);
                return new { deleted = true };
            });

        public async Task<IActionResult> OnGetRemoteAutoReplyAjaxAsync(int accountId)
            => await RunOperationsAsync(() => _operations.GetRemoteAutoReplyAsync(accountId, User?.Identity?.Name));

        public async Task<IActionResult> OnGetSubscribeTemplatesAjaxAsync(int accountId)
            => await RunOperationsAsync(() => _operations.GetSubscribeTemplatesAsync(accountId, User?.Identity?.Name));

        public async Task<IActionResult> OnGetSubscribeLibraryAjaxAsync(
            int accountId, string categoryIds = null, int start = 0, int limit = 20)
            => await RunOperationsAsync(() => _operations.GetSubscribeLibraryAsync(
                accountId, categoryIds, start, limit, User?.Identity?.Name));

        public async Task<IActionResult> OnGetSubscribeKeywordsAjaxAsync(int accountId, string tid)
            => await RunOperationsAsync(() => _operations.GetSubscribeKeywordsAsync(
                accountId, tid, User?.Identity?.Name));

        public async Task<IActionResult> OnPostInstallSubscribeAjaxAsync([FromBody] SubscribeInstallRequest request)
            => await RunOperationsAsync(async () => new
            {
                templateId = await _operations.InstallSubscribeTemplateAsync(
                    request.AccountId, request.Tid, request.Keywords, request.SceneDesc, User?.Identity?.Name)
                    .ConfigureAwait(false)
            });

        public async Task<IActionResult> OnPostDeleteSubscribeAjaxAsync([FromBody] TemplateAdminRequest request)
            => await RunOperationsAsync(async () =>
            {
                await _operations.DeleteSubscribeTemplateAsync(
                    request.AccountId, request.TemplateId, User?.Identity?.Name).ConfigureAwait(false);
                return new { deleted = true };
            });

        public async Task<IActionResult> OnPostSendSubscribeAjaxAsync([FromBody] SubscribeSendRequest request)
            => await RunOperationsAsync(async () =>
            {
                await _operations.SendSubscribeNoticeAsync(
                    request.AccountId, request.OpenId, request.TemplateId, request.Page, request.DataJson,
                    User?.Identity?.Name).ConfigureAwait(false);
                return new { sent = true };
            });

        public async Task<IActionResult> OnGetDataAjaxAsync(int accountId)
        {
            var rules = await _rules.GetFullListAsync(z => z.MpAccountId == accountId,
                z => z.Priority, OrderingType.Ascending).ConfigureAwait(false);
            var messages = await _messages.GetObjectListAsync(1, 50, z => z.MpAccountId == accountId,
                z => z.ReceivedAt, OrderingType.Descending).ConfigureAwait(false);
            var templates = await _templates.GetObjectListAsync(1, 50, z => z.MpAccountId == accountId,
                z => z.AddTime, OrderingType.Descending).ConfigureAwait(false);
            var groups = await _groups.GetObjectListAsync(1, 50, z => z.MpAccountId == accountId,
                z => z.AddTime, OrderingType.Descending).ConfigureAwait(false);
            var analytics = await _analytics.GetFullListAsync(z => z.MpAccountId == accountId,
                z => z.SnapshotDate, OrderingType.Descending).ConfigureAwait(false);
            var campaigns = await _campaigns.GetFullListAsync(z => z.MpAccountId == accountId,
                z => z.AddTime, OrderingType.Descending).ConfigureAwait(false);

            return Ok(new
            {
                rules = rules.ToList(),
                messages = messages.ToList(),
                templates = templates.ToList(),
                groups = groups.ToList(),
                analytics = analytics.ToList(),
                campaigns = campaigns.ToList()
            });
        }

        public async Task<IActionResult> OnPostSaveRuleAjaxAsync([FromBody] RuleRequest request)
        {
            if (request == null || request.AccountId <= 0)
            {
                return Ok(new { id = 0 }, false, "公众号配置不存在。");
            }

            var rule = request.Id > 0
                ? await _rules.GetObjectAsync(z => z.Id == request.Id && z.MpAccountId == request.AccountId)
                    .ConfigureAwait(false)
                : new WeixinAutoReplyRule(request.AccountId, request.Name, request.TriggerType,
                    request.Keywords, request.ReplyType, request.ReplyContent, request.Priority, request.Enabled);
            if (rule == null)
            {
                return Ok(new { id = 0 }, false, "自动回复规则不存在。");
            }

            if (request.Id > 0)
            {
                rule.Update(request.Name, request.TriggerType, request.Keywords,
                    request.ReplyType, request.ReplyContent, request.Priority, request.Enabled);
            }
            await _rules.SaveObjectAsync(rule).ConfigureAwait(false);
            return Ok(new { id = rule.Id });
        }

        public async Task<IActionResult> OnPostDeleteRuleAjaxAsync([FromBody] IdRequest request)
        {
            var rule = request == null
                ? null
                : await _rules.GetObjectAsync(z => z.Id == request.Id && z.MpAccountId == request.AccountId)
                    .ConfigureAwait(false);
            if (rule == null)
            {
                return Ok(new { }, false, "自动回复规则不存在。");
            }
            await _rules.DeleteObjectAsync(rule).ConfigureAwait(false);
            return Ok(new { id = request.Id });
        }

        public async Task<IActionResult> OnPostSendTemplateAjaxAsync([FromBody] TemplateRequest request)
        {
            if (request == null || request.AccountId <= 0)
            {
                return Ok(new { id = 0 }, false, WeixinManagerResource.Get(
                    "Operations.TemplateIdRequired", "Enter or select a template ID."));
            }

            if (string.IsNullOrWhiteSpace(request.OpenId))
            {
                return Ok(new { id = 0 }, false, WeixinManagerResource.Get(
                    "Operations.TemplateOpenIdRequired", "Enter or select the recipient OpenId."));
            }

            if (string.IsNullOrWhiteSpace(request.TemplateId))
            {
                return Ok(new { id = 0 }, false, WeixinManagerResource.Get(
                    "Operations.TemplateIdRequired", "Enter or select a template ID."));
            }

            if (!HasCompleteTemplateData(request.DataJson))
            {
                return Ok(new { id = 0 }, false, WeixinManagerResource.Get(
                    "Operations.TemplateFieldRequired", "Fill in every template field value."));
            }

            var task = new WeixinTemplateMessageTask(request.AccountId, request.OpenId,
                request.TemplateId, request.Url, request.DataJson, User?.Identity?.Name);
            await _templates.SaveObjectAsync(task).ConfigureAwait(false);
            try
            {
                await _operations.SendTemplateAsync(task).ConfigureAwait(false);
                if (string.Equals(task.Status, "failed", StringComparison.OrdinalIgnoreCase))
                {
                    return Ok(new { id = task.Id, status = task.Status }, false,
                        task.ErrorMessage ?? WeixinManagerResource.Get(
                            "Operations.TemplateSendFailed", "Failed to send the template message."));
                }

                return Ok(new { id = task.Id, status = task.Status });
            }
            catch (Exception ex)
            {
                return Ok(new { id = task.Id }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostSubmitGroupAjaxAsync([FromBody] GroupRequest request)
        {
            if (request == null || request.AccountId <= 0)
            {
                return Ok(new { id = 0 }, false, WeixinManagerResource.Get(
                    "Operations.GroupTaskInvalid", "The group-message task parameters are incomplete."));
            }

            try
            {
                var targetType = WeixinGroupMessageTargetRules.NormalizeTargetType(request.TargetType);
                var targetOpenIds = targetType == "openid"
                    ? WeixinGroupMessageTargetRules.NormalizeOpenIds(request.TargetOpenIds)
                    : Array.Empty<string>();
                var targetValue = targetType == "tag" ? request.TagId?.Trim() : null;
                if (targetType == "tag" && string.IsNullOrWhiteSpace(targetValue))
                {
                    return Ok(new { id = 0 }, false, WeixinManagerResource.Get(
                        "Operations.TagIdRequired", "Enter a tag ID."));
                }

                if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.MediaId))
                {
                    return Ok(new { id = 0 }, false, WeixinManagerResource.Get(
                        "Operations.MediaIdRequired", "Enter or select a media_id."));
                }

                var task = new WeixinGroupMessageTask(request.AccountId, request.Name,
                    targetType,
                    targetValue,
                    string.IsNullOrWhiteSpace(request.MessageType) ? "mpnews" : request.MessageType,
                    request.MediaId,
                    User?.Identity?.Name,
                    WeixinGroupMessageTargetRules.NormalizeOpenIdsForStorage(targetOpenIds),
                    targetType == "all",
                    request.SendIgnoreReprint,
                    request.ClientMessageId);
                await _groups.SaveObjectAsync(task).ConfigureAwait(false);
                await _operations.SubmitGroupMessageAsync(task).ConfigureAwait(false);
                if (string.Equals(task.Status, "failed", StringComparison.OrdinalIgnoreCase))
                {
                    return Ok(new { id = task.Id, status = task.Status }, false,
                        task.ErrorMessage ?? WeixinManagerResource.Get(
                            "Operations.GroupSubmitFailed", "Failed to submit the group task."));
                }

                return Ok(new { id = task.Id, status = task.Status });
            }
            catch (Exception ex)
            {
                return Ok(new { id = 0 }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostPreviewGroupAjaxAsync([FromBody] GroupPreviewRequest request)
        {
            if (request == null || request.AccountId <= 0)
            {
                return Ok(new { }, false, WeixinManagerResource.Get("Operations.PreviewRequired", "Enter a media_id and preview OpenId."));
            }

            try
            {
                await _operations.PreviewGroupMessageAsync(
                    request.AccountId, request.MessageType, request.MediaId, request.OpenId, User?.Identity?.Name)
                    .ConfigureAwait(false);
                return Ok(new { previewed = true });
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostDeleteGroupAjaxAsync([FromBody] GroupStatusRequest request)
        {
            if (request == null || request.AccountId <= 0 || request.TaskId <= 0)
            {
                return Ok(new { }, false, WeixinManagerResource.Get(
                    "Operations.GroupTaskInvalid", "The group-message task parameters are incomplete."));
            }

            var task = await _groups.GetObjectAsync(z =>
                z.Id == request.TaskId && z.MpAccountId == request.AccountId).ConfigureAwait(false);
            if (task == null)
            {
                return Ok(new { }, false, WeixinManagerResource.Get(
                    "Operations.GroupTaskNotFound", "The group-message task was not found."));
            }

            try
            {
                await _operations.DeleteGroupMessageAsync(task, request.ArticleIndex, User?.Identity?.Name)
                    .ConfigureAwait(false);
                return Ok(new { id = task.Id, status = task.Status });
            }
            catch (Exception ex)
            {
                return Ok(new { id = task.Id, status = task.Status }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnGetGroupSpeedAjaxAsync(int accountId)
        {
            try
            {
                var result = await _operations.GetGroupMessageSpeedAsync(accountId).ConfigureAwait(false);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostGroupSpeedAjaxAsync([FromBody] GroupSpeedRequest request)
        {
            if (request == null || request.AccountId <= 0)
            {
                return Ok(new { }, false, WeixinManagerResource.Get("Operations.SpeedInvalid", "Group-message speed must be between 0 and 4."));
            }

            try
            {
                await _operations.SetGroupMessageSpeedAsync(request.AccountId, request.Speed, User?.Identity?.Name)
                    .ConfigureAwait(false);
                return Ok(new { speed = request.Speed });
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostRefreshGroupStatusAjaxAsync(
            [FromBody] GroupStatusRequest request)
        {
            if (request == null || request.AccountId <= 0 || request.TaskId <= 0)
            {
                return Ok(new { }, false, WeixinManagerResource.Get(
                    "Operations.GroupTaskInvalid", "The group-message task parameters are incomplete."));
            }

            var task = await _groups.GetObjectAsync(z =>
                z.Id == request.TaskId && z.MpAccountId == request.AccountId).ConfigureAwait(false);
            if (task == null)
            {
                return Ok(new { }, false, WeixinManagerResource.Get(
                    "Operations.GroupTaskNotFound", "The group-message task was not found."));
            }

            try
            {
                await _operations.RefreshGroupMessageStatusAsync(task, User?.Identity?.Name)
                    .ConfigureAwait(false);
                return Ok(new
                {
                    id = task.Id,
                    status = task.Status,
                    remoteMessageId = task.RemoteMessageId
                });
            }
            catch (Exception ex)
            {
                return Ok(new { id = task.Id, status = task.Status }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostCreateCampaignAjaxAsync([FromBody] CampaignRequest request)
        {
            if (request == null || request.AccountId <= 0)
            {
                return Ok(new { id = 0 }, false, "二维码活动参数不完整。");
            }

            var campaign = new WeixinQrCodeCampaign(request.AccountId, request.Name,
                "string", request.SceneValue, request.ExpireAt);
            await _campaigns.SaveObjectAsync(campaign).ConfigureAwait(false);
            try
            {
                await _operations.CreateQrCodeAsync(campaign).ConfigureAwait(false);
                return Ok(new { id = campaign.Id, ticket = campaign.Ticket, qrUrl = campaign.QrUrl });
            }
            catch (Exception ex)
            {
                return Ok(new { id = campaign.Id }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostRefreshAnalyticsAjaxAsync([FromBody] AnalyticsRequest request)
        {
            if (request == null || request.AccountId <= 0)
            {
                return Ok(new { }, false, "公众号配置不存在。");
            }
            try
            {
                var snapshot = await _operations.RefreshUserAnalyticsAsync(
                    request.AccountId, request.SnapshotDate ?? DateTime.UtcNow.Date).ConfigureAwait(false);
                return Ok(new { id = snapshot.Id, status = snapshot.Status });
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        private static bool HasCompleteTemplateData(string dataJson)
        {
            if (string.IsNullOrWhiteSpace(dataJson))
            {
                return false;
            }

            try
            {
                using var document = JsonDocument.Parse(dataJson);
                if (document.RootElement.ValueKind != JsonValueKind.Object)
                {
                    return false;
                }

                var any = false;
                foreach (var property in document.RootElement.EnumerateObject())
                {
                    any = true;
                    if (string.IsNullOrWhiteSpace(property.Name))
                    {
                        return false;
                    }

                    string text = null;
                    if (property.Value.ValueKind == JsonValueKind.Object
                        && property.Value.TryGetProperty("value", out var nested))
                    {
                        text = nested.ValueKind == JsonValueKind.String ? nested.GetString() : nested.ToString();
                    }
                    else if (property.Value.ValueKind == JsonValueKind.String)
                    {
                        text = property.Value.GetString();
                    }

                    if (string.IsNullOrWhiteSpace(text))
                    {
                        return false;
                    }
                }

                return any;
            }
            catch (JsonException)
            {
                return false;
            }
        }

        public class IdRequest
        {
            public int AccountId { get; set; }
            public int Id { get; set; }
        }

        public sealed class RuleRequest : IdRequest
        {
            public string Name { get; set; }
            public string TriggerType { get; set; }
            public string Keywords { get; set; }
            public string ReplyType { get; set; }
            public string ReplyContent { get; set; }
            public int Priority { get; set; }
            public bool Enabled { get; set; }
        }

        public sealed class TemplateRequest
        {
            public int AccountId { get; set; }
            public string OpenId { get; set; }
            public string TemplateId { get; set; }
            public string Url { get; set; }
            public string DataJson { get; set; }
        }

        public sealed class TemplateIndustryRequest
        {
            public int AccountId { get; set; }
            public int PrimaryIndustry { get; set; }
            public int SecondaryIndustry { get; set; }
        }

        public sealed class TemplateAdminRequest
        {
            public int AccountId { get; set; }
            public string TemplateId { get; set; }
            public string TemplateIdShort { get; set; }
        }

        public sealed class SubscribeInstallRequest
        {
            public int AccountId { get; set; }
            public string Tid { get; set; }
            public int[] Keywords { get; set; }
            public string SceneDesc { get; set; }
        }

        public sealed class SubscribeSendRequest
        {
            public int AccountId { get; set; }
            public string OpenId { get; set; }
            public string TemplateId { get; set; }
            public string Page { get; set; }
            public string DataJson { get; set; }
        }

        private async Task<IActionResult> RunOperationsAsync<T>(Func<Task<T>> action)
        {
            try
            {
                return Ok(await action().ConfigureAwait(false));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public sealed class GroupRequest
        {
            public int AccountId { get; set; }
            public string Name { get; set; }
            public string TargetType { get; set; }
            public string TagId { get; set; }
            public string TargetOpenIds { get; set; }
            public string MessageType { get; set; }
            public string MediaId { get; set; }
            public bool SendIgnoreReprint { get; set; }
            public string ClientMessageId { get; set; }
        }

        public sealed class GroupStatusRequest
        {
            public int AccountId { get; set; }
            public int TaskId { get; set; }
            public int? ArticleIndex { get; set; }
        }

        public sealed class GroupPreviewRequest
        {
            public int AccountId { get; set; }
            public string MessageType { get; set; }
            public string MediaId { get; set; }
            public string OpenId { get; set; }
        }

        public sealed class GroupSpeedRequest
        {
            public int AccountId { get; set; }
            public int Speed { get; set; }
        }

        public sealed class CampaignRequest
        {
            public int AccountId { get; set; }
            public string Name { get; set; }
            public string SceneValue { get; set; }
            public DateTime? ExpireAt { get; set; }
        }

        public sealed class AnalyticsRequest
        {
            public int AccountId { get; set; }
            public DateTime? SnapshotDate { get; set; }
        }
    }
}

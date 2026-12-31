/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: Index.cshtml.cs
    File description: Official-account business operations center.

    Created by: Senparc - 20261224

    Modified by: Senparc - 20261231
    Change description: v1.1.2-preview.12 Expose account-scoped template lookup without provider error details.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Service;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Collections.Generic;
using System.Linq;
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
                return Ok(new { id = 0 }, false, "模板消息参数不完整。");
            }

            var task = new WeixinTemplateMessageTask(request.AccountId, request.OpenId,
                request.TemplateId, request.Url, request.DataJson, User?.Identity?.Name);
            await _templates.SaveObjectAsync(task).ConfigureAwait(false);
            try
            {
                await _operations.SendTemplateAsync(task).ConfigureAwait(false);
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
                return Ok(new { id = 0 }, false, "群发任务参数不完整。");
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
                    return Ok(new { id = 0 }, false, "标签 ID 不能为空。");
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
                return Ok(new { id = task.Id, status = task.Status });
            }
            catch (Exception ex)
            {
                return Ok(new { id = 0 }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostRefreshGroupStatusAjaxAsync(
            [FromBody] GroupStatusRequest request)
        {
            if (request == null || request.AccountId <= 0 || request.TaskId <= 0)
            {
                return Ok(new { }, false, "群发任务参数不完整。");
            }

            var task = await _groups.GetObjectAsync(z =>
                z.Id == request.TaskId && z.MpAccountId == request.AccountId).ConfigureAwait(false);
            if (task == null)
            {
                return Ok(new { }, false, "群发任务不存在。");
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

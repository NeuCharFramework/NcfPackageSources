/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinOperationsService.cs
    File description: Application workflows for official-account operations.

    Created by: Senparc - 20261224

    Modified by: Senparc - 20261231
    Change description: v1.1.2-preview.12 Audit on-demand official account template lookups.

----------------------------------------------------------------*/

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Senparc.Ncf.Service;
using Senparc.Weixin.MP;
using Senparc.Weixin.MP.AdvancedAPIs;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    public sealed class WeixinOperationsService
    {
        private readonly MpAccountService _accounts;
        private readonly WeixinOfficialAccountGateway _gateway;
        private readonly ServiceBase<WeixinTemplateMessageTask> _templateTasks;
        private readonly ServiceBase<WeixinGroupMessageTask> _groupTasks;
        private readonly ServiceBase<WeixinQrCodeCampaign> _qrCampaigns;
        private readonly ServiceBase<WeixinAnalyticsSnapshot> _analyticsSnapshots;
        private readonly WeixinAuditLogService _audit;

        public WeixinOperationsService(
            MpAccountService accounts,
            WeixinOfficialAccountGateway gateway,
            ServiceBase<WeixinTemplateMessageTask> templateTasks,
            ServiceBase<WeixinGroupMessageTask> groupTasks,
            ServiceBase<WeixinQrCodeCampaign> qrCampaigns,
            ServiceBase<WeixinAnalyticsSnapshot> analyticsSnapshots,
            WeixinAuditLogService audit)
        {
            _accounts = accounts;
            _gateway = gateway;
            _templateTasks = templateTasks;
            _groupTasks = groupTasks;
            _qrCampaigns = qrCampaigns;
            _analyticsSnapshots = analyticsSnapshots;
            _audit = audit;
        }

        public async Task<WeixinPrivateTemplate[]> GetPrivateTemplatesAsync(int accountId, string operatorName)
        {
            var account = await _accounts.GetObjectAsync(z => z.Id == accountId).ConfigureAwait(false);
            EnsureAccount(account);
            WeixinPrivateTemplate[] templates;
            try
            {
                templates = await _gateway.GetPrivateTemplatesAsync(account).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                await _audit.RecordAsync(account.Id, Senparc.Weixin.PlatformType.MP, operatorName,
                    "template.list", false, errorCode: "query_failed").ConfigureAwait(false);
                throw;
            }
            await _audit.RecordAsync(account.Id, Senparc.Weixin.PlatformType.MP, operatorName,
                "template.list", true, $"count={templates.Length}").ConfigureAwait(false);
            return templates;
        }

        public async Task<WeixinTemplateMessageTask> SendTemplateAsync(
            WeixinTemplateMessageTask task)
        {
            var account = await _accounts.GetObjectAsync(z => z.Id == task.MpAccountId).ConfigureAwait(false);
            EnsureAccount(account);
            try
            {
                var credentials = _accounts.GetCredentials(account);
                var data = JsonConvert.DeserializeObject<Dictionary<string, object>>(task.DataJson)
                    ?? new Dictionary<string, object>();
                var result = await TemplateApi.SendTemplateMessageAsync(
                    credentials.AppId,
                    task.OpenId,
                    task.TemplateId,
                    task.Url,
                    data,
                    null,
                    120000).ConfigureAwait(false);
                if (result.errcode != 0)
                {
                    task.MarkFailed(result.errmsg);
                }
                else
                {
                    task.MarkSent(result.msgid.ToString());
                }
                await _templateTasks.SaveObjectAsync(task).ConfigureAwait(false);
                await _audit.RecordAsync(task.MpAccountId, Senparc.Weixin.PlatformType.MP, task.OperatorName,
                    "template.send", result.errcode == 0, result.errmsg).ConfigureAwait(false);
                return task;
            }
            catch (Exception ex)
            {
                task.MarkFailed(ex.Message);
                await _templateTasks.SaveObjectAsync(task).ConfigureAwait(false);
                throw;
            }
        }

        public async Task<WeixinGroupMessageTask> SubmitGroupMessageAsync(
            WeixinGroupMessageTask task)
        {
            var account = await _accounts.GetObjectAsync(z => z.Id == task.MpAccountId).ConfigureAwait(false);
            EnsureAccount(account);

            var credentials = _accounts.GetCredentials(account);
            var messageType = Enum.Parse<GroupMessageType>(task.MessageType, ignoreCase: true);
            // Senparc.Weixin's GroupMessageApi parameter is named sendIgnoreReprint,
            // but its current serializer maps false to the official payload value 1.
            var sdkSendIgnoreReprint = !task.SendIgnoreReprint;
            var result = task.TargetType switch
            {
                "all" => await GroupMessageApi.SendGroupMessageByTagIdAsync(
                    credentials.AppId,
                    null,
                    task.MediaId,
                    messageType,
                    true,
                    sdkSendIgnoreReprint,
                    task.ClientMessageId,
                    120000).ConfigureAwait(false),
                "tag" => await GroupMessageApi.SendGroupMessageByTagIdAsync(
                    credentials.AppId,
                    task.TargetValue,
                    task.MediaId,
                    messageType,
                    false,
                    sdkSendIgnoreReprint,
                    task.ClientMessageId,
                    120000).ConfigureAwait(false),
                "openid" => await GroupMessageApi.SendGroupMessageByOpenIdAsync(
                    credentials.AppId,
                    messageType,
                    task.MediaId,
                    task.ClientMessageId,
                    120000,
                    WeixinGroupMessageTargetRules.NormalizeOpenIds(task.TargetOpenIds).ToArray())
                    .ConfigureAwait(false),
                _ => throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Operations.GroupTargetInvalid", "Select a valid mass-message audience."))
            };
            if (result.errcode != 0)
            {
                task.MarkFailed(result.errmsg);
            }
            else
            {
                task.MarkSubmitted(result.msg_id.ToString());
            }
            await _groupTasks.SaveObjectAsync(task).ConfigureAwait(false);
            await _audit.RecordAsync(task.MpAccountId, Senparc.Weixin.PlatformType.MP, task.OperatorName,
                "group-message.submit", result.errcode == 0, result.errmsg).ConfigureAwait(false);
            return task;
        }

        public async Task<WeixinGroupMessageTask> RefreshGroupMessageStatusAsync(
            WeixinGroupMessageTask task, string operatorName = null)
        {
            if (task == null)
            {
                throw new ArgumentNullException(nameof(task));
            }

            var account = await _accounts.GetObjectAsync(z => z.Id == task.MpAccountId).ConfigureAwait(false);
            EnsureAccount(account);
            if (string.IsNullOrWhiteSpace(task.RemoteMessageId))
            {
                throw new InvalidOperationException("该群发任务没有可查询的微信消息 ID。");
            }

            var auditOperator = operatorName ?? task.OperatorName;
            var providerErrorAudited = false;
            try
            {
                var result = await _gateway.GetGroupMessageStatusAsync(
                    account, task.RemoteMessageId).ConfigureAwait(false);
                if (!result.Success)
                {
                    providerErrorAudited = true;
                    await _audit.RecordAsync(task.MpAccountId, Senparc.Weixin.PlatformType.MP,
                        auditOperator, "group-message.status", false,
                        result.ErrorMessage, result.ErrorCode).ConfigureAwait(false);
                    throw new InvalidOperationException(
                        $"微信群发状态查询失败：{result.ErrorMessage}（错误代码：{result.ErrorCode}）。");
                }

                task.RecordRemoteStatus(result.Status);
                await _groupTasks.SaveObjectAsync(task).ConfigureAwait(false);
                await _audit.RecordAsync(task.MpAccountId, Senparc.Weixin.PlatformType.MP,
                    auditOperator, "group-message.status", true,
                    $"msg_id:{result.MessageId};status:{result.Status}", result.ErrorCode)
                    .ConfigureAwait(false);
                return task;
            }
            catch (Exception ex) when (!providerErrorAudited)
            {
                await _audit.RecordAsync(task.MpAccountId, Senparc.Weixin.PlatformType.MP,
                    auditOperator, "group-message.status", false, ex.Message,
                    ex.GetType().Name).ConfigureAwait(false);
                throw;
            }
        }

        public async Task<WeixinQrCodeCampaign> CreateQrCodeAsync(WeixinQrCodeCampaign campaign)
        {
            var account = await _accounts.GetObjectAsync(z => z.Id == campaign.MpAccountId).ConfigureAwait(false);
            EnsureAccount(account);
            var credentials = _accounts.GetCredentials(account);
            var result = await QrCodeApi.CreateAsync(
                credentials.AppId,
                campaign.ExpireAt.HasValue ? Math.Max(0, (int)(campaign.ExpireAt.Value - DateTime.UtcNow).TotalSeconds) : 0,
                0,
                QrCode_ActionName.QR_LIMIT_STR_SCENE,
                campaign.SceneValue,
                120000).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(result?.ticket))
            {
                throw new InvalidOperationException(result?.errmsg ?? "二维码创建失败。");
            }
            campaign.MarkReady(result.ticket, result.url);
            await _qrCampaigns.SaveObjectAsync(campaign).ConfigureAwait(false);
            await _audit.RecordAsync(campaign.MpAccountId, Senparc.Weixin.PlatformType.MP, null,
                "qrcode.create", true, $"campaign:{campaign.Id}").ConfigureAwait(false);
            return campaign;
        }

        public async Task<WeixinAnalyticsSnapshot> RefreshUserAnalyticsAsync(int accountId, DateTime snapshotDate)
        {
            var account = await _accounts.GetObjectAsync(z => z.Id == accountId).ConfigureAwait(false);
            EnsureAccount(account);
            var credentials = _accounts.GetCredentials(account);
            var begin = snapshotDate.Date.ToString("yyyy-MM-dd");
            var end = snapshotDate.Date.ToString("yyyy-MM-dd");
            var result = await AnalysisApi.GetUserSummaryAsync(credentials.AppId, begin, end, 120000)
                .ConfigureAwait(false);
            var json = JsonConvert.SerializeObject(result);
            var payload = JObject.Parse(json);
            if (payload["errcode"]?.Value<int>() is int errorCode && errorCode != 0)
            {
                throw new InvalidOperationException(payload["errmsg"]?.Value<string>() ?? "数据分析接口返回失败。");
            }

            var snapshot = await _analyticsSnapshots.GetObjectAsync(z =>
                z.MpAccountId == accountId
                && z.SnapshotDate == snapshotDate.Date
                && z.MetricType == "user-summary").ConfigureAwait(false);
            if (snapshot == null)
            {
                snapshot = new WeixinAnalyticsSnapshot(accountId, snapshotDate, "user-summary", json);
                await _analyticsSnapshots.SaveObjectAsync(snapshot).ConfigureAwait(false);
            }
            else
            {
                snapshot.UpdateData(json);
                await _analyticsSnapshots.SaveObjectAsync(snapshot).ConfigureAwait(false);
            }
            await _audit.RecordAsync(accountId, Senparc.Weixin.PlatformType.MP, null,
                "analytics.refresh", true, $"metric:user-summary;date:{begin}").ConfigureAwait(false);
            return snapshot;
        }

        private static void EnsureAccount(MpAccount account)
        {
            if (account == null) throw new InvalidOperationException("公众号配置不存在。");
            if (!account.Enabled) throw new InvalidOperationException("公众号已停用。");
        }
    }
}

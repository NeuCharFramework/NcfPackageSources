/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinOperationsService.cs
    File description: Application workflows for official-account operations.

    Created by: Senparc - 20261224

    Modified by: Senparc - 20261231
    Change description: v1.1.2-preview.12 Audit on-demand official account template lookups.

    Modified by: Senparc - 20261231
    Change description: Submit mass messages through the tolerant gateway parser and persist WeChat failures.

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Senparc.Ncf.Service;
using Senparc.Weixin.MP;
using Senparc.Weixin.MP.AdvancedAPIs;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using System;
using System.Collections.Generic;
using System.IO;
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

        public async Task<WeixinTemplateIndustry> GetTemplateIndustryAsync(int accountId, string operatorName)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            var industry = await _gateway.GetTemplateIndustryAsync(account).ConfigureAwait(false);
            await _audit.RecordAsync(account.Id, Senparc.Weixin.PlatformType.MP, operatorName,
                "template.industry.get", true, $"primary:{industry.PrimaryCode};secondary:{industry.SecondaryCode}")
                .ConfigureAwait(false);
            return industry;
        }

        public async Task SetTemplateIndustryAsync(
            int accountId, int primaryIndustry, int secondaryIndustry, string operatorName)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            var result = await _gateway.SetTemplateIndustryAsync(account, primaryIndustry, secondaryIndustry)
                .ConfigureAwait(false);
            await AuditGatewayAsync(account.Id, operatorName, "template.industry.set", result,
                $"primary:{primaryIndustry};secondary:{secondaryIndustry}").ConfigureAwait(false);
        }

        public async Task<string> AddPrivateTemplateAsync(int accountId, string templateIdShort, string operatorName)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            var result = await _gateway.AddPrivateTemplateAsync(account, templateIdShort).ConfigureAwait(false);
            await AuditGatewayAsync(account.Id, operatorName, "template.add", result, templateIdShort)
                .ConfigureAwait(false);
            return result.Value;
        }

        public async Task DeletePrivateTemplateAsync(int accountId, string templateId, string operatorName)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            var result = await _gateway.DeletePrivateTemplateAsync(account, templateId).ConfigureAwait(false);
            await AuditGatewayAsync(account.Id, operatorName, "template.delete", result, templateId)
                .ConfigureAwait(false);
        }

        public async Task<WeixinRemoteAutoReply> GetRemoteAutoReplyAsync(int accountId, string operatorName)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            var reply = await _gateway.GetRemoteAutoReplyAsync(account).ConfigureAwait(false);
            await _audit.RecordAsync(account.Id, Senparc.Weixin.PlatformType.MP, operatorName,
                "autoreply.remote", true, $"keywords:{reply.KeywordRules.Count}").ConfigureAwait(false);
            return reply;
        }

        public async Task<IReadOnlyList<string>> GetCallbackIpsAsync(int accountId, string operatorName)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            var ips = await _gateway.GetCallbackIpsAsync(account).ConfigureAwait(false);
            await _audit.RecordAsync(account.Id, Senparc.Weixin.PlatformType.MP, operatorName,
                "account.callbackips", true, $"count:{ips.Count}").ConfigureAwait(false);
            return ips;
        }

        public async Task ClearQuotaAsync(int accountId, string operatorName)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            var result = await _gateway.ClearQuotaAsync(account).ConfigureAwait(false);
            await AuditGatewayAsync(account.Id, operatorName, "account.clearquota", result, account.AppId)
                .ConfigureAwait(false);
        }

        public async Task<IReadOnlyList<string>> GetApiDomainIpsAsync(int accountId, string operatorName)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            var ips = await _gateway.GetApiDomainIpsAsync(account).ConfigureAwait(false);
            await _audit.RecordAsync(account.Id, Senparc.Weixin.PlatformType.MP, operatorName,
                "account.apidomainips", true, $"count:{ips.Count}").ConfigureAwait(false);
            return ips;
        }

        public async Task<WeixinCallbackCheckResult> CheckCallbackAsync(
            int accountId, string action, string checkOperator, string operatorName)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            var result = await _gateway.CheckCallbackAsync(account, action, checkOperator).ConfigureAwait(false);
            await _audit.RecordAsync(account.Id, Senparc.Weixin.PlatformType.MP, operatorName,
                "account.callbackcheck", true, $"{action}:{checkOperator}").ConfigureAwait(false);
            return result;
        }

        public async Task<IReadOnlyList<WeixinSubscribeTemplate>> GetSubscribeTemplatesAsync(
            int accountId, string operatorName)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            var templates = await _gateway.GetSubscribeTemplatesAsync(account).ConfigureAwait(false);
            await _audit.RecordAsync(account.Id, Senparc.Weixin.PlatformType.MP, operatorName,
                "subscribe.list", true, $"count:{templates.Count}").ConfigureAwait(false);
            return templates;
        }

        public async Task<object> GetSubscribeLibraryAsync(
            int accountId, string categoryIds, int start, int limit, string operatorName)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            var library = await _gateway.GetSubscribeLibraryAsync(account, categoryIds, start, limit)
                .ConfigureAwait(false);
            await _audit.RecordAsync(account.Id, Senparc.Weixin.PlatformType.MP, operatorName,
                "subscribe.library", true, $"count:{library.Items.Count}").ConfigureAwait(false);
            return new { items = library.Items, total = library.Total };
        }

        public async Task<IReadOnlyList<WeixinSubscribeKeyword>> GetSubscribeKeywordsAsync(
            int accountId, string tid, string operatorName)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            var keywords = await _gateway.GetSubscribeKeywordsAsync(account, tid).ConfigureAwait(false);
            await _audit.RecordAsync(account.Id, Senparc.Weixin.PlatformType.MP, operatorName,
                "subscribe.keywords", true, tid).ConfigureAwait(false);
            return keywords;
        }

        public async Task<string> InstallSubscribeTemplateAsync(
            int accountId, string tid, int[] keywords, string sceneDesc, string operatorName)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            var result = await _gateway.InstallSubscribeTemplateAsync(account, tid, keywords, sceneDesc)
                .ConfigureAwait(false);
            await AuditGatewayAsync(account.Id, operatorName, "subscribe.install", result, tid)
                .ConfigureAwait(false);
            return result.Value;
        }

        public async Task DeleteSubscribeTemplateAsync(int accountId, string templateId, string operatorName)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            var result = await _gateway.DeleteSubscribeTemplateAsync(account, templateId).ConfigureAwait(false);
            await AuditGatewayAsync(account.Id, operatorName, "subscribe.delete", result, templateId)
                .ConfigureAwait(false);
        }

        public async Task SendSubscribeNoticeAsync(
            int accountId, string openId, string templateId, string page, string dataJson, string operatorName)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            var result = await _gateway.SendSubscribeNoticeAsync(account, openId, templateId, page, dataJson)
                .ConfigureAwait(false);
            await AuditGatewayAsync(account.Id, operatorName, "subscribe.send", result, templateId)
                .ConfigureAwait(false);
        }

        public async Task<string> UploadTemporaryMediaAsync(
            int accountId, string mediaType, Stream content, string fileName, long length, string operatorName)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            var result = await _gateway.UploadTemporaryMediaAsync(account, mediaType, content, fileName, length)
                .ConfigureAwait(false);
            await AuditGatewayAsync(account.Id, operatorName, "media.temporary.upload", result, mediaType)
                .ConfigureAwait(false);
            return result.Value;
        }

        public async Task<WeixinTemporaryMediaDownload> DownloadTemporaryMediaAsync(
            int accountId, string mediaId, string operatorName)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            var result = await _gateway.DownloadTemporaryMediaAsync(account, mediaId).ConfigureAwait(false);
            await _audit.RecordAsync(account.Id, Senparc.Weixin.PlatformType.MP, operatorName,
                "media.temporary.download", result.Success, mediaId).ConfigureAwait(false);
            if (!result.Success)
            {
                throw new InvalidOperationException(result.ErrorMessage ?? WeixinManagerResource.Get(
                    "Media.TemporaryDownloadFailed", "Failed to download the temporary media."));
            }

            return result;
        }

        private async Task<MpAccount> RequireAccountAsync(int accountId)
        {
            var account = await _accounts.GetObjectAsync(z => z.Id == accountId).ConfigureAwait(false);
            EnsureAccount(account);
            return account;
        }

        private async Task AuditGatewayAsync(
            int accountId, string operatorName, string action, WeixinGatewayResult result, string detail)
        {
            await _audit.RecordAsync(accountId, Senparc.Weixin.PlatformType.MP, operatorName, action,
                result.Success, detail, result.ErrorCode).ConfigureAwait(false);
            if (!result.Success)
            {
                throw new InvalidOperationException(result.ErrorMessage ?? WeixinManagerResource.Get(
                    "Operations.LoadFailed", "The official-account operation failed."));
            }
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

            try
            {
                var result = await _gateway.SubmitGroupMessageAsync(account, task).ConfigureAwait(false);
                if (!result.Success)
                {
                    task.MarkFailed(result.ErrorMessage ?? result.ErrorCode);
                }
                else
                {
                    task.MarkSubmitted(result.Value);
                }
                await _groupTasks.SaveObjectAsync(task).ConfigureAwait(false);
                await _audit.RecordAsync(task.MpAccountId, Senparc.Weixin.PlatformType.MP, task.OperatorName,
                    "group-message.submit", result.Success, result.ErrorMessage).ConfigureAwait(false);
                return task;
            }
            catch (Exception ex)
            {
                task.MarkFailed(ex.Message);
                await _groupTasks.SaveObjectAsync(task).ConfigureAwait(false);
                throw;
            }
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

        public async Task PreviewGroupMessageAsync(int accountId, string messageType, string mediaId, string openId, string operatorName)
        {
            var account = await _accounts.GetObjectAsync(z => z.Id == accountId).ConfigureAwait(false);
            EnsureAccount(account);
            if (string.IsNullOrWhiteSpace(mediaId) || string.IsNullOrWhiteSpace(openId))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Operations.PreviewRequired", "Enter a media_id and preview OpenId."));
            }

            var result = await _gateway.PreviewGroupMessageAsync(account, messageType, mediaId.Trim(), openId.Trim())
                .ConfigureAwait(false);
            await _audit.RecordAsync(accountId, Senparc.Weixin.PlatformType.MP, operatorName,
                "group-message.preview", result.Success, openId.Trim(), result.ErrorCode).ConfigureAwait(false);
            if (!result.Success)
            {
                throw new InvalidOperationException(result.ErrorMessage ?? WeixinManagerResource.Get(
                    "Operations.GroupSubmitFailed", "Failed to submit the group task."));
            }
        }

        public async Task DeleteGroupMessageAsync(WeixinGroupMessageTask task, int? articleIndex, string operatorName)
        {
            if (task == null || string.IsNullOrWhiteSpace(task.RemoteMessageId))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Operations.DeleteGroupMissingId", "This group-message task has no WeChat message ID to delete."));
            }

            var account = await _accounts.GetObjectAsync(z => z.Id == task.MpAccountId).ConfigureAwait(false);
            EnsureAccount(account);
            var result = await _gateway.DeleteGroupMessageAsync(account, task.RemoteMessageId, articleIndex)
                .ConfigureAwait(false);
            await _audit.RecordAsync(task.MpAccountId, Senparc.Weixin.PlatformType.MP, operatorName,
                "group-message.delete", result.Success, task.RemoteMessageId, result.ErrorCode).ConfigureAwait(false);
            if (!result.Success)
            {
                throw new InvalidOperationException(result.ErrorMessage ?? WeixinManagerResource.Get(
                    "Operations.GroupSubmitFailed", "Failed to submit the group task."));
            }

            task.RecordRemoteStatus("deleted");
            await _groupTasks.SaveObjectAsync(task).ConfigureAwait(false);
        }

        public async Task<object> GetGroupMessageSpeedAsync(int accountId)
        {
            var account = await _accounts.GetObjectAsync(z => z.Id == accountId).ConfigureAwait(false);
            EnsureAccount(account);
            return await _gateway.GetGroupMessageSpeedAsync(account).ConfigureAwait(false);
        }

        public async Task SetGroupMessageSpeedAsync(int accountId, int speed, string operatorName)
        {
            if (speed < 0 || speed > 4)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Operations.SpeedInvalid", "Group-message speed must be between 0 and 4."));
            }

            var account = await _accounts.GetObjectAsync(z => z.Id == accountId).ConfigureAwait(false);
            EnsureAccount(account);
            var result = await _gateway.SetGroupMessageSpeedAsync(account, speed).ConfigureAwait(false);
            await _audit.RecordAsync(accountId, Senparc.Weixin.PlatformType.MP, operatorName,
                "group-message.speed", result.Success, speed.ToString(), result.ErrorCode).ConfigureAwait(false);
            if (!result.Success)
            {
                throw new InvalidOperationException(result.ErrorMessage ?? WeixinManagerResource.Get(
                    "Operations.GroupSubmitFailed", "Failed to submit the group task."));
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

/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinWorkCustomerServiceService.cs
    File description: WeCom customer-service account, session and message workflows.

    Created by: Senparc - 20261227

----------------------------------------------------------------*/

using Senparc.Weixin;
using Senparc.Weixin.Entities;
using Senparc.Weixin.Work.AdvancedAPIs.WeChatCustomerService;
using Senparc.Weixin.Work.Containers;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    /// <summary>
    /// Executes the WeCom WeChat customer-service APIs with the account
    /// credentials already protected by WeixinManager.
    /// </summary>
    public sealed class WeixinWorkCustomerServiceService
    {
        private const int DefaultTimeout = 15000;
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinAuditLogService _audit;

        public WeixinWorkCustomerServiceService(
            WeixinPlatformAccountService accounts,
            WeixinAuditLogService audit)
        {
            _accounts = accounts ?? throw new ArgumentNullException(nameof(accounts));
            _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        }

        public async Task<WeixinWorkCustomerServiceAccountList> ListAccountsAsync(
            int accountId,
            int offset,
            int limit,
            string operatorName)
        {
            WeixinPlatformAccount account = null;
            const string action = "work-weixin.customer-service.account-list";
            try
            {
                account = await GetWorkAccountAsync(accountId).ConfigureAwait(false);
                EnsureEnabledWorkAccount(account);
                WeixinWorkCustomerServiceValidation.ValidatePage(offset, limit);

                var token = await GetAccessTokenAsync(account).ConfigureAwait(false);
                var response = await WeChatCustomerServiceApi.GetAccountListAsync(
                    token,
                    new KfAccountListRequest
                    {
                        offset = offset,
                        limit = limit
                    },
                    DefaultTimeout).ConfigureAwait(false);
                EnsureSuccess(response, "客服账号列表");

                var result = new WeixinWorkCustomerServiceAccountList(
                    account.Id,
                    account.Name,
                    offset,
                    limit,
                    (response.account_list ?? Array.Empty<KfAccount>())
                        .Where(z => z != null && !string.IsNullOrWhiteSpace(z.open_kfid))
                        .Select(z => new WeixinWorkCustomerServiceAccount(
                            z.open_kfid,
                            z.name,
                            z.avatar,
                            z.manage_privilege))
                        .ToList());
                await RecordAuditAsync(
                    account,
                    operatorName,
                    action,
                    true,
                    $"offset={offset};limit={limit};accounts={result.Accounts.Count}",
                    null).ConfigureAwait(false);
                return result;
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(account, accountId, operatorName, action, ex)
                    .ConfigureAwait(false);
                throw;
            }
        }

        public async Task<WeixinWorkCustomerServiceServicerList> ListServicersAsync(
            int accountId,
            string openKfId,
            string operatorName)
        {
            WeixinPlatformAccount account = null;
            const string action = "work-weixin.customer-service.servicer-list";
            try
            {
                account = await GetWorkAccountAsync(accountId).ConfigureAwait(false);
                EnsureEnabledWorkAccount(account);
                openKfId = WeixinWorkCustomerServiceValidation.NormalizeId(
                    openKfId, "客服账号 ID");

                var token = await GetAccessTokenAsync(account).ConfigureAwait(false);
                var response = await WeChatCustomerServiceApi.GetServicerListAsync(
                    token, openKfId, DefaultTimeout).ConfigureAwait(false);
                EnsureSuccess(response, "客服人员列表");

                var result = new WeixinWorkCustomerServiceServicerList(
                    account.Id,
                    openKfId,
                    (response.servicer_list ?? Array.Empty<KfServicer>())
                        .Where(z => z != null && !string.IsNullOrWhiteSpace(z.userid))
                        .Select(z => new WeixinWorkCustomerServiceServicer(
                            z.userid,
                            z.status,
                            z.stop_type,
                            z.department_id))
                        .ToList());
                await RecordAuditAsync(
                    account,
                    operatorName,
                    action,
                    true,
                    $"openKfId={openKfId};servicers={result.Servicers.Count}",
                    null).ConfigureAwait(false);
                return result;
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(account, accountId, operatorName, action, ex)
                    .ConfigureAwait(false);
                throw;
            }
        }

        public async Task<WeixinWorkCustomerServiceState> GetServiceStateAsync(
            int accountId,
            string openKfId,
            string externalUserId,
            string operatorName)
        {
            WeixinPlatformAccount account = null;
            const string action = "work-weixin.customer-service.service-state";
            try
            {
                account = await GetWorkAccountAsync(accountId).ConfigureAwait(false);
                EnsureEnabledWorkAccount(account);
                openKfId = WeixinWorkCustomerServiceValidation.NormalizeId(
                    openKfId, "客服账号 ID");
                externalUserId = WeixinWorkCustomerServiceValidation.NormalizeId(
                    externalUserId, "客户 UserId");

                var token = await GetAccessTokenAsync(account).ConfigureAwait(false);
                var response = await WeChatCustomerServiceApi.GetServiceStateAsync(
                    token,
                    new KfServiceStateRequest
                    {
                        open_kfid = openKfId,
                        external_userid = externalUserId
                    },
                    DefaultTimeout).ConfigureAwait(false);
                EnsureSuccess(response, "客服服务状态");

                var result = new WeixinWorkCustomerServiceState(
                    openKfId,
                    externalUserId,
                    response.service_state,
                    response.servicer_userid);
                await RecordAuditAsync(
                    account,
                    operatorName,
                    action,
                    true,
                    $"openKfId={openKfId};externalUserId={externalUserId};state={result.ServiceState}",
                    null).ConfigureAwait(false);
                return result;
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(account, accountId, operatorName, action, ex)
                    .ConfigureAwait(false);
                throw;
            }
        }

        public async Task<WeixinWorkCustomerServiceStateTransfer> TransferServiceStateAsync(
            int accountId,
            string openKfId,
            string externalUserId,
            int serviceState,
            string servicerUserId,
            string operatorName)
        {
            WeixinPlatformAccount account = null;
            const string action = "work-weixin.customer-service.transfer-state";
            try
            {
                account = await GetWorkAccountAsync(accountId).ConfigureAwait(false);
                EnsureEnabledWorkAccount(account);
                openKfId = WeixinWorkCustomerServiceValidation.NormalizeId(
                    openKfId, "客服账号 ID");
                externalUserId = WeixinWorkCustomerServiceValidation.NormalizeId(
                    externalUserId, "客户 UserId");
                WeixinWorkCustomerServiceValidation.ValidateServiceState(serviceState);
                servicerUserId = string.IsNullOrWhiteSpace(servicerUserId)
                    ? null
                    : WeixinWorkCustomerServiceValidation.NormalizeId(
                        servicerUserId, "客服人员 UserId");
                if (serviceState == 1 && string.IsNullOrWhiteSpace(servicerUserId))
                {
                    throw new ArgumentException(
                        "将客户转入接待中状态时必须指定客服人员 UserId。",
                        nameof(servicerUserId));
                }

                var token = await GetAccessTokenAsync(account).ConfigureAwait(false);
                var response = await WeChatCustomerServiceApi.TransferServiceStateAsync(
                    token,
                    new KfServiceStateTransferRequest
                    {
                        open_kfid = openKfId,
                        external_userid = externalUserId,
                        service_state = serviceState,
                        servicer_userid = servicerUserId
                    },
                    DefaultTimeout).ConfigureAwait(false);
                EnsureSuccess(response, "客服服务状态转接");

                var result = new WeixinWorkCustomerServiceStateTransfer(
                    openKfId,
                    externalUserId,
                    serviceState,
                    servicerUserId,
                    response.msg_code);
                await RecordAuditAsync(
                    account,
                    operatorName,
                    action,
                    true,
                    $"openKfId={openKfId};externalUserId={externalUserId};state={serviceState};servicer={servicerUserId ?? string.Empty}",
                    null).ConfigureAwait(false);
                return result;
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(account, accountId, operatorName, action, ex)
                    .ConfigureAwait(false);
                throw;
            }
        }

        public async Task<WeixinWorkCustomerServiceMessageSync> SyncMessagesAsync(
            int accountId,
            string openKfId,
            string syncToken,
            string cursor,
            int limit,
            string operatorName)
        {
            WeixinPlatformAccount account = null;
            const string action = "work-weixin.customer-service.sync-messages";
            try
            {
                account = await GetWorkAccountAsync(accountId).ConfigureAwait(false);
                EnsureEnabledWorkAccount(account);
                openKfId = WeixinWorkCustomerServiceValidation.NormalizeId(
                    openKfId, "客服账号 ID");
                syncToken = WeixinWorkCustomerServiceValidation.NormalizeSyncToken(syncToken);
                cursor = string.IsNullOrWhiteSpace(cursor)
                    ? null
                    : WeixinWorkCustomerServiceValidation.NormalizeSyncToken(cursor);
                WeixinWorkCustomerServiceValidation.ValidateSyncLimit(limit);

                var token = await GetAccessTokenAsync(account).ConfigureAwait(false);
                var response = await WeChatCustomerServiceApi.SyncMessagesAsync(
                    token,
                    new KfSyncMessageRequest
                    {
                        open_kfid = openKfId,
                        token = syncToken,
                        cursor = cursor,
                        limit = limit
                    },
                    DefaultTimeout).ConfigureAwait(false);
                EnsureSuccess(response, "客服消息同步");

                var messages = (response.msg_list ?? Array.Empty<KfMessage>())
                    .Where(z => z != null)
                    .Select(ToMessage)
                    .ToList();
                var result = new WeixinWorkCustomerServiceMessageSync(
                    openKfId,
                    response.next_cursor,
                    response.has_more != 0,
                    messages);
                await RecordAuditAsync(
                    account,
                    operatorName,
                    action,
                    true,
                    $"openKfId={openKfId};messages={messages.Count};hasMore={result.HasMore}",
                    null).ConfigureAwait(false);
                return result;
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(account, accountId, operatorName, action, ex)
                    .ConfigureAwait(false);
                throw;
            }
        }

        public async Task<WeixinWorkCustomerServiceSendResult> SendTextAsync(
            int accountId,
            string openKfId,
            string externalUserId,
            string content,
            string messageId,
            string operatorName)
        {
            WeixinPlatformAccount account = null;
            const string action = "work-weixin.customer-service.send-text";
            try
            {
                account = await GetWorkAccountAsync(accountId).ConfigureAwait(false);
                EnsureEnabledWorkAccount(account);
                openKfId = WeixinWorkCustomerServiceValidation.NormalizeId(
                    openKfId, "客服账号 ID");
                externalUserId = WeixinWorkCustomerServiceValidation.NormalizeId(
                    externalUserId, "客户 UserId");
                content = WeixinWorkCustomerServiceValidation.NormalizeText(content);
                messageId = string.IsNullOrWhiteSpace(messageId)
                    ? null
                    : WeixinWorkCustomerServiceValidation.NormalizeId(
                        messageId, "消息 ID");

                var token = await GetAccessTokenAsync(account).ConfigureAwait(false);
                var response = await WeChatCustomerServiceApi.SendMessageAsync(
                    token,
                    new KfSendMessageRequest
                    {
                        touser = externalUserId,
                        open_kfid = openKfId,
                        msgid = messageId,
                        msgtype = "text",
                        text = new KfTextMessage { content = content }
                    },
                    DefaultTimeout).ConfigureAwait(false);
                EnsureSuccess(response, "客服文本消息发送");

                var result = new WeixinWorkCustomerServiceSendResult(
                    openKfId,
                    externalUserId,
                    response.msgid);
                await RecordAuditAsync(
                    account,
                    operatorName,
                    action,
                    true,
                    $"openKfId={openKfId};externalUserId={externalUserId};msgid={response.msgid ?? string.Empty}",
                    null).ConfigureAwait(false);
                return result;
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(account, accountId, operatorName, action, ex)
                    .ConfigureAwait(false);
                throw;
            }
        }

        private async Task<WeixinPlatformAccount> GetWorkAccountAsync(int accountId)
        {
            var account = await _accounts.GetObjectAsync(
                z => z.Id == accountId && z.PlatformType == PlatformType.Work)
                .ConfigureAwait(false);
            if (account == null)
            {
                throw new InvalidOperationException(
                    "未找到企业微信配置，请先在微信统一配置中创建企业微信账号。");
            }

            return account;
        }

        private static void EnsureEnabledWorkAccount(WeixinPlatformAccount account)
        {
            if (!account.Enabled)
            {
                throw new InvalidOperationException("企业微信配置已停用，无法执行客服操作。");
            }
        }

        private async Task<string> GetAccessTokenAsync(WeixinPlatformAccount account)
        {
            var secret = _accounts.Unprotect(account.WeixinCorpSecretProtected);
            if (string.IsNullOrWhiteSpace(account.WeixinCorpId) ||
                string.IsNullOrWhiteSpace(secret))
            {
                throw new InvalidOperationException(
                    "企业微信配置不完整，请配置 CorpId 和企业微信 Secret。");
            }

            await AccessTokenContainer.RegisterAsync(account.WeixinCorpId, secret)
                .ConfigureAwait(false);
            var tokenResult = await AccessTokenContainer.GetTokenResultAsync(
                account.WeixinCorpId, secret, true).ConfigureAwait(false);
            if (tokenResult == null || string.IsNullOrWhiteSpace(tokenResult.access_token))
            {
                throw new InvalidOperationException(
                    "企业微信访问令牌接口未返回有效 AccessToken。");
            }

            return tokenResult.access_token;
        }

        private async Task RecordFailureAsync(
            WeixinPlatformAccount account,
            int accountId,
            string operatorName,
            string action,
            Exception exception)
        {
            await _audit.RecordAsync(
                account?.Id ?? accountId,
                PlatformType.Work,
                operatorName,
                action,
                false,
                null,
                GetAuditErrorCode(exception)).ConfigureAwait(false);
        }

        private async Task RecordAuditAsync(
            WeixinPlatformAccount account,
            string operatorName,
            string action,
            bool success,
            string detail,
            string errorCode)
        {
            await _audit.RecordAsync(
                account.Id,
                PlatformType.Work,
                operatorName,
                action,
                success,
                detail,
                errorCode).ConfigureAwait(false);
        }

        private static void EnsureSuccess(WorkJsonResult result, string operation)
        {
            if (result == null)
            {
                throw new InvalidOperationException(
                    $"企业微信{operation}接口未返回结果。");
            }

            var errorCode = Convert.ToInt32(result.errcode, CultureInfo.InvariantCulture);
            if (errorCode != 0)
            {
                throw new WeixinWorkCustomerServiceException(
                    operation, errorCode, result.errmsg);
            }
        }

        private static WeixinWorkCustomerServiceMessage ToMessage(KfMessage message)
        {
            var content = message.text?.content;
            var mediaId = message.image?.media_id
                ?? message.voice?.media_id
                ?? message.video?.media_id
                ?? message.file?.media_id;
            return new WeixinWorkCustomerServiceMessage(
                message.msgid,
                message.open_kfid,
                message.external_userid,
                message.send_time,
                message.origin,
                message.servicer_userid,
                message.msgtype,
                content,
                mediaId);
        }

        private static string GetAuditErrorCode(Exception exception)
            => exception is WeixinWorkCustomerServiceException workException
                ? workException.ErrorCode.ToString(CultureInfo.InvariantCulture)
                : exception.GetType().Name;
    }

    public static class WeixinWorkCustomerServiceValidation
    {
        public const int MaximumPageSize = 100;
        public const int MaximumSyncPageSize = 1000;
        public const int MaximumTextLength = 2048;

        public static void ValidatePage(int offset, int limit)
        {
            if (offset < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(offset));
            }

            if (limit < 1 || limit > MaximumPageSize)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(limit),
                    $"客服账号列表数量必须在 1 到 {MaximumPageSize} 之间。");
            }
        }

        public static void ValidateSyncLimit(int limit)
        {
            if (limit < 1 || limit > MaximumSyncPageSize)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(limit),
                    $"客服消息同步数量必须在 1 到 {MaximumSyncPageSize} 之间。");
            }
        }

        public static void ValidateServiceState(int serviceState)
        {
            if (serviceState < 0 || serviceState > 2)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(serviceState),
                    "客服服务状态必须是 0（未接待）、1（接待中）或 2（已结束）。");
            }
        }

        public static string NormalizeId(string value, string fieldName)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException($"{fieldName}不能为空。", nameof(value));
            }

            var normalized = value.Trim();
            if (normalized.Length > 128 ||
                normalized.Any(char.IsWhiteSpace) ||
                normalized.Any(char.IsControl))
            {
                throw new ArgumentException(
                    $"{fieldName}长度不能超过 128 个字符且不能包含空白或控制字符。",
                    nameof(value));
            }

            return normalized;
        }

        public static string NormalizeSyncToken(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("客服消息同步 token 不能为空。", nameof(value));
            }

            var normalized = value.Trim();
            if (normalized.Length > 512 ||
                normalized.Any(char.IsWhiteSpace) ||
                normalized.Any(char.IsControl))
            {
                throw new ArgumentException(
                    "客服消息同步 token 长度不能超过 512 个字符且不能包含空白或控制字符。",
                    nameof(value));
            }

            return normalized;
        }

        public static string NormalizeText(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("客服文本消息不能为空。", nameof(value));
            }

            var normalized = value.Trim();
            if (normalized.Length > MaximumTextLength)
            {
                throw new ArgumentException(
                    $"客服文本消息不能超过 {MaximumTextLength} 个字符。",
                    nameof(value));
            }

            return normalized;
        }
    }

    public sealed class WeixinWorkCustomerServiceException : InvalidOperationException
    {
        public WeixinWorkCustomerServiceException(
            string operation,
            int errorCode,
            string message)
            : base($"{operation}失败（{errorCode}）：{message ?? "企业微信未返回错误描述。"}")
        {
            ErrorCode = errorCode;
        }

        public int ErrorCode { get; }
    }

    public sealed record WeixinWorkCustomerServiceAccountList(
        int AccountId,
        string AccountName,
        int Offset,
        int Limit,
        IReadOnlyList<WeixinWorkCustomerServiceAccount> Accounts);

    public sealed record WeixinWorkCustomerServiceAccount(
        string OpenKfId,
        string Name,
        string Avatar,
        bool ManagePrivilege);

    public sealed record WeixinWorkCustomerServiceServicerList(
        int AccountId,
        string OpenKfId,
        IReadOnlyList<WeixinWorkCustomerServiceServicer> Servicers);

    public sealed record WeixinWorkCustomerServiceServicer(
        string UserId,
        int Status,
        int StopType,
        long? DepartmentId);

    public sealed record WeixinWorkCustomerServiceState(
        string OpenKfId,
        string ExternalUserId,
        int ServiceState,
        string ServicerUserId);

    public sealed record WeixinWorkCustomerServiceStateTransfer(
        string OpenKfId,
        string ExternalUserId,
        int ServiceState,
        string ServicerUserId,
        string MessageCode);

    public sealed record WeixinWorkCustomerServiceMessageSync(
        string OpenKfId,
        string NextCursor,
        bool HasMore,
        IReadOnlyList<WeixinWorkCustomerServiceMessage> Messages);

    public sealed record WeixinWorkCustomerServiceMessage(
        string MessageId,
        string OpenKfId,
        string ExternalUserId,
        long SendTime,
        int Origin,
        string ServicerUserId,
        string MessageType,
        string Content,
        string MediaId);

    public sealed record WeixinWorkCustomerServiceSendResult(
        string OpenKfId,
        string ExternalUserId,
        string MessageId);
}

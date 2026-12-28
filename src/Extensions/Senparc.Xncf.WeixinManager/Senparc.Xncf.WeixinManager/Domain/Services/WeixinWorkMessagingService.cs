/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinWorkMessagingService.cs
    File description: Operator-facing WeCom application text messaging workflow.

    Created by: Senparc - 20261226

----------------------------------------------------------------*/

using Newtonsoft.Json.Linq;
using Senparc.Weixin;
using Senparc.Weixin.Work.AdvancedAPIs;
using Senparc.Weixin.Work.Containers;
using System;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    public sealed class WeixinWorkMessagingService
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinAuditLogService _audit;

        public WeixinWorkMessagingService(
            WeixinPlatformAccountService accounts,
            WeixinAuditLogService audit)
        {
            _accounts = accounts;
            _audit = audit;
        }

        public async Task<JObject> SendTextAsync(
            int accountId,
            string agentId,
            string content,
            string toUser,
            string toParty,
            string toTag,
            bool safe,
            bool duplicateCheck,
            int duplicateCheckInterval,
            string operatorName)
        {
            var account = await _accounts.GetObjectAsync(
                z => z.Id == accountId && z.PlatformType == PlatformType.Work)
                .ConfigureAwait(false);
            if (account == null || !account.Enabled)
            {
                throw new InvalidOperationException("An enabled WeCom account is required.");
            }

            var secret = _accounts.Unprotect(account.WeixinCorpSecretProtected);
            if (string.IsNullOrWhiteSpace(account.WeixinCorpId)
                || string.IsNullOrWhiteSpace(secret)
                || string.IsNullOrWhiteSpace(agentId))
            {
                throw new InvalidOperationException(
                    "Configure CorpId, CorpSecret and an application AgentId first.");
            }
            if (string.IsNullOrWhiteSpace(content) || System.Text.Encoding.UTF8.GetByteCount(content.Trim()) > 2048)
            {
                throw new InvalidOperationException(
                    "Text content is required and cannot exceed 2048 UTF-8 bytes.");
            }
            if (string.IsNullOrWhiteSpace(toUser)
                && string.IsNullOrWhiteSpace(toParty)
                && string.IsNullOrWhiteSpace(toTag))
            {
                throw new InvalidOperationException(
                    "Select at least one user, department or tag recipient.");
            }
            if (duplicateCheckInterval < 1 || duplicateCheckInterval > 14400)
            {
                throw new InvalidOperationException(
                    "Duplicate-check interval must be between 1 and 14400 seconds.");
            }

            try
            {
                await AccessTokenContainer.RegisterAsync(account.WeixinCorpId, secret)
                    .ConfigureAwait(false);
                var token = await AccessTokenContainer.GetTokenResultAsync(
                    account.WeixinCorpId, secret, true).ConfigureAwait(false);
                if (string.IsNullOrWhiteSpace(token?.access_token))
                {
                    throw new InvalidOperationException("WeCom access token was not returned.");
                }

                var response = await MassApi.SendTextAsync(
                    token.access_token,
                    agentId.Trim(),
                    content.Trim(),
                    toUser?.Trim(),
                    toParty?.Trim(),
                    toTag?.Trim(),
                    safe ? 1 : 0,
                    duplicateCheck ? 1 : 0,
                    duplicateCheckInterval);
                var payload = JObject.Parse(
                    Newtonsoft.Json.JsonConvert.SerializeObject(response));
                EnsureSuccess(payload);
                await _audit.RecordAsync(
                    account.Id,
                    PlatformType.Work,
                    operatorName,
                    "work-weixin.send-text",
                    true,
                    $"agent:{agentId.Trim()}").ConfigureAwait(false);
                return payload;
            }
            catch (Exception ex)
            {
                await _audit.RecordAsync(
                    account.Id,
                    PlatformType.Work,
                    operatorName,
                    "work-weixin.send-text",
                    false,
                    ex.Message).ConfigureAwait(false);
                throw;
            }
        }

        private static void EnsureSuccess(JObject payload)
        {
            if ((payload["errcode"]?.Value<int>() ?? 0) != 0)
            {
                throw new InvalidOperationException(
                    payload.Value<string>("errmsg") ?? "WeCom message delivery failed.");
            }
        }
    }
}

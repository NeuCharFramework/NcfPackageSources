/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinMiniProgramService.cs
    File description: Operator-facing Mini Program diagnostics workflows.

    Created by: Senparc - 20261226

----------------------------------------------------------------*/

using Newtonsoft.Json.Linq;
using Senparc.Weixin;
using Senparc.Weixin.WxOpen.AdvancedAPIs.Operation;
using Senparc.Weixin.WxOpen.Containers;
using System;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    public sealed class WeixinMiniProgramService
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinAuditLogService _audit;

        public WeixinMiniProgramService(
            WeixinPlatformAccountService accounts,
            WeixinAuditLogService audit)
        {
            _accounts = accounts;
            _audit = audit;
        }

        public async Task<WeixinMiniProgramDiagnostics> GetDiagnosticsAsync(
            int accountId, string operatorName)
        {
            var account = await _accounts.GetObjectAsync(
                z => z.Id == accountId && z.PlatformType == PlatformType.WxOpen)
                .ConfigureAwait(false);
            if (account == null)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "MiniProgram.NoConfig", "No Mini Program configuration was found."));
            }
            if (!account.Enabled)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "MiniProgram.Disabled", "The Mini Program configuration is disabled."));
            }

            var secret = _accounts.Unprotect(account.WxOpenAppSecretProtected);
            if (string.IsNullOrWhiteSpace(account.WxOpenAppId) || string.IsNullOrWhiteSpace(secret))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "MiniProgram.ConnectionRequired", "Configure the Mini Program AppId and secret first."));
            }

            try
            {
                await AccessTokenContainer.RegisterAsync(account.WxOpenAppId, secret)
                    .ConfigureAwait(false);
                var token = await AccessTokenContainer.GetAccessTokenResultAsync(
                    account.WxOpenAppId, true).ConfigureAwait(false);
                if (string.IsNullOrWhiteSpace(token?.access_token))
                {
                    throw new InvalidOperationException("Mini Program access token was not returned.");
                }

                var versionResult = await OperationApi.GetVersionListAsync(account.WxOpenAppId)
                    .ConfigureAwait(false);
                var domainResult = await OperationApi.GetDomainInfoAsync(account.WxOpenAppId)
                    .ConfigureAwait(false);
                var versionJson = JObject.Parse(Newtonsoft.Json.JsonConvert.SerializeObject(versionResult));
                var domainJson = JObject.Parse(Newtonsoft.Json.JsonConvert.SerializeObject(domainResult));
                EnsureSuccess(versionJson);
                EnsureSuccess(domainJson);

                await _audit.RecordAsync(
                    account.Id,
                    PlatformType.WxOpen,
                    operatorName,
                    "mini-program.diagnostics",
                    true,
                    $"appid:{account.WxOpenAppId}").ConfigureAwait(false);
                return new WeixinMiniProgramDiagnostics(
                    account.Id,
                    account.Name,
                    account.WxOpenAppId,
                    versionJson,
                    domainJson,
                    DateTimeOffset.UtcNow);
            }
            catch (Exception ex)
            {
                await _audit.RecordAsync(
                    account.Id,
                    PlatformType.WxOpen,
                    operatorName,
                    "mini-program.diagnostics",
                    false,
                    ex.Message).ConfigureAwait(false);
                throw;
            }
        }

        private static void EnsureSuccess(JObject payload)
        {
            if (payload["errcode"] != null && payload["errcode"].Value<int>() != 0)
            {
                throw new InvalidOperationException(
                    payload["errmsg"]?.Value<string>() ?? "Mini Program API returned an error.");
            }
        }
    }

    public sealed record WeixinMiniProgramDiagnostics(
        int AccountId,
        string AccountName,
        string AppId,
        JObject VersionData,
        JObject DomainData,
        DateTimeOffset CheckedAt);
}

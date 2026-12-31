/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinAccountOperationService.cs
    File description: Provides weixin account operation service behavior for the module.

    Created by: Senparc - 20261217

    Modified by: Senparc - 20261218
    Change description: v1.1.0-preview.8 Add Weixin menu and page navigation management.

    Modified by: Senparc - 20261231
    Change description: v1.1.2-preview.12 Add audited, account-scoped API quota queries.

----------------------------------------------------------------*/

﻿/*----------------------------------------------------------------
    Copyright (C) 2026 Senparc

    File name: WeixinAccountOperationService.cs
    File description: Enable/disable and connectivity checks for Weixin platform accounts, with audit logging

    Created by: Senparc - 20261217

    Modified by: Senparc - 20261217
    Change description: v1.1.0-preview.7 Add account enable/disable, connectivity check and audit logging

----------------------------------------------------------------*/

using Senparc.CO2NET.Trace;
using Senparc.Weixin;
using Senparc.Weixin.Open.ComponentAPIs;
using Senparc.Xncf.WeixinManager.Domain.Capabilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MpTokens = Senparc.Weixin.MP.Containers.AccessTokenContainer;
using WorkTokens = Senparc.Weixin.Work.Containers.AccessTokenContainer;
using WxOpenTokens = Senparc.Weixin.WxOpen.Containers.AccessTokenContainer;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    public sealed record WeixinConnectivityResult(WeixinPlatformKind Platform, bool Success, string Code);
    public sealed record WeixinApiQuota(string Path, int DailyLimit, int Used, int Remaining);

    public class WeixinAccountOperationService
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinAuditLogService _auditLogs;

        public WeixinAccountOperationService(WeixinPlatformAccountService accounts, WeixinAuditLogService auditLogs)
        {
            _accounts = accounts;
            _auditLogs = auditLogs;
        }

        internal static IReadOnlyList<string> QuotaPaths(PlatformType platform) => platform switch
        {
            PlatformType.MP => ["/cgi-bin/user/get", "/cgi-bin/user/info", "/cgi-bin/menu/get",
                "/cgi-bin/message/template/send", "/cgi-bin/draft/batchget", "/cgi-bin/material/batchget_material"],
            PlatformType.WxOpen => ["/cgi-bin/message/subscribe/send", "/wxa/generate_urllink",
                "/wxa/generatescheme", "/wxa/getwxacodeunlimit", "/wxa/business/getuserphonenumber"],
            PlatformType.Open => ["/cgi-bin/component/api_create_preauthcode", "/cgi-bin/component/api_query_auth",
                "/cgi-bin/component/api_get_authorizer_info", "/cgi-bin/component/api_get_authorizer_list"],
            _ => []
        };

        internal static WeixinApiQuota ReadQuota(string path, int errorCode, int? limit, int? used, int? remaining)
        {
            if (errorCode != 0 || limit is not >= 0 || used is not >= 0 || remaining is not >= 0)
                throw new InvalidOperationException(WeixinManagerResource.Get("Quota.Failed"));
            return new(path, limit.Value, used.Value, remaining.Value);
        }

        public async Task<WeixinApiQuota> QueryQuotaAsync(int accountId, string path, string operatorName)
        {
            var account = await _accounts.GetObjectAsync(z => z.Id == accountId).ConfigureAwait(false);
            if (account == null || !account.Enabled || !QuotaPaths(account.PlatformType).Contains(path))
                throw new InvalidOperationException(WeixinManagerResource.Get("Quota.Failed"));

            WeixinApiQuota quota;
            try
            {
                static string Required(string value) => !string.IsNullOrWhiteSpace(value)
                    ? value : throw new InvalidOperationException(WeixinManagerResource.Get("Quota.Failed"));
                if (account.PlatformType == PlatformType.Open)
                {
                    var token = await ComponentApi.GetComponentAccessTokenAsync(Required(account.ComponentAppId),
                        Required(_accounts.Unprotect(account.ComponentSecretProtected)),
                        Required(_accounts.GetComponentVerifyTicket(account))).ConfigureAwait(false);
                    var response = await ComponentOpenApi.GetComponentQuotaAsync(
                        Required(token?.component_access_token), path).ConfigureAwait(false);
                    quota = ReadQuota(path, (int?)response?.errcode ?? -1, response?.quota?.daily_limit,
                        response?.quota?.used, response?.quota?.remain);
                }
                else
                {
                    Senparc.Weixin.MP.OpenAPIs.OpenApiJson.QuotaGetJsonResult response;
                    if (account.PlatformType == PlatformType.MP)
                    {
                        var id = Required(account.WeixinAppId);
                        await MpTokens.RegisterAsync(id, Required(_accounts.Unprotect(account.WeixinAppSecretProtected))).ConfigureAwait(false);
                        response = await Senparc.Weixin.MP.OpenAPIs.OpenApi.QuotaGetAsync(id, path).ConfigureAwait(false);
                    }
                    else
                    {
                        var id = Required(account.WxOpenAppId);
                        await WxOpenTokens.RegisterAsync(id, Required(_accounts.Unprotect(account.WxOpenAppSecretProtected))).ConfigureAwait(false);
                        response = await Senparc.Weixin.WxOpen.OpenAPIs.OpenApi.QuotaGetAsync(id, path).ConfigureAwait(false);
                    }
                    quota = ReadQuota(path, (int?)response?.errcode ?? -1, response?.quota?.daily_limit,
                        response?.quota?.used, response?.quota?.remain);
                }
            }
            catch (Exception ex) when (ex is InvalidOperationException or Senparc.Weixin.Exceptions.WeixinException
                or System.Net.Http.HttpRequestException or TimeoutException or TaskCanceledException
                or System.Security.Cryptography.CryptographicException or Newtonsoft.Json.JsonException)
            {
                await _auditLogs.RecordAsync(accountId, account.PlatformType, operatorName, "quota.get",
                    false, path, ex.GetType().Name).ConfigureAwait(false);
                throw new InvalidOperationException(WeixinManagerResource.Get("Quota.Failed"));
            }
            await _auditLogs.RecordAsync(accountId, account.PlatformType, operatorName, "quota.get", true, path)
                .ConfigureAwait(false);
            return quota;
        }

        /// <summary>Builds an audit line; only ids and masked identifiers are ever written.</summary>
        public static string BuildAuditMessage(string operatorName, string action, int accountId, string detail = null)
            => $"[WeixinManager.Audit] operator={operatorName ?? "unknown"} action={action} account={accountId}"
               + (string.IsNullOrEmpty(detail) ? "" : $" detail={detail}");

        public static void Audit(string operatorName, string action, int accountId, string detail = null)
            => SenparcTrace.SendCustomLog("WeixinManager.Audit", BuildAuditMessage(operatorName, action, accountId, detail));

        public async Task SetEnabledAsync(int accountId, bool enabled, string operatorName)
        {
            var account = await _accounts.GetObjectAsync(z => z.Id == accountId).ConfigureAwait(false)
                ?? throw new InvalidOperationException("微信配置不存在。");
            account.SetEnabled(enabled);
            await _accounts.SaveObjectAsync(account).ConfigureAwait(false);
            Audit(operatorName, enabled ? "enable" : "disable", accountId);
            await _auditLogs.RecordAsync(accountId, account.PlatformType, operatorName, enabled ? "enable" : "disable", true, null, null).ConfigureAwait(false);
        }

        /// <summary>
        /// Requests a fresh AccessToken through the Senparc.Weixin containers for every configured platform of one account.
        /// Disabled accounts are refused. Token values are discarded; only success and the Weixin error code are returned.
        /// </summary>
        public async Task<IReadOnlyList<WeixinConnectivityResult>> CheckAsync(int accountId, string operatorName)
        {
            var account = await _accounts.GetObjectAsync(z => z.Id == accountId).ConfigureAwait(false)
                ?? throw new InvalidOperationException("微信配置不存在。");
            if (!account.Enabled) throw new InvalidOperationException("微信配置已停用。");

            var results = new List<WeixinConnectivityResult>();

            var mpSecret = _accounts.Unprotect(account.WeixinAppSecretProtected);
            if (!string.IsNullOrWhiteSpace(account.WeixinAppId) && !string.IsNullOrEmpty(mpSecret))
            {
                results.Add(await RunAsync(WeixinPlatformKind.OfficialAccount, async () =>
                {
                    await MpTokens.RegisterAsync(account.WeixinAppId, mpSecret).ConfigureAwait(false);
                    var r = await MpTokens.GetAccessTokenResultAsync(account.WeixinAppId, true).ConfigureAwait(false);
                    var ok = !string.IsNullOrEmpty(r?.access_token);
                    return (ok, ok ? "0" : "NoToken");
                }).ConfigureAwait(false));
            }

            var wxSecret = _accounts.Unprotect(account.WxOpenAppSecretProtected);
            if (!string.IsNullOrWhiteSpace(account.WxOpenAppId) && !string.IsNullOrEmpty(wxSecret))
            {
                results.Add(await RunAsync(WeixinPlatformKind.MiniProgram, async () =>
                {
                    await WxOpenTokens.RegisterAsync(account.WxOpenAppId, wxSecret).ConfigureAwait(false);
                    var r = await WxOpenTokens.GetAccessTokenResultAsync(account.WxOpenAppId, true).ConfigureAwait(false);
                    var ok = !string.IsNullOrEmpty(r?.access_token);
                    return (ok, ok ? "0" : "NoToken");
                }).ConfigureAwait(false));
            }

            var corpSecret = _accounts.Unprotect(account.WeixinCorpSecretProtected);
            if (!string.IsNullOrWhiteSpace(account.WeixinCorpId) && !string.IsNullOrEmpty(corpSecret))
            {
                results.Add(await RunAsync(WeixinPlatformKind.WorkWeixin, async () =>
                {
                    await WorkTokens.RegisterAsync(account.WeixinCorpId, corpSecret).ConfigureAwait(false);
                    var r = await WorkTokens.GetTokenResultAsync(account.WeixinCorpId, corpSecret, true).ConfigureAwait(false);
                    var ok = !string.IsNullOrEmpty(r?.access_token);
                    return (ok, ok ? "0" : "NoToken");
                }).ConfigureAwait(false));
            }

            Audit(operatorName, "connectivity-check", accountId, $"checked={results.Count}");
            foreach (var result in results)
            {
                await _auditLogs.RecordAsync(accountId, ToPlatformType(result.Platform), operatorName, "connectivity-check", result.Success, null, result.Code).ConfigureAwait(false);
            }
            return results;
        }

        private static Senparc.Weixin.PlatformType ToPlatformType(WeixinPlatformKind platform)
            => platform switch
            {
                WeixinPlatformKind.OfficialAccount => Senparc.Weixin.PlatformType.MP,
                WeixinPlatformKind.MiniProgram => Senparc.Weixin.PlatformType.WxOpen,
                WeixinPlatformKind.Payment => Senparc.Weixin.PlatformType.TenPayV3,
                WeixinPlatformKind.WorkWeixin => Senparc.Weixin.PlatformType.Work,
                WeixinPlatformKind.OpenPlatform => Senparc.Weixin.PlatformType.Open,
                _ => Senparc.Weixin.PlatformType.MP
            };

        private static async Task<WeixinConnectivityResult> RunAsync(WeixinPlatformKind platform, Func<Task<(bool ok, string code)>> call)
        {
            try
            {
                var (ok, code) = await call().ConfigureAwait(false);
                return new WeixinConnectivityResult(platform, ok, code);
            }
            catch (Exception ex)
            {
                SenparcTrace.BaseExceptionLog(ex);
                return new WeixinConnectivityResult(platform, false, ex.GetType().Name);
            }
        }
    }
}

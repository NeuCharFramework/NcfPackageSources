/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinAccountOperationService.cs
    File description: Provides weixin account operation service behavior for the module.

    Created by: Senparc - 20261217

    Modified by: Senparc - 20261218
    Change description: v1.1.0-preview.8 Add Weixin menu and page navigation management.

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
using Senparc.Xncf.WeixinManager.Domain.Capabilities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MpTokens = Senparc.Weixin.MP.Containers.AccessTokenContainer;
using WorkTokens = Senparc.Weixin.Work.Containers.AccessTokenContainer;
using WxOpenTokens = Senparc.Weixin.WxOpen.Containers.AccessTokenContainer;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    public sealed record WeixinConnectivityResult(WeixinPlatformKind Platform, bool Success, string Code);

    public class WeixinAccountOperationService
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinAuditLogService _auditLogs;

        public WeixinAccountOperationService(WeixinPlatformAccountService accounts, WeixinAuditLogService auditLogs)
        {
            _accounts = accounts;
            _auditLogs = auditLogs;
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

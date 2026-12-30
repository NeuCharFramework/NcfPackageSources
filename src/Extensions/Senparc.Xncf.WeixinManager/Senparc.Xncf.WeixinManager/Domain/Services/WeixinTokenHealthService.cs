/*----------------------------------------------------------------
    Copyright (C) 2026 Senparc

    File name: WeixinTokenHealthService.cs
    File description: Read-only token and ticket state diagnostics per Weixin platform account

    Created by: Senparc - 20261217

    Modified by: Senparc - 20261217
    Change description: v1.1.0-preview.6 Add Weixin capability matrix and token health diagnostics

    Modified by: Senparc - 20261218
    Change description: v1.1.0-preview.8 Add Weixin menu and page navigation management.

----------------------------------------------------------------*/

using Senparc.Weixin.MP.Containers;
using Senparc.Xncf.WeixinManager.Domain.Capabilities;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MpAccessTokenContainer = Senparc.Weixin.MP.Containers.AccessTokenContainer;
using WorkAccessTokenContainer = Senparc.Weixin.Work.Containers.AccessTokenContainer;
using WorkJsApiTicketContainer = Senparc.Weixin.Work.Containers.JsApiTicketContainer;
using WxOpenAccessTokenContainer = Senparc.Weixin.WxOpen.Containers.AccessTokenContainer;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    public enum WeixinTokenState
    {
        /// <summary>The platform identifiers needed to look the token up are not configured.</summary>
        NotConfigured,
        /// <summary>No token is cached yet (never requested or the cache was cleared).</summary>
        NotCached,
        Valid,
        /// <summary>Remaining lifetime is below the warning threshold.</summary>
        Expiring,
        Expired
    }

    /// <summary>State of one token/ticket. Never carries the token value.</summary>
    public sealed record WeixinTokenStatus(
        WeixinPlatformKind Platform, string Kind, string MaskedIdentifier, WeixinTokenState State,
        DateTimeOffset? ExpireTime, long? SecondsRemaining);

    public class WeixinTokenHealthService
    {
        public static readonly TimeSpan ExpiringThreshold = TimeSpan.FromMinutes(10);

        private readonly WeixinPlatformAccountService _accounts;

        public WeixinTokenHealthService(WeixinPlatformAccountService accounts)
        {
            _accounts = accounts;
        }

        /// <summary>Classifies a cached expiry time; kept pure so it can be unit tested.</summary>
        public static WeixinTokenState Evaluate(DateTimeOffset? expireTime, DateTimeOffset now)
        {
            if (!expireTime.HasValue) return WeixinTokenState.NotCached;
            var remaining = expireTime.Value - now;
            if (remaining <= TimeSpan.Zero) return WeixinTokenState.Expired;
            return remaining <= ExpiringThreshold ? WeixinTokenState.Expiring : WeixinTokenState.Valid;
        }

        public static string Mask(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            return value.Length <= 6 ? new string('*', value.Length) : value.Substring(0, 3) + "***" + value.Substring(value.Length - 3);
        }

        /// <summary>Reads the cached token state of exactly one account without calling the Weixin servers.</summary>
        public async Task<IReadOnlyList<WeixinTokenStatus>> GetStatusesAsync(int accountId)
        {
            var account = await _accounts.GetObjectAsync(z => z.Id == accountId).ConfigureAwait(false);
            if (account == null) throw new InvalidOperationException("微信配置不存在。");

            var now = DateTimeOffset.Now;
            var result = new List<WeixinTokenStatus>();

            if (!string.IsNullOrWhiteSpace(account.WeixinAppId))
            {
                var id = account.WeixinAppId;
                result.Add(Build(WeixinPlatformKind.OfficialAccount, "AccessToken", id, now,
                    (await MpAccessTokenContainer.TryGetItemAsync(id).ConfigureAwait(false))?.AccessTokenExpireTime));
                result.Add(Build(WeixinPlatformKind.OfficialAccount, "JsApiTicket", id, now,
                    (await JsApiTicketContainer.TryGetItemAsync(id).ConfigureAwait(false))?.JsApiTicketExpireTime));
                result.Add(Build(WeixinPlatformKind.OfficialAccount, "CardApiTicket", id, now,
                    (await WxCardApiTicketContainer.TryGetItemAsync(id).ConfigureAwait(false))?.WxCardApiTicketExpireTime));
            }

            if (!string.IsNullOrWhiteSpace(account.WxOpenAppId))
            {
                var id = account.WxOpenAppId;
                result.Add(Build(WeixinPlatformKind.MiniProgram, "AccessToken", id, now,
                    (await WxOpenAccessTokenContainer.TryGetItemAsync(id).ConfigureAwait(false))?.AccessTokenExpireTime));
            }

            if (!string.IsNullOrWhiteSpace(account.WeixinCorpId))
            {
                // Work containers are keyed by CorpId + secret, so the stored secret is decrypted server-side only to build the key.
                var secret = _accounts.Unprotect(account.WeixinCorpSecretProtected);
                if (string.IsNullOrEmpty(secret))
                {
                    result.Add(new WeixinTokenStatus(WeixinPlatformKind.WorkWeixin, "AccessToken",
                        Mask(account.WeixinCorpId), WeixinTokenState.NotConfigured, null, null));
                }
                else
                {
                    var key = WorkAccessTokenContainer.BuildingKey(account.WeixinCorpId, secret);
                    result.Add(Build(WeixinPlatformKind.WorkWeixin, "AccessToken", account.WeixinCorpId, now,
                        (await WorkAccessTokenContainer.TryGetItemAsync(key).ConfigureAwait(false))?.ExpireTime));
                }
            }

            return result;
        }

        private static WeixinTokenStatus Build(WeixinPlatformKind platform, string kind, string identifier,
            DateTimeOffset now, DateTimeOffset? expire)
        {
            var state = Evaluate(expire, now);
            long? remaining = expire.HasValue ? Math.Max(0, (long)(expire.Value - now).TotalSeconds) : null;
            return new WeixinTokenStatus(platform, kind, Mask(identifier), state, expire, remaining);
        }
    }
}

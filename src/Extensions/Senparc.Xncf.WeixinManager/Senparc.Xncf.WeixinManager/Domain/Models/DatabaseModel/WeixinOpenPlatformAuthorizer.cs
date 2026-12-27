/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinOpenPlatformAuthorizer.cs
    File description: Stores an authorized Weixin Open Platform app and protected token state.

    Created by: Senparc - 20261226

    Modified by: Senparc - 20261227
    Change description: Support protected token rotation and callback revocation state.

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel
{
    [Table(Register.DATABASE_PREFIX + nameof(WeixinOpenPlatformAuthorizer))]
    [Serializable]
    public class WeixinOpenPlatformAuthorizer : EntityBase<int>
    {
        public int PlatformAccountId { get; private set; }

        [Required, MaxLength(100)]
        public string AuthorizerAppId { get; private set; }

        [MaxLength(4000)]
        public string AuthorizerRefreshTokenProtected { get; private set; }

        [MaxLength(4000)]
        public string AuthorizerAccessTokenProtected { get; private set; }

        public DateTime? AccessTokenExpiresAt { get; private set; }

        [MaxLength(200)]
        public string NickName { get; private set; }

        [MaxLength(200)]
        public string PrincipalName { get; private set; }

        [MaxLength(100)]
        public string ServiceTypeInfo { get; private set; }

        [MaxLength(4000)]
        public string FuncInfoJson { get; private set; }

        public bool Enabled { get; private set; }

        public DateTime? LastSyncedAt { get; private set; }

        private WeixinOpenPlatformAuthorizer() { }

        public static WeixinOpenPlatformAuthorizer Create(
            int platformAccountId,
            string authorizerAppId,
            string refreshTokenProtected,
            string accessTokenProtected,
            DateTime? accessTokenExpiresAt,
            string nickName,
            string principalName,
            string serviceTypeInfo,
            string funcInfoJson)
        {
            var item = new WeixinOpenPlatformAuthorizer();
            item.Update(
                platformAccountId,
                authorizerAppId,
                refreshTokenProtected,
                accessTokenProtected,
                accessTokenExpiresAt,
                nickName,
                principalName,
                serviceTypeInfo,
                funcInfoJson);
            return item;
        }

        public void Update(
            int platformAccountId,
            string authorizerAppId,
            string refreshTokenProtected,
            string accessTokenProtected,
            DateTime? accessTokenExpiresAt,
            string nickName,
            string principalName,
            string serviceTypeInfo,
            string funcInfoJson)
        {
            PlatformAccountId = platformAccountId;
            AuthorizerAppId = authorizerAppId?.Trim();
            AuthorizerRefreshTokenProtected = refreshTokenProtected;
            AuthorizerAccessTokenProtected = accessTokenProtected;
            AccessTokenExpiresAt = accessTokenExpiresAt;
            NickName = nickName?.Trim();
            PrincipalName = principalName?.Trim();
            ServiceTypeInfo = serviceTypeInfo?.Trim();
            FuncInfoJson = funcInfoJson;
            Enabled = true;
            LastSyncedAt = DateTime.UtcNow;
            SetUpdateTime(DateTime.UtcNow);
        }

        public void SetEnabled(bool enabled)
        {
            Enabled = enabled;
            SetUpdateTime(DateTime.UtcNow);
        }

        public void UpdateTokens(
            string refreshTokenProtected,
            string accessTokenProtected,
            DateTime? accessTokenExpiresAt)
        {
            if (!string.IsNullOrWhiteSpace(refreshTokenProtected))
            {
                AuthorizerRefreshTokenProtected = refreshTokenProtected;
            }
            if (!string.IsNullOrWhiteSpace(accessTokenProtected))
            {
                AuthorizerAccessTokenProtected = accessTokenProtected;
            }
            AccessTokenExpiresAt = accessTokenExpiresAt;
            Enabled = true;
            LastSyncedAt = DateTime.UtcNow;
            SetUpdateTime(DateTime.UtcNow);
        }

        public void UpdateInfo(
            string nickName,
            string principalName,
            string serviceTypeInfo,
            string funcInfoJson)
        {
            if (!string.IsNullOrWhiteSpace(nickName))
            {
                NickName = nickName.Trim();
            }
            if (!string.IsNullOrWhiteSpace(principalName))
            {
                PrincipalName = principalName.Trim();
            }
            if (!string.IsNullOrWhiteSpace(serviceTypeInfo))
            {
                ServiceTypeInfo = serviceTypeInfo.Trim();
            }
            if (!string.IsNullOrWhiteSpace(funcInfoJson))
            {
                FuncInfoJson = funcInfoJson;
            }

            LastSyncedAt = DateTime.UtcNow;
            SetUpdateTime(DateTime.UtcNow);
        }
    }
}

/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinPlatformAccount.cs
    File description: WeixinPlatformAccount related implementation

    Created by: Senparc - 20261215

    Modified by: Senparc - 20261216
    Change description: v1.1.0-preview.5 Add Weixin platform account management with protected credentials and localized administration

    Modified by: Senparc - 20261218
    Change description: v1.1.0-preview.8 Add Weixin menu and page navigation management.

    Modified by: Senparc - 20261227
    Change description: Persist protected Open Platform VerifyTicket callback state.

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using Senparc.Weixin;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel
{
    /// <summary>
    /// Stores one named Weixin configuration profile. Secret values are protected before
    /// persistence and are never exposed by the administrative DTO.
    /// </summary>
    [Table(Register.DATABASE_PREFIX + nameof(WeixinPlatformAccount))]
    [Serializable]
    public class WeixinPlatformAccount : EntityBase<int>
    {
        [Required, MaxLength(100)]
        public string Name { get; private set; }
        public PlatformType PlatformType { get; private set; }
        public bool Enabled { get; private set; }

        [MaxLength(100)] public string WeixinAppId { get; private set; }
        [MaxLength(4000)] public string WeixinAppSecretProtected { get; private set; }
        [MaxLength(4000)] public string TokenProtected { get; private set; }
        [MaxLength(4000)] public string EncodingAESKeyProtected { get; private set; }

        [MaxLength(100)] public string WxOpenAppId { get; private set; }
        [MaxLength(4000)] public string WxOpenAppSecretProtected { get; private set; }
        [MaxLength(4000)] public string WxOpenTokenProtected { get; private set; }
        [MaxLength(4000)] public string WxOpenEncodingAESKeyProtected { get; private set; }

        [MaxLength(100)] public string WeixinCorpId { get; private set; }
        [MaxLength(100)] public string WeixinCorpAgentId { get; private set; }
        [MaxLength(4000)] public string WeixinCorpSecretProtected { get; private set; }
        [MaxLength(4000)] public string WeixinCorpTokenProtected { get; private set; }
        [MaxLength(4000)] public string WeixinCorpEncodingAESKeyProtected { get; private set; }

        [MaxLength(100)] public string TenPayV3AppId { get; private set; }
        [MaxLength(4000)] public string TenPayV3AppSecretProtected { get; private set; }
        [MaxLength(100)] public string TenPayV3SubAppId { get; private set; }
        [MaxLength(4000)] public string TenPayV3SubAppSecretProtected { get; private set; }
        [MaxLength(100)] public string TenPayV3MchId { get; private set; }
        [MaxLength(100)] public string TenPayV3SubMchId { get; private set; }
        [MaxLength(4000)] public string TenPayV3KeyProtected { get; private set; }
        [MaxLength(4000)] public string TenPayV3CertPath { get; private set; }
        [MaxLength(4000)] public string TenPayV3CertSecretProtected { get; private set; }
        [MaxLength(4000)] public string TenPayV3PrivateKeyProtected { get; private set; }
        [MaxLength(100)] public string TenPayV3SerialNumber { get; private set; }
        [MaxLength(4000)] public string TenPayV3ApiV3KeyProtected { get; private set; }
        [MaxLength(4000)] public string TenPayV3TenPayPubKeyProtected { get; private set; }
        [MaxLength(100)] public string TenPayV3TenPayPubKeyId { get; private set; }
        [MaxLength(4000)] public string TenPayV3TenpayNotify { get; private set; }
        [MaxLength(4000)] public string TenPayV3WxOpenTenpayNotify { get; private set; }
        [MaxLength(20)] public string EncryptionType { get; private set; }

        [MaxLength(100)] public string ComponentAppId { get; private set; }
        [MaxLength(4000)] public string ComponentSecretProtected { get; private set; }
        [MaxLength(4000)] public string ComponentTokenProtected { get; private set; }
        [MaxLength(4000)] public string ComponentEncodingAESKeyProtected { get; private set; }
        [MaxLength(4000)] public string ComponentVerifyTicketProtected { get; private set; }
        public DateTime? ComponentVerifyTicketReceivedAt { get; private set; }
        [MaxLength(4000)] public string AgentUrl { get; private set; }
        [MaxLength(4000)] public string AgentTokenProtected { get; private set; }
        [MaxLength(4000)] public string SenparcWechatAgentKeyProtected { get; private set; }

        private WeixinPlatformAccount() { }

        public void Update(
            string name, PlatformType platformType, bool enabled,
            string weixinAppId, string weixinAppSecretProtected, string tokenProtected, string encodingAESKeyProtected,
            string wxOpenAppId, string wxOpenAppSecretProtected, string wxOpenTokenProtected, string wxOpenEncodingAESKeyProtected,
            string weixinCorpId, string weixinCorpAgentId, string weixinCorpSecretProtected, string weixinCorpTokenProtected, string weixinCorpEncodingAESKeyProtected,
            string tenPayV3AppId, string tenPayV3AppSecretProtected, string tenPayV3SubAppId, string tenPayV3SubAppSecretProtected,
            string tenPayV3MchId, string tenPayV3SubMchId, string tenPayV3KeyProtected, string tenPayV3CertPath, string tenPayV3CertSecretProtected,
            string tenPayV3PrivateKeyProtected, string tenPayV3SerialNumber, string tenPayV3ApiV3KeyProtected, string tenPayV3TenPayPubKeyProtected,
            string tenPayV3TenPayPubKeyId, string tenPayV3TenpayNotify, string tenPayV3WxOpenTenpayNotify, string encryptionType,
            string componentAppId, string componentSecretProtected, string componentTokenProtected, string componentEncodingAESKeyProtected,
            string agentUrl = null, string agentTokenProtected = null, string senparcWechatAgentKeyProtected = null)
        {
            Name = name?.Trim();
            PlatformType = platformType;
            Enabled = enabled;
            WeixinAppId = weixinAppId?.Trim();
            WeixinAppSecretProtected = weixinAppSecretProtected;
            TokenProtected = tokenProtected;
            EncodingAESKeyProtected = encodingAESKeyProtected;
            WxOpenAppId = wxOpenAppId?.Trim();
            WxOpenAppSecretProtected = wxOpenAppSecretProtected;
            WxOpenTokenProtected = wxOpenTokenProtected;
            WxOpenEncodingAESKeyProtected = wxOpenEncodingAESKeyProtected;
            WeixinCorpId = weixinCorpId?.Trim();
            WeixinCorpAgentId = weixinCorpAgentId?.Trim();
            WeixinCorpSecretProtected = weixinCorpSecretProtected;
            WeixinCorpTokenProtected = weixinCorpTokenProtected;
            WeixinCorpEncodingAESKeyProtected = weixinCorpEncodingAESKeyProtected;
            TenPayV3AppId = tenPayV3AppId?.Trim();
            TenPayV3AppSecretProtected = tenPayV3AppSecretProtected;
            TenPayV3SubAppId = tenPayV3SubAppId?.Trim();
            TenPayV3SubAppSecretProtected = tenPayV3SubAppSecretProtected;
            TenPayV3MchId = tenPayV3MchId?.Trim();
            TenPayV3SubMchId = tenPayV3SubMchId?.Trim();
            TenPayV3KeyProtected = tenPayV3KeyProtected;
            TenPayV3CertPath = tenPayV3CertPath?.Trim();
            TenPayV3CertSecretProtected = tenPayV3CertSecretProtected;
            TenPayV3PrivateKeyProtected = tenPayV3PrivateKeyProtected;
            TenPayV3SerialNumber = tenPayV3SerialNumber?.Trim();
            TenPayV3ApiV3KeyProtected = tenPayV3ApiV3KeyProtected;
            TenPayV3TenPayPubKeyProtected = tenPayV3TenPayPubKeyProtected;
            TenPayV3TenPayPubKeyId = tenPayV3TenPayPubKeyId?.Trim();
            TenPayV3TenpayNotify = tenPayV3TenpayNotify?.Trim();
            TenPayV3WxOpenTenpayNotify = tenPayV3WxOpenTenpayNotify?.Trim();
            EncryptionType = encryptionType?.Trim();
            ComponentAppId = componentAppId?.Trim();
            ComponentSecretProtected = componentSecretProtected;
            ComponentTokenProtected = componentTokenProtected;
            ComponentEncodingAESKeyProtected = componentEncodingAESKeyProtected;
            AgentUrl = agentUrl?.Trim();
            AgentTokenProtected = agentTokenProtected;
            SenparcWechatAgentKeyProtected = senparcWechatAgentKeyProtected;
            SetUpdateTime(DateTime.UtcNow);
        }

        public void SetEnabled(bool enabled) => Enabled = enabled;

        public void SetComponentVerifyTicket(string protectedTicket, DateTime receivedAt)
        {
            if (string.IsNullOrWhiteSpace(protectedTicket))
            {
                throw new ArgumentException("A protected component VerifyTicket is required.", nameof(protectedTicket));
            }

            ComponentVerifyTicketProtected = protectedTicket;
            ComponentVerifyTicketReceivedAt = receivedAt.ToUniversalTime();
            SetUpdateTime(DateTime.UtcNow);
        }

        public static WeixinPlatformAccount Create(string name, PlatformType platformType)
        {
            var configuration = new WeixinPlatformAccount();
            configuration.Update(name, platformType, true, null, null, null, null, null, null, null, null, null, null, null, null,
                null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null,
                null, null, null, null, null, null);
            return configuration;
        }
    }
}

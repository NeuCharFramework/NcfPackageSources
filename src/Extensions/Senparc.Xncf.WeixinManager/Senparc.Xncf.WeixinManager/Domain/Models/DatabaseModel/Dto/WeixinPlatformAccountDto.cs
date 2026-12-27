/*----------------------------------------------------------------
    Copyright (C) 2026 Senparc

    File name: WeixinPlatformAccountDto.cs
    File description: Data transfer model for Weixin platform account management

    Created by: Senparc - 20261216

    Modified by: Senparc - 20261216
    Change description: v1.1.0-preview.5 Add Weixin platform account management with protected credentials and localized administration

    Modified by: Senparc - 20261227
    Change description: Expose non-secret VerifyTicket receipt time for Open Platform administration.

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using Senparc.Weixin;
using System.ComponentModel.DataAnnotations;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto
{
    public class WeixinPlatformAccountDto : DtoBase
    {
        public int Id { get; set; }
        [Required, MaxLength(100)] public string Name { get; set; }
        public PlatformType PlatformType { get; set; } = PlatformType.MP;
        public bool Enabled { get; set; } = true;
        public string WeixinAppId { get; set; }
        public string WeixinAppSecret { get; set; }
        public string Token { get; set; }
        public string EncodingAESKey { get; set; }
        public string WxOpenAppId { get; set; }
        public string WxOpenAppSecret { get; set; }
        public string WxOpenToken { get; set; }
        public string WxOpenEncodingAESKey { get; set; }
        public string WeixinCorpId { get; set; }
        public string WeixinCorpAgentId { get; set; }
        public string WeixinCorpSecret { get; set; }
        public string WeixinCorpToken { get; set; }
        public string WeixinCorpEncodingAESKey { get; set; }
        public string TenPayV3AppId { get; set; }
        public string TenPayV3AppSecret { get; set; }
        public string TenPayV3SubAppId { get; set; }
        public string TenPayV3SubAppSecret { get; set; }
        public string TenPayV3MchId { get; set; }
        public string TenPayV3SubMchId { get; set; }
        public string TenPayV3Key { get; set; }
        public string TenPayV3CertPath { get; set; }
        public string TenPayV3CertSecret { get; set; }
        public string TenPayV3PrivateKey { get; set; }
        public string TenPayV3SerialNumber { get; set; }
        public string TenPayV3ApiV3Key { get; set; }
        public string TenPayV3TenPayPubKey { get; set; }
        public string TenPayV3TenPayPubKeyId { get; set; }
        public string TenPayV3TenpayNotify { get; set; }
        public string TenPayV3WxOpenTenpayNotify { get; set; }
        public string EncryptionType { get; set; } = "RSA";
        public string ComponentAppId { get; set; }
        public string ComponentSecret { get; set; }
        public string ComponentToken { get; set; }
        public string ComponentEncodingAESKey { get; set; }
        public System.DateTime? ComponentVerifyTicketReceivedAt { get; set; }
        public string AgentUrl { get; set; }
        public string AgentToken { get; set; }
        public string SenparcWechatAgentKey { get; set; }
        public bool HasSecrets { get; set; }
    }
}

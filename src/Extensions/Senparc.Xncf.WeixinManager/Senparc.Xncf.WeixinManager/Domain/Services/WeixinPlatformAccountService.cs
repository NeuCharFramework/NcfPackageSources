/*----------------------------------------------------------------
    Copyright (C) 2027 Senparc

    File name: WeixinPlatformAccountService.cs
    File description: Service for persisting and projecting Weixin platform account configurations

    Created by: Senparc - 20261216

    Modified by: Senparc - 20261216
    Change description: v1.1.0-preview.5 Add Weixin platform account management with protected credentials and localized administration

    Modified by: Senparc - 20261218
    Change description: v1.1.0-preview.8 Add Weixin menu and page navigation management.

    Modified by: Senparc - 20261227
    Change description: Store protected Open Platform VerifyTicket callback credentials.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.DataProtection;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Repository;
using Senparc.Ncf.Service;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    public class WeixinPlatformAccountService : ServiceBase<WeixinPlatformAccount>, IServiceBase<WeixinPlatformAccount>
    {
        private readonly IDataProtector _protector;

        public WeixinPlatformAccountService(
            IRepositoryBase<WeixinPlatformAccount> repo,
            IServiceProvider serviceProvider,
            IDataProtectionProvider dataProtectionProvider) : base(repo, serviceProvider)
        {
            _protector = dataProtectionProvider.CreateProtector("Senparc.Xncf.WeixinManager.WeixinPlatformAccount.v1");
        }

        public async Task<List<WeixinPlatformAccountDto>> GetDtosAsync()
        {
            var items = await GetFullListAsync(z => true, z => z.Id, OrderingType.Ascending).ConfigureAwait(false);
            return items.Select(ToDto).ToList();
        }

        public async Task<WeixinPlatformAccount> GetPrimaryAsync()
            => (await GetFullListAsync(z => true, z => z.Id, OrderingType.Ascending).ConfigureAwait(false)).FirstOrDefault();

        public WeixinPlatformAccountDto ToDto(WeixinPlatformAccount item)
        {
            return new WeixinPlatformAccountDto
            {
                Id = item.Id, Name = item.Name, PlatformType = item.PlatformType, Enabled = item.Enabled,
                WeixinAppId = item.WeixinAppId, WxOpenAppId = item.WxOpenAppId,
                WeixinCorpId = item.WeixinCorpId, WeixinCorpAgentId = item.WeixinCorpAgentId,
                TenPayV3AppId = item.TenPayV3AppId, TenPayV3SubAppId = item.TenPayV3SubAppId,
                TenPayV3MchId = item.TenPayV3MchId, TenPayV3SubMchId = item.TenPayV3SubMchId,
                TenPayV3CertPath = item.TenPayV3CertPath, TenPayV3SerialNumber = item.TenPayV3SerialNumber,
                TenPayV3TenPayPubKeyId = item.TenPayV3TenPayPubKeyId,
                TenPayV3TenpayNotify = item.TenPayV3TenpayNotify,
                TenPayV3WxOpenTenpayNotify = item.TenPayV3WxOpenTenpayNotify,
                EncryptionType = item.EncryptionType, ComponentAppId = item.ComponentAppId,
                ComponentVerifyTicketReceivedAt = item.ComponentVerifyTicketReceivedAt,
                AgentUrl = item.AgentUrl, HasSecrets = HasSecrets(item)
            };
        }

        public async Task<WeixinPlatformAccount> SaveAsync(WeixinPlatformAccountDto dto)
        {
            var duplicate = (await GetFullListAsync(z => z.PlatformType == dto.PlatformType)
                .ConfigureAwait(false))
                .Any(z => z.Id != dto.Id);
            if (duplicate)
            {
                throw new InvalidOperationException($"微信平台“{dto.PlatformType}”只能保存一个配置。");
            }

            var item = dto.Id > 0
                ? await GetObjectAsync(z => z.Id == dto.Id).ConfigureAwait(false)
                : WeixinPlatformAccount.Create(dto.Name, dto.PlatformType);
            if (item == null)
            {
                throw new InvalidOperationException("微信配置不存在。");
            }

            item.Update(
                dto.Name, dto.PlatformType, dto.Enabled, dto.WeixinAppId, ProtectOrKeep(dto.WeixinAppSecret, item.WeixinAppSecretProtected),
                ProtectOrKeep(dto.Token, item.TokenProtected), ProtectOrKeep(dto.EncodingAESKey, item.EncodingAESKeyProtected),
                dto.WxOpenAppId, ProtectOrKeep(dto.WxOpenAppSecret, item.WxOpenAppSecretProtected),
                ProtectOrKeep(dto.WxOpenToken, item.WxOpenTokenProtected), ProtectOrKeep(dto.WxOpenEncodingAESKey, item.WxOpenEncodingAESKeyProtected),
                dto.WeixinCorpId, dto.WeixinCorpAgentId, ProtectOrKeep(dto.WeixinCorpSecret, item.WeixinCorpSecretProtected),
                ProtectOrKeep(dto.WeixinCorpToken, item.WeixinCorpTokenProtected), ProtectOrKeep(dto.WeixinCorpEncodingAESKey, item.WeixinCorpEncodingAESKeyProtected),
                dto.TenPayV3AppId, ProtectOrKeep(dto.TenPayV3AppSecret, item.TenPayV3AppSecretProtected),
                dto.TenPayV3SubAppId, ProtectOrKeep(dto.TenPayV3SubAppSecret, item.TenPayV3SubAppSecretProtected),
                dto.TenPayV3MchId, dto.TenPayV3SubMchId, ProtectOrKeep(dto.TenPayV3Key, item.TenPayV3KeyProtected),
                dto.TenPayV3CertPath, ProtectOrKeep(dto.TenPayV3CertSecret, item.TenPayV3CertSecretProtected),
                ProtectOrKeep(dto.TenPayV3PrivateKey, item.TenPayV3PrivateKeyProtected), dto.TenPayV3SerialNumber,
                ProtectOrKeep(dto.TenPayV3ApiV3Key, item.TenPayV3ApiV3KeyProtected),
                ProtectOrKeep(dto.TenPayV3TenPayPubKey, item.TenPayV3TenPayPubKeyProtected),
                dto.TenPayV3TenPayPubKeyId, dto.TenPayV3TenpayNotify, dto.TenPayV3WxOpenTenpayNotify, dto.EncryptionType,
                dto.ComponentAppId, ProtectOrKeep(dto.ComponentSecret, item.ComponentSecretProtected),
                ProtectOrKeep(dto.ComponentToken, item.ComponentTokenProtected),
                ProtectOrKeep(dto.ComponentEncodingAESKey, item.ComponentEncodingAESKeyProtected),
                dto.AgentUrl, ProtectOrKeep(dto.AgentToken, item.AgentTokenProtected),
                ProtectOrKeep(dto.SenparcWechatAgentKey, item.SenparcWechatAgentKeyProtected));
            await SaveObjectAsync(item).ConfigureAwait(false);
            return item;
        }

        /// <summary>Server-side only: decrypts a stored secret for SDK calls. Never return the result to a client.</summary>
        public string Unprotect(string protectedValue)
            => string.IsNullOrWhiteSpace(protectedValue) ? null : _protector.Unprotect(protectedValue);

        public async Task<WeixinPlatformAccount> SaveComponentVerifyTicketAsync(
            int accountId,
            string componentVerifyTicket)
        {
            if (string.IsNullOrWhiteSpace(componentVerifyTicket))
            {
                throw new InvalidOperationException("The component VerifyTicket is required.");
            }
            if (componentVerifyTicket.Trim().Length > 4000)
            {
                throw new InvalidOperationException("The component VerifyTicket is too long.");
            }

            var item = await GetObjectAsync(z => z.Id == accountId).ConfigureAwait(false);
            if (item == null || item.PlatformType != Senparc.Weixin.PlatformType.Open)
            {
                throw new InvalidOperationException("The Open Platform account was not found.");
            }

            item.SetComponentVerifyTicket(
                _protector.Protect(componentVerifyTicket.Trim()),
                DateTime.UtcNow);
            await SaveObjectAsync(item).ConfigureAwait(false);
            return item;
        }

        public string GetComponentVerifyTicket(WeixinPlatformAccount item)
            => item == null ? null : Unprotect(item.ComponentVerifyTicketProtected);

        private string ProtectOrKeep(string value, string existing)
            => string.IsNullOrWhiteSpace(value) ? existing : _protector.Protect(value.Trim());

        private static bool HasSecrets(WeixinPlatformAccount item)
            => new[] { item.WeixinAppSecretProtected, item.TokenProtected, item.WxOpenAppSecretProtected,
                item.WeixinCorpSecretProtected, item.TenPayV3ApiV3KeyProtected, item.TenPayV3PrivateKeyProtected,
                item.ComponentSecretProtected, item.ComponentTokenProtected, item.ComponentEncodingAESKeyProtected,
                item.ComponentVerifyTicketProtected, item.AgentTokenProtected }.Any(z => !string.IsNullOrWhiteSpace(z));
    }
}

/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinOpenPlatformAuthorizerService.cs
    File description: Persists authorized Open Platform app tokens and profiles.

    Created by: Senparc - 20261226

----------------------------------------------------------------*/

using Microsoft.AspNetCore.DataProtection;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Repository;
using Senparc.Ncf.Service;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    public sealed class WeixinOpenPlatformAuthorizerService
        : ServiceBase<WeixinOpenPlatformAuthorizer>, IServiceBase<WeixinOpenPlatformAuthorizer>
    {
        private readonly IDataProtector _protector;

        public WeixinOpenPlatformAuthorizerService(
            IRepositoryBase<WeixinOpenPlatformAuthorizer> repo,
            IServiceProvider serviceProvider,
            IDataProtectionProvider dataProtectionProvider)
            : base(repo, serviceProvider)
        {
            _protector = dataProtectionProvider.CreateProtector(
                "Senparc.Xncf.WeixinManager.WeixinOpenPlatformAuthorizer.v1");
        }

        public async Task<List<WeixinOpenPlatformAuthorizer>> GetEnabledAsync(int platformAccountId)
            => (await GetFullListAsync(
                    z => z.PlatformAccountId == platformAccountId && z.Enabled,
                    z => z.Id,
                    OrderingType.Ascending).ConfigureAwait(false))
                .ToList();

        public async Task<WeixinOpenPlatformAuthorizer> SaveAuthorizationAsync(
            int platformAccountId,
            string authorizerAppId,
            string refreshToken,
            string accessToken,
            DateTime? accessTokenExpiresAt,
            string nickName,
            string principalName,
            string serviceTypeInfo,
            string funcInfoJson)
        {
            if (platformAccountId <= 0 || string.IsNullOrWhiteSpace(authorizerAppId))
            {
                throw new InvalidOperationException("An Open Platform account and authorizer AppId are required.");
            }
            if (string.IsNullOrWhiteSpace(refreshToken))
            {
                throw new InvalidOperationException("The authorizer refresh token was empty.");
            }

            var item = (await GetFullListAsync(
                    z => z.PlatformAccountId == platformAccountId
                         && z.AuthorizerAppId == authorizerAppId.Trim(),
                    z => z.Id,
                    OrderingType.Ascending).ConfigureAwait(false))
                .FirstOrDefault();
            var protectedRefreshToken = _protector.Protect(refreshToken.Trim());
            var protectedAccessToken = string.IsNullOrWhiteSpace(accessToken)
                ? item?.AuthorizerAccessTokenProtected
                : _protector.Protect(accessToken.Trim());

            if (item == null)
            {
                item = WeixinOpenPlatformAuthorizer.Create(
                    platformAccountId,
                    authorizerAppId,
                    protectedRefreshToken,
                    protectedAccessToken,
                    accessTokenExpiresAt,
                    nickName,
                    principalName,
                    serviceTypeInfo,
                    funcInfoJson);
            }
            else
            {
                item.Update(
                    platformAccountId,
                    authorizerAppId,
                    protectedRefreshToken,
                    protectedAccessToken,
                    accessTokenExpiresAt,
                    nickName,
                    principalName,
                    serviceTypeInfo,
                    funcInfoJson);
            }

            await SaveObjectAsync(item).ConfigureAwait(false);
            return item;
        }

        public string Unprotect(string protectedValue)
            => string.IsNullOrWhiteSpace(protectedValue)
                ? null
                : _protector.Unprotect(protectedValue);
    }
}

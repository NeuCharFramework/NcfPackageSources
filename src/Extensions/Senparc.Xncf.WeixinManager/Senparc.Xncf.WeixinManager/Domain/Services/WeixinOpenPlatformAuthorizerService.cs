/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinOpenPlatformAuthorizerService.cs
    File description: Persists authorized Open Platform app tokens and profiles.

    Created by: Senparc - 20261226

    Modified by: Senparc - 20261227
    Change description: Add safe token rotation and authorizer enable-state updates.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.DataProtection;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Core.Models;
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

        public async Task<PagedList<WeixinOpenPlatformAuthorizer>> GetEnabledPageAsync(
            int platformAccountId,
            int pageIndex,
            int pageSize)
        {
            pageIndex = Math.Max(1, pageIndex);
            pageSize = Math.Clamp(pageSize, 1, 100);
            return await GetObjectListAsync(
                    pageIndex,
                    pageSize,
                    z => z.PlatformAccountId == platformAccountId && z.Enabled,
                    z => z.Id,
                    OrderingType.Ascending)
                .ConfigureAwait(false);
        }

        public async Task<WeixinOpenPlatformAuthorizer> GetByIdAsync(
            int platformAccountId,
            int authorizerId,
            bool enabledOnly = true)
            => await GetObjectAsync(
                    z => z.PlatformAccountId == platformAccountId
                         && z.Id == authorizerId
                         && (!enabledOnly || z.Enabled))
                .ConfigureAwait(false);

        public async Task<WeixinOpenPlatformAuthorizer> GetAsync(
            int platformAccountId,
            string authorizerAppId)
            => (await GetFullListAsync(
                    z => z.PlatformAccountId == platformAccountId
                         && z.AuthorizerAppId == authorizerAppId.Trim(),
                    z => z.Id,
                    OrderingType.Ascending).ConfigureAwait(false))
                .FirstOrDefault();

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
            var effectiveExpiresAt = accessTokenExpiresAt ?? item?.AccessTokenExpiresAt;

            if (item == null)
            {
                item = WeixinOpenPlatformAuthorizer.Create(
                    platformAccountId,
                    authorizerAppId,
                    protectedRefreshToken,
                    protectedAccessToken,
                    effectiveExpiresAt,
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
                    effectiveExpiresAt,
                    string.IsNullOrWhiteSpace(nickName) ? item.NickName : nickName,
                    string.IsNullOrWhiteSpace(principalName) ? item.PrincipalName : principalName,
                    string.IsNullOrWhiteSpace(serviceTypeInfo) ? item.ServiceTypeInfo : serviceTypeInfo,
                    string.IsNullOrWhiteSpace(funcInfoJson) ? item.FuncInfoJson : funcInfoJson);
            }

            await SaveObjectAsync(item).ConfigureAwait(false);
            return item;
        }

        public async Task<WeixinOpenPlatformAuthorizer> UpdateTokensAsync(
            int platformAccountId,
            string authorizerAppId,
            string refreshToken,
            string accessToken,
            DateTime? accessTokenExpiresAt)
        {
            var item = await GetAsync(platformAccountId, authorizerAppId).ConfigureAwait(false);
            if (item == null)
            {
                throw new InvalidOperationException("The authorizer is not registered.");
            }
            if (string.IsNullOrWhiteSpace(refreshToken) && string.IsNullOrWhiteSpace(
                    item.AuthorizerRefreshTokenProtected))
            {
                throw new InvalidOperationException("The authorizer refresh token was empty.");
            }

            item.UpdateTokens(
                string.IsNullOrWhiteSpace(refreshToken)
                    ? null
                    : _protector.Protect(refreshToken.Trim()),
                string.IsNullOrWhiteSpace(accessToken)
                    ? null
                    : _protector.Protect(accessToken.Trim()),
                string.IsNullOrWhiteSpace(accessToken)
                    ? item.AccessTokenExpiresAt
                    : accessTokenExpiresAt);
            await SaveObjectAsync(item).ConfigureAwait(false);
            return item;
        }

        public async Task<WeixinOpenPlatformAuthorizer> UpdateInfoAsync(
            int platformAccountId,
            string authorizerAppId,
            string nickName,
            string principalName,
            string serviceTypeInfo,
            string funcInfoJson)
        {
            var item = await GetAsync(platformAccountId, authorizerAppId).ConfigureAwait(false);
            if (item == null)
            {
                throw new InvalidOperationException("The authorizer is not registered.");
            }

            item.UpdateInfo(nickName, principalName, serviceTypeInfo, funcInfoJson);
            await SaveObjectAsync(item).ConfigureAwait(false);
            return item;
        }

        public async Task<bool> DisableAsync(int platformAccountId, string authorizerAppId)
        {
            var item = await GetAsync(platformAccountId, authorizerAppId).ConfigureAwait(false);
            if (item == null)
            {
                return false;
            }

            item.SetEnabled(false);
            await SaveObjectAsync(item).ConfigureAwait(false);
            return true;
        }

        public string UnprotectRefreshToken(WeixinOpenPlatformAuthorizer item)
            => item == null ? null : Unprotect(item.AuthorizerRefreshTokenProtected);

        public string Unprotect(string protectedValue)
            => string.IsNullOrWhiteSpace(protectedValue)
                ? null
                : _protector.Unprotect(protectedValue);
    }
}

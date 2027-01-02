/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: MpAccountService.cs
    File description: MpAccountService related implementation

    Created by: Senparc - 20250712

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261119
    Change description: v0.25.1 Localized Weixin account and administration surfaces

    Modified by: Senparc - 20261127
    Change description: v0.25.1.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Repository;
using Senparc.Ncf.Service;
using Senparc.Weixin.MP.Containers;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    /// <summary>Provides cached lookup of configured Weixin public accounts.</summary>
    public class MpAccountService : ServiceBase<MpAccount>, IServiceBase<MpAccount>
    {

        private List<MpAccountDto> _allMpAccounts = null;
        private readonly IDataProtector _protector;

        /// <summary>Initializes the public-account service.</summary>
        /// <param name="repo">The public-account repository.</param>
        /// <param name="serviceProvider">The dependency-injection service provider.</param>
        public MpAccountService(IRepositoryBase<MpAccount> repo, IServiceProvider serviceProvider,
            IDataProtectionProvider dataProtectionProvider) : base(repo, serviceProvider)
        {
            _protector = dataProtectionProvider.CreateProtector("Senparc.Xncf.WeixinManager.MpAccount.v1");
        }

        /// <summary>Gets a configured public account by identifier.</summary>
        /// <param name="accountId">The public-account identifier.</param>
        /// <returns>The matching DTO, or an empty DTO when lookup fails.</returns>
        public MpAccountDto GetMpAccount(int accountId)
        {
            try
            {
                var allMpAccounts = GetAllMpAccounts();
                return allMpAccounts.FirstOrDefault(z => z.Id == accountId);
            }
            catch
            {
                return new MpAccountDto();
            }
        }

        /// <summary>Gets an account entity for server-side SDK operations.</summary>
        public MpAccount GetAccount(int accountId)
            => accountId > 0 ? GetObject(z => z.Id == accountId) : null;

        /// <summary>Gets all configured public accounts, using the process-local cache.</summary>
        /// <returns>The configured account DTO list, or an empty list when lookup fails.</returns>
        public List<MpAccountDto> GetAllMpAccounts()
        {
            try
            {
                if (_allMpAccounts == null)
                {
                    var accounts = GetFullList(z => z.AppId != null && z.AppId.Length > 0, z => z.Id, OrderingType.Ascending);
                    _allMpAccounts = new List<MpAccountDto>();
                    accounts.ForEach(z => _allMpAccounts.Add(Mapper.Map<MpAccountDto>(z)));
                }
                return _allMpAccounts;
            }
            catch
            {
                return new List<MpAccountDto>();
            }
        }

        /// <summary>
        /// Creates or updates a public-account profile and protects any supplied credentials.
        /// Empty secret fields preserve the current credential.
        /// </summary>
        public async Task<MpAccount> SaveAccountAsync(MpAccountDto dto)
        {
            if (dto == null)
            {
                throw new ArgumentNullException(nameof(dto));
            }
            if (dto.Id <= 0 && string.IsNullOrWhiteSpace(dto.AppSecret))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Frontend.WeixinManager.EnterAppSecret", "AppSecret is required."));
            }
            if (dto.Id <= 0 && string.IsNullOrWhiteSpace(dto.Token))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Frontend.WeixinManager.EnterToken", "Token is required."));
            }

            var account = dto.Id > 0
                ? await GetObjectAsync(z => z.Id == dto.Id).ConfigureAwait(false)
                : new MpAccount(dto);

            if (account == null)
            {
                throw new InvalidOperationException("公众号配置不存在。");
            }

            if (dto.Id > 0)
            {
                account.UpdateProfile(dto);
            }

            var appSecret = ProtectOrKeep(dto.AppSecret, account.AppSecretProtected, account.AppSecret);
            var token = ProtectOrKeep(dto.Token, account.TokenProtected, account.Token);
            var encodingAesKey = ProtectOrKeep(dto.EncodingAESKey, account.EncodingAESKeyProtected, account.EncodingAESKey);
            account.SetProtectedCredentials(appSecret, token, encodingAesKey);
            await SaveObjectAsync(account).ConfigureAwait(false);
            _allMpAccounts = null;
            return account;
        }

        /// <summary>
        /// Registers an account with the SDK token container without exposing credentials to callers.
        /// </summary>
        public async Task RegisterAccessTokenAsync(MpAccount account)
        {
            EnsureOperationalAccount(account);
            var credentials = GetCredentials(account);
            await AccessTokenContainer.RegisterAsync(account.AppId, credentials.AppSecret, $"{account.Name}-{account.Id}")
                .ConfigureAwait(false);
        }

        /// <summary>Gets server-side credentials for an SDK operation.</summary>
        public MpAccountCredentials GetCredentials(MpAccount account)
        {
            EnsureOperationalAccount(account);
            return new MpAccountCredentials(
                account.AppId,
                UnprotectOrLegacy(account.AppSecretProtected, account.AppSecret),
                UnprotectOrLegacy(account.TokenProtected, account.Token),
                UnprotectOrLegacy(account.EncodingAESKeyProtected, account.EncodingAESKey));
        }

        /// <summary>
        /// Protects legacy plaintext credentials and persists them before operational use.
        /// </summary>
        public async Task<int> ProtectLegacyCredentialsAsync()
        {
            var accounts = await GetFullListAsync(z => true).ConfigureAwait(false);
            var migrated = 0;
            foreach (var account in accounts)
            {
                if (!string.IsNullOrWhiteSpace(account.AppSecretProtected)
                    && !string.IsNullOrWhiteSpace(account.TokenProtected)
                    && (string.IsNullOrWhiteSpace(account.EncodingAESKey) || !string.IsNullOrWhiteSpace(account.EncodingAESKeyProtected)))
                {
                    continue;
                }

                account.SetProtectedCredentials(
                    ProtectOrKeep(null, account.AppSecretProtected, account.AppSecret),
                    ProtectOrKeep(null, account.TokenProtected, account.Token),
                    ProtectOrKeep(null, account.EncodingAESKeyProtected, account.EncodingAESKey));
                await SaveObjectAsync(account).ConfigureAwait(false);
                migrated++;
            }

            _allMpAccounts = null;
            return migrated;
        }

        private string ProtectOrKeep(string value, string existingProtected, string legacyValue)
            => string.IsNullOrWhiteSpace(value)
                ? (!string.IsNullOrWhiteSpace(existingProtected)
                    ? existingProtected
                    : ProtectRequired(legacyValue))
                : _protector.Protect(value.Trim());

        private string ProtectRequired(string value)
            => string.IsNullOrWhiteSpace(value) ? null : _protector.Protect(value);

        private string UnprotectOrLegacy(string protectedValue, string legacyValue)
            => string.IsNullOrWhiteSpace(protectedValue) ? legacyValue : _protector.Unprotect(protectedValue);

        private static void EnsureOperationalAccount(MpAccount account)
        {
            if (account == null)
            {
                throw new InvalidOperationException("公众号配置不存在。");
            }

            if (!account.Enabled)
            {
                throw new InvalidOperationException("公众号已停用。");
            }
        }
    }

    /// <summary>Server-side-only credentials for one public account.</summary>
    public sealed record MpAccountCredentials(string AppId, string AppSecret, string Token, string EncodingAESKey);
}

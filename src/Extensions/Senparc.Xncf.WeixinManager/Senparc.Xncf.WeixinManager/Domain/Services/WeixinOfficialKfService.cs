/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinOfficialKfService.cs
    File description: Official-account multi-customer-service account and session APIs.

    Created by: Senparc - 20261231

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using Senparc.Weixin;
using Senparc.Weixin.MP.AdvancedAPIs;
using Senparc.Weixin.MP.AdvancedAPIs.CustomService;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    public sealed record WeixinKfAccountItem(
        string Account, string Nickname, string Id, string HeadImgUrl, int? OnlineStatus, int? AutoAccept, int? AcceptedCase);

    public sealed record WeixinKfSessionItem(string OpenId, string KfAccount, long CreateTime);

    public sealed class WeixinOfficialKfService
    {
        private static readonly Regex AccountPrefix = new("^[A-Za-z0-9]{1,10}$", RegexOptions.Compiled);
        private readonly MpAccountService _accounts;
        private readonly WeixinOfficialAccountGateway _gateway;
        private readonly WeixinAuditLogService _audit;

        public WeixinOfficialKfService(
            MpAccountService accounts,
            WeixinOfficialAccountGateway gateway,
            WeixinAuditLogService audit)
        {
            _accounts = accounts;
            _gateway = gateway;
            _audit = audit;
        }

        public async Task<IReadOnlyList<WeixinKfAccountItem>> ListAsync(int accountId)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            return await _gateway.GetKfAccountsAsync(account).ConfigureAwait(false);
        }

        public async Task AddAsync(int accountId, string kfAccount, string nickname, string password, string operatorName)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            var normalized = RequireKfAccount(kfAccount);
            var result = await _gateway.AddKfAccountAsync(account, normalized, NormalizeNickname(nickname), Md5(password))
                .ConfigureAwait(false);
            await AuditAsync(accountId, operatorName, "kf.add", result, normalized).ConfigureAwait(false);
        }

        public async Task UpdateAsync(int accountId, string kfAccount, string nickname, string password, string operatorName)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            var result = await _gateway.UpdateKfAccountAsync(account, RequireKfAccount(kfAccount), NormalizeNickname(nickname), Md5(password))
                .ConfigureAwait(false);
            await AuditAsync(accountId, operatorName, "kf.update", result, kfAccount).ConfigureAwait(false);
        }

        public async Task InviteAsync(int accountId, string kfAccount, string inviteWx, string operatorName)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(inviteWx))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get("Kf.InviteRequired", "Enter the WeChat ID to invite."));
            }

            var result = await _gateway.InviteKfWorkerAsync(account, RequireKfAccount(kfAccount), inviteWx.Trim())
                .ConfigureAwait(false);
            await AuditAsync(accountId, operatorName, "kf.invite", result, kfAccount).ConfigureAwait(false);
        }

        public async Task DeleteAsync(int accountId, string kfAccount, string operatorName)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            var result = await _gateway.DeleteKfAccountAsync(account, RequireKfAccount(kfAccount)).ConfigureAwait(false);
            await AuditAsync(accountId, operatorName, "kf.delete", result, kfAccount).ConfigureAwait(false);
        }

        public async Task UploadHeadimgAsync(int accountId, string kfAccount, string filePath, string operatorName)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            var result = await _gateway.UploadKfHeadimgAsync(account, RequireKfAccount(kfAccount), filePath)
                .ConfigureAwait(false);
            await AuditAsync(accountId, operatorName, "kf.headimg", result, kfAccount).ConfigureAwait(false);
        }

        public async Task<IReadOnlyList<WeixinKfSessionItem>> GetSessionsAsync(int accountId, string kfAccount)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            return await _gateway.GetKfSessionsAsync(account, RequireKfAccount(kfAccount)).ConfigureAwait(false);
        }

        public async Task<WeixinKfSessionItem> GetSessionStateAsync(int accountId, string openId)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            return await _gateway.GetKfSessionStateAsync(account, RequireOpenId(openId)).ConfigureAwait(false);
        }

        public async Task<IReadOnlyList<WeixinKfSessionItem>> GetWaitCasesAsync(int accountId)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            return await _gateway.GetKfWaitCasesAsync(account).ConfigureAwait(false);
        }

        public async Task CreateSessionAsync(int accountId, string openId, string kfAccount, string text, string operatorName)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            var result = await _gateway.CreateKfSessionAsync(account, RequireOpenId(openId), RequireKfAccount(kfAccount), text)
                .ConfigureAwait(false);
            await AuditAsync(accountId, operatorName, "kf.session.create", result, openId).ConfigureAwait(false);
        }

        public async Task CloseSessionAsync(int accountId, string openId, string kfAccount, string text, string operatorName)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            var result = await _gateway.CloseKfSessionAsync(account, RequireOpenId(openId), RequireKfAccount(kfAccount), text)
                .ConfigureAwait(false);
            await AuditAsync(accountId, operatorName, "kf.session.close", result, openId).ConfigureAwait(false);
        }

        public async Task<object> GetRecordsAsync(int accountId, DateTime start, DateTime end, int pageIndex)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            if (end < start || (end - start).TotalDays > 1)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Kf.RecordRange", "Chat records can only be queried within one day."));
            }

            return await _gateway.GetKfRecordsAsync(account, start, end, Math.Max(1, pageIndex)).ConfigureAwait(false);
        }

        public async Task<object> GetMessagesAsync(int accountId, DateTime start, DateTime end, long messageId)
        {
            var account = await RequireAccountAsync(accountId).ConfigureAwait(false);
            return await _gateway.GetKfMessagesAsync(account, start, end, messageId).ConfigureAwait(false);
        }

        private async Task<MpAccount> RequireAccountAsync(int accountId)
        {
            var account = await _accounts.GetObjectAsync(item => item.Id == accountId && item.Enabled)
                .ConfigureAwait(false);
            if (account == null)
            {
                throw new InvalidOperationException(WeixinManagerResource.Format(
                    "Account.ConfigurationNotFound",
                    "Official account configuration was not found: {0}",
                    accountId));
            }

            return account;
        }

        private async Task AuditAsync(int accountId, string operatorName, string action, WeixinGatewayResult result, string target)
        {
            await _audit.RecordAsync(accountId, PlatformType.MP, operatorName, action, result.Success, target, result.ErrorCode)
                .ConfigureAwait(false);
            if (!result.Success)
            {
                throw new InvalidOperationException(result.ErrorMessage ?? WeixinManagerResource.Get(
                    "Kf.OperationFailed", "Customer service operation failed."));
            }
        }

        private static string RequireKfAccount(string kfAccount)
        {
            var value = (kfAccount ?? string.Empty).Trim();
            var parts = value.Split('@');
            if (parts.Length != 2 || !AccountPrefix.IsMatch(parts[0]) || string.IsNullOrWhiteSpace(parts[1]))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Kf.AccountRequired", "Enter a customer-service account in prefix@alias form."));
            }

            return value;
        }

        private static string RequireOpenId(string openId)
        {
            var value = (openId ?? string.Empty).Trim();
            if (value.Length == 0)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get("Blacklist.NoSelected", "Select at least one user."));
            }

            return value;
        }

        private static string NormalizeNickname(string nickname)
        {
            var value = (nickname ?? string.Empty).Trim();
            if (value.Length == 0 || value.Length > 12)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Kf.NicknameInvalid", "Nickname must be 1-12 characters."));
            }

            return value;
        }

        private static string Md5(string password)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get("Kf.PasswordRequired", "Enter a password."));
            }

            var hash = MD5.HashData(Encoding.UTF8.GetBytes(password));
            return Convert.ToHexString(hash).ToLowerInvariant();
        }
    }
}

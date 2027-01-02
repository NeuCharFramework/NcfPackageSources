/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinPaymentConfigurationService.cs
    File description: Operator-facing WeChat Pay merchant configuration checks.

    Created by: Senparc - 20261226

----------------------------------------------------------------*/

using Senparc.Weixin;
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    public sealed class WeixinPaymentConfigurationService
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinAuditLogService _audit;

        public WeixinPaymentConfigurationService(
            WeixinPlatformAccountService accounts,
            WeixinAuditLogService audit)
        {
            _accounts = accounts;
            _audit = audit;
        }

        public async Task<WeixinPaymentConfigurationCheck> CheckAsync(
            int accountId, string operatorName)
        {
            var account = await _accounts.GetObjectAsync(
                z => z.Id == accountId && z.PlatformType == PlatformType.TenPayV3)
                .ConfigureAwait(false);
            if (account == null)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Payment.NoConfig", "No WeChat Pay configuration was found."));
            }

            var checks = new List<WeixinPaymentCheckItem>();
            Add(checks, "merchant", "商户号", !string.IsNullOrWhiteSpace(account.TenPayV3MchId));
            Add(checks, "appid", "AppId", !string.IsNullOrWhiteSpace(account.TenPayV3AppId));
            Add(checks, "serial", "证书序列号", !string.IsNullOrWhiteSpace(account.TenPayV3SerialNumber));
            Add(checks, "api-v3-key", "APIv3 密钥", !string.IsNullOrWhiteSpace(
                _accounts.Unprotect(account.TenPayV3ApiV3KeyProtected)));
            Add(checks, "private-key", "商户私钥", !string.IsNullOrWhiteSpace(
                _accounts.Unprotect(account.TenPayV3PrivateKeyProtected)));

            DateTime? certificateExpiresAt = null;
            var certificateExists = !string.IsNullOrWhiteSpace(account.TenPayV3CertPath)
                && File.Exists(account.TenPayV3CertPath);
            if (certificateExists)
            {
                try
                {
                    using var certificate = X509CertificateLoader.LoadPkcs12FromFile(
                        account.TenPayV3CertPath,
                        _accounts.Unprotect(account.TenPayV3CertSecretProtected));
                    certificateExpiresAt = certificate.NotAfter;
                    Add(checks, "certificate", "商户证书", true);
                }
                catch (Exception ex)
                {
                    Add(checks, "certificate", "商户证书", false, ex.Message);
                }
            }
            else
            {
                Add(checks, "certificate", "商户证书", false, "证书文件不存在。");
            }

            var success = checks.TrueForAll(z => z.Success);
            await _audit.RecordAsync(
                account.Id,
                PlatformType.TenPayV3,
                operatorName,
                "payment.configuration-check",
                success,
                success ? "merchant-configuration-valid" : "merchant-configuration-incomplete")
                .ConfigureAwait(false);
            return new WeixinPaymentConfigurationCheck(
                account.Id, account.Name, account.TenPayV3MchId,
                checks, certificateExpiresAt, success);
        }

        private static void Add(
            ICollection<WeixinPaymentCheckItem> checks,
            string key, string name, bool success, string error = null)
            => checks.Add(new WeixinPaymentCheckItem(key, name, success, error));
    }

    public sealed record WeixinPaymentCheckItem(
        string Key, string Name, bool Success, string Error);

    public sealed record WeixinPaymentConfigurationCheck(
        int AccountId,
        string AccountName,
        string MerchantId,
        IReadOnlyList<WeixinPaymentCheckItem> Checks,
        DateTime? CertificateExpiresAt,
        bool Success);
}

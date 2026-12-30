using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Service;
using Senparc.Weixin;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager.Payment;

public sealed class MerchantDiagnosticsModel : BaseAdminWeixinManagerModel
{
    private readonly WeixinPlatformAccountService _accounts;
    private readonly WeixinPaymentConfigurationService _payments;

    public WeixinPlatformAccountDto[] Accounts { get; private set; } = Array.Empty<WeixinPlatformAccountDto>();
    public int AccountId { get; private set; }

    public MerchantDiagnosticsModel(
        Lazy<XncfModuleService> xncfModuleService,
        WeixinPlatformAccountService accounts,
        WeixinPaymentConfigurationService payments) : base(xncfModuleService)
    {
        _accounts = accounts;
        _payments = payments;
    }

    public async Task OnGetAsync(int accountId = 0)
    {
        Accounts = (await _accounts.GetDtosAsync().ConfigureAwait(false))
            .Where(z => z.PlatformType == PlatformType.TenPayV3)
            .ToArray();
        AccountId = accountId > 0 ? accountId : Accounts.FirstOrDefault()?.Id ?? 0;
    }

    public async Task<IActionResult> OnGetAjaxAsync(int accountId)
    {
        try
        {
            var result = await _payments.CheckAsync(
                accountId, User?.Identity?.Name).ConfigureAwait(false);
            return Ok(new
            {
                accountId = result.AccountId,
                accountName = result.AccountName,
                merchantId = result.MerchantId,
                success = result.Success,
                certificateExpiresAt = result.CertificateExpiresAt,
                checks = result.Checks
            });
        }
        catch (Exception ex)
        {
            return Ok(new { }, false, ex.Message);
        }
    }
}

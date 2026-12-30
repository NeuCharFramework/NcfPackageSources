/*----------------------------------------------------------------
    Copyright (C) 2026 Senparc

    File name: TokenHealth.cshtml.cs
    File description: Administrative page model for per-account token and ticket diagnostics

    Created by: Senparc - 20261217

    Modified by: Senparc - 20261217
    Change description: v1.1.0-preview.6 Add Weixin capability matrix and token health diagnostics

    Modified by: Senparc - 20261218
    Change description: v1.1.0-preview.8 Add Weixin menu and page navigation management.

    Modified by: Senparc - 20261224
    Change description: Add shared AJAX handlers for token account selection and diagnostics.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Service;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager
{
    public class TokenHealthModel : BaseAdminWeixinManagerModel
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinTokenHealthService _health;
        private readonly WeixinAccountOperationService _operations;

        public List<WeixinPlatformAccountDto> Accounts { get; private set; } = new();
        public WeixinPlatformAccountDto Current { get; private set; }
        public IReadOnlyList<WeixinTokenStatus> Statuses { get; private set; } = Array.Empty<WeixinTokenStatus>();
        public string Error { get; private set; }
        public IReadOnlyList<WeixinConnectivityResult> CheckResults { get; private set; }
        public string Message { get; private set; }

        public TokenHealthModel(Lazy<XncfModuleService> xncfModuleService, WeixinPlatformAccountService accounts,
            WeixinTokenHealthService health, WeixinAccountOperationService operations) : base(xncfModuleService)
        {
            _accounts = accounts;
            _health = health;
            _operations = operations;
        }

        public async Task OnGetAsync(int id = 0) => await LoadAsync(id);

        public async Task<IActionResult> OnGetAjaxAsync(int id = 0)
        {
            try
            {
                await LoadAsync(id);
                return Ok(GetAjaxData());
            }
            catch (Exception ex)
            {
                return Ok(new { accounts = Array.Empty<WeixinPlatformAccountDto>() }, false, $"{ex.GetType().Name}: {ex.Message}");
            }
        }

        public async Task<IActionResult> OnPostToggleAjaxAsync([FromBody] TokenHealthRequest request)
        {
            if (request == null)
            {
                return Ok(new { accounts = Array.Empty<WeixinPlatformAccountDto>() }, false, "Token 参数不完整。");
            }

            try
            {
                await _operations.SetEnabledAsync(request.Id, request.Enabled, User?.Identity?.Name);
                await LoadAsync(request.Id);
                return Ok(GetAjaxData());
            }
            catch (Exception ex)
            {
                return Ok(new { accounts = Array.Empty<WeixinPlatformAccountDto>() }, false, $"{ex.GetType().Name}: {ex.Message}");
            }
        }

        public async Task<IActionResult> OnPostCheckAjaxAsync([FromBody] TokenHealthRequest request)
        {
            if (request == null)
            {
                return Ok(new { accounts = Array.Empty<WeixinPlatformAccountDto>() }, false, "Token 参数不完整。");
            }

            try
            {
                CheckResults = await _operations.CheckAsync(request.Id, User?.Identity?.Name);
                await LoadAsync(request.Id);
                return Ok(GetAjaxData());
            }
            catch (InvalidOperationException)
            {
                await LoadAsync(request.Id);
                Message = "Disabled";
                return Ok(GetAjaxData());
            }
            catch (Exception ex)
            {
                return Ok(new { accounts = Array.Empty<WeixinPlatformAccountDto>() }, false, $"{ex.GetType().Name}: {ex.Message}");
            }
        }

        public async Task<IActionResult> OnPostToggleAsync(int id, bool enabled)
        {
            await _operations.SetEnabledAsync(id, enabled, User?.Identity?.Name);
            return RedirectToPage("./TokenHealth", new { uid = Uid, id });
        }

        public async Task<IActionResult> OnPostCheckAsync(int id)
        {
            try
            {
                CheckResults = await _operations.CheckAsync(id, User?.Identity?.Name);
            }
            catch (InvalidOperationException)
            {
                Message = "Disabled";
            }
            await LoadAsync(id);
            return Page();
        }

        private async Task LoadAsync(int id)
        {
            Accounts = await _accounts.GetDtosAsync();
            Current = Accounts.FirstOrDefault(z => z.Id == id) ?? Accounts.FirstOrDefault();
            if (Current == null) return;
            try
            {
                Statuses = await _health.GetStatusesAsync(Current.Id);
            }
            catch (Exception ex)
            {
                // The raw exception text may contain identifiers; only the type is shown to the user.
                Error = ex.GetType().Name;
                Senparc.CO2NET.Trace.SenparcTrace.BaseExceptionLog(ex);
            }
        }

        private object GetAjaxData()
            => new
            {
                accounts = Accounts,
                current = Current,
                statuses = Statuses,
                checkResults = CheckResults ?? Array.Empty<WeixinConnectivityResult>(),
                message = Message,
                error = Error
            };

        public sealed class TokenHealthRequest
        {
            public int Id { get; set; }
            public bool Enabled { get; set; }
        }
    }
}

/*----------------------------------------------------------------
    Copyright (C) 2027 Senparc

    File name: Settings.cshtml.cs
    File description: Administrative page model for Weixin platform account settings

    Created by: Senparc - 20261216

    Modified by: Senparc - 20261216
    Change description: v1.1.0-preview.5 Add Weixin platform account management with protected credentials and localized administration

    Modified by: Senparc - 20261218
    Change description: v1.1.0-preview.8 Add Weixin menu and page navigation management.

    Modified by: Senparc - 20261224
    Change description: Add shared AJAX account settings persistence.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Service;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.WeixinManager.Domain.Services;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using Senparc.Xncf.WeixinManager.Domain.Capabilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager
{
    public class SettingsModel : BaseAdminWeixinManagerModel
    {
        private readonly WeixinPlatformAccountService _service;

        [BindProperty]
        public WeixinPlatformAccountDto Account { get; set; }
        public List<WeixinPlatformAccountDto> Accounts { get; private set; }

        public SettingsModel(Lazy<XncfModuleService> xncfModuleService, WeixinPlatformAccountService service)
            : base(xncfModuleService)
        {
            _service = service;
        }

        public async Task OnGetAsync(int id = 0, bool @new = false, string platform = null)
        {
            Accounts = await _service.GetDtosAsync();
            var definition = WeixinPlatformHubCatalog.Find(platform);
            var item = id > 0
                ? await _service.GetObjectAsync(z => z.Id == id)
                : @new
                    ? null
                    : definition == null
                        ? await _service.GetPrimaryAsync()
                        : (await _service.GetFullListAsync(
                            z => z.PlatformType == definition.SdkPlatformType,
                            z => z.Id,
                            Senparc.Ncf.Core.Enums.OrderingType.Ascending))
                            .FirstOrDefault();
            Account = item == null
                ? new WeixinPlatformAccountDto
                {
                    Name = definition == null
                        ? WeixinManagerResource.Get("Settings.DefaultName", "Default Weixin account")
                        : WeixinManagerResource.Get("Settings.DefaultName", "Default Weixin account")
                            + " - " + WeixinManagerResource.Get($"Platform.{definition.Kind}", definition.Kind.ToString()),
                    PlatformType = definition?.SdkPlatformType ?? Senparc.Weixin.PlatformType.MP
                }
                : _service.ToDto(item);
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid) return Page();
            try
            {
                var saved = await _service.SaveAsync(Account);
                return RedirectToPage("./Settings", new { uid = Uid, id = saved.Id });
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(nameof(Account.PlatformType), ex.Message);
                Accounts = await _service.GetDtosAsync();
                return Page();
            }
        }

        public async Task<IActionResult> OnPostAjaxAsync()
        {
            if (!ModelState.IsValid)
            {
                return Ok(new { id = Account?.Id ?? 0 }, false, "配置参数无效。");
            }

            try
            {
                var saved = await _service.SaveAsync(Account);
                return Ok(new { id = saved.Id });
            }
            catch (InvalidOperationException ex)
            {
                return Ok(new { id = Account?.Id ?? 0 }, false, ex.Message);
            }
        }
    }
}

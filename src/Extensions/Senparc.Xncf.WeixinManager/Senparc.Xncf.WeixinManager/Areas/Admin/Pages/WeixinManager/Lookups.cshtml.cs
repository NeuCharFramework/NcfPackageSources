/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Lookups.cshtml.cs
    File description: Shared AJAX lookups for account-scoped pickers.

    Created by: Senparc - 20261231

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Service;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager
{
    public class LookupsModel : BaseAdminWeixinManagerModel
    {
        private readonly WeixinAccountLookupService _lookup;
        private readonly WeixinPaymentLookupService _payments;

        public LookupsModel(
            Lazy<XncfModuleService> xncfModuleService,
            WeixinAccountLookupService lookup,
            WeixinPaymentLookupService payments)
            : base(xncfModuleService)
        {
            _lookup = lookup;
            _payments = payments;
        }

        public IActionResult OnGet() => NotFound();

        public async Task<IActionResult> OnGetUsersAjaxAsync(
            int accountId, string keyword = null, int pageIndex = 1, int pageSize = 20)
        {
            if (accountId <= 0)
            {
                return Ok(new { items = Array.Empty<object>(), totalCount = 0 }, false,
                    WeixinManagerResource.Get("Operations.LoadFailed", "Failed to load operations data."));
            }

            var page = await _lookup.SearchUsersAsync(accountId, keyword, pageIndex, pageSize)
                .ConfigureAwait(false);
            return Ok(new
            {
                pageIndex = page.PageIndex,
                pageSize = page.PageSize,
                totalCount = page.TotalCount,
                items = page.Items
            });
        }

        public async Task<IActionResult> OnGetTagsAjaxAsync(int accountId)
        {
            if (accountId <= 0)
            {
                return Ok(Array.Empty<object>(), false,
                    WeixinManagerResource.Get("Operations.LoadFailed", "Failed to load operations data."));
            }

            try
            {
                return Ok(await _lookup.ListTagsAsync(accountId).ConfigureAwait(false));
            }
            catch (Exception)
            {
                return Ok(Array.Empty<object>(), false,
                    WeixinManagerResource.Get("Picker.TagLoadFailed", "Failed to load tags."));
            }
        }

        public async Task<IActionResult> OnGetMaterialsAjaxAsync(int accountId, string kind = null)
        {
            if (accountId <= 0)
            {
                return Ok(new { items = Array.Empty<object>() }, false,
                    WeixinManagerResource.Get("Operations.LoadFailed", "Failed to load operations data."));
            }

            var items = string.Equals(kind, "menu", StringComparison.OrdinalIgnoreCase)
                ? await _lookup.ListMenuMediaAsync(accountId, Uid).ConfigureAwait(false)
                : await _lookup.ListMassMessageMediaAsync(accountId, Uid).ConfigureAwait(false);
            return Ok(new { items });
        }

        public async Task<IActionResult> OnGetPaymentsAjaxAsync(
            int accountId, string keyword = null, int pageIndex = 1, int pageSize = 20)
        {
            if (accountId <= 0)
            {
                return Ok(new { items = Array.Empty<object>(), totalCount = 0 }, false,
                    WeixinManagerResource.Get("Picker.PaymentLoadFailed", "Failed to load payment records."));
            }

            var page = await _payments.SearchAsync(accountId, keyword, pageIndex, pageSize)
                .ConfigureAwait(false);
            return Ok(new
            {
                pageIndex = page.PageIndex,
                pageSize = page.PageSize,
                totalCount = page.TotalCount,
                items = page.Items
            });
        }
    }
}

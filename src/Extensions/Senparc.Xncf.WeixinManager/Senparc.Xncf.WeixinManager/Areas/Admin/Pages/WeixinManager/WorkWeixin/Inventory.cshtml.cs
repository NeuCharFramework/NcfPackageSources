/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Inventory.cshtml.cs
    File description: Administrative WeCom member and contact inventory workflow.

    Created by: Senparc - 20261226

    Modified by: Senparc - 20261231
    Change description: v1.1.2-preview.12 Query visible departments through the audited directory service.

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Service;
using Senparc.Weixin;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager.WorkWeixin
{
    public sealed class InventoryModel : BaseAdminWeixinManagerModel
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinWorkDiagnosticsService _work;

        public WeixinPlatformAccountDto[] Accounts { get; private set; } =
            Array.Empty<WeixinPlatformAccountDto>();
        public int AccountId { get; private set; }

        public InventoryModel(
            Lazy<XncfModuleService> xncfModuleService,
            WeixinPlatformAccountService accounts,
            WeixinWorkDiagnosticsService work) : base(xncfModuleService)
        {
            _accounts = accounts ?? throw new ArgumentNullException(nameof(accounts));
            _work = work ?? throw new ArgumentNullException(nameof(work));
        }

        public async Task OnGetAsync(int accountId = 0)
        {
            Accounts = (await _accounts.GetDtosAsync().ConfigureAwait(false))
                .Where(z => z.PlatformType == PlatformType.Work && z.Enabled)
                .ToArray();
            AccountId = Accounts.Any(z => z.Id == accountId)
                ? accountId
                : Accounts.FirstOrDefault()?.Id ?? 0;
        }

        public async Task<IActionResult> OnGetDepartmentsAjaxAsync(int accountId)
        {
            try
            {
                return Ok(await _work.GetRecipientsAsync(accountId, "departments", 0, User?.Identity?.Name)
                    .ConfigureAwait(false));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return Ok(new { }, false, WeixinManagerResource.Get("WorkWeixin.DirectoryFailed"));
            }
        }

        public async Task<IActionResult> OnGetMembersAjaxAsync(
            int accountId,
            long departmentId,
            bool includeChildren)
        {
            try
            {
                var result = await _work.GetMemberListAsync(
                    accountId,
                    departmentId,
                    includeChildren,
                    User?.Identity?.Name).ConfigureAwait(false);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnGetMemberAjaxAsync(
            int accountId,
            string userId)
        {
            try
            {
                var result = await _work.GetMemberDetailAsync(
                    accountId,
                    userId,
                    User?.Identity?.Name).ConfigureAwait(false);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnGetContactsAjaxAsync(
            int accountId,
            string ownerUserId,
            int maxContacts = 200)
        {
            try
            {
                var result = await _work.GetContactInventoryAsync(
                    accountId,
                    ownerUserId,
                    maxContacts,
                    User?.Identity?.Name).ConfigureAwait(false);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }
    }
}

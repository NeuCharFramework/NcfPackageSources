/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: CustomerService.cshtml.cs
    File description: Administrative WeCom customer-service page model.

    Created by: Senparc - 20261227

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
    public sealed class CustomerServiceModel : BaseAdminWeixinManagerModel
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinWorkCustomerServiceService _customerService;

        public WeixinPlatformAccountDto[] Accounts { get; private set; } =
            Array.Empty<WeixinPlatformAccountDto>();
        public int AccountId { get; private set; }

        public CustomerServiceModel(
            Lazy<XncfModuleService> xncfModuleService,
            WeixinPlatformAccountService accounts,
            WeixinWorkCustomerServiceService customerService)
            : base(xncfModuleService)
        {
            _accounts = accounts ?? throw new ArgumentNullException(nameof(accounts));
            _customerService = customerService
                ?? throw new ArgumentNullException(nameof(customerService));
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

        public async Task<IActionResult> OnGetAccountsAjaxAsync(
            int accountId,
            int offset = 0,
            int limit = WeixinWorkCustomerServiceValidation.MaximumPageSize)
        {
            try
            {
                var result = await _customerService.ListAccountsAsync(
                    accountId,
                    offset,
                    limit,
                    User?.Identity?.Name).ConfigureAwait(false);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnGetServicersAjaxAsync(
            int accountId,
            string openKfId)
        {
            try
            {
                var result = await _customerService.ListServicersAsync(
                    accountId,
                    openKfId,
                    User?.Identity?.Name).ConfigureAwait(false);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnGetStateAjaxAsync(
            int accountId,
            string openKfId,
            string externalUserId)
        {
            try
            {
                var result = await _customerService.GetServiceStateAsync(
                    accountId,
                    openKfId,
                    externalUserId,
                    User?.Identity?.Name).ConfigureAwait(false);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostTransferAjaxAsync(
            [FromBody] TransferRequest request)
        {
            if (request == null)
            {
                return Ok(new { }, false, "客服转接参数不完整。");
            }

            try
            {
                var result = await _customerService.TransferServiceStateAsync(
                    request.AccountId,
                    request.OpenKfId,
                    request.ExternalUserId,
                    request.ServiceState,
                    request.ServicerUserId,
                    User?.Identity?.Name).ConfigureAwait(false);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostSyncAjaxAsync(
            [FromBody] SyncRequest request)
        {
            if (request == null)
            {
                return Ok(new { }, false, "客服消息同步参数不完整。");
            }

            try
            {
                var result = await _customerService.SyncMessagesAsync(
                    request.AccountId,
                    request.OpenKfId,
                    request.SyncToken,
                    request.Cursor,
                    request.Limit,
                    User?.Identity?.Name).ConfigureAwait(false);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostSendAjaxAsync(
            [FromBody] SendTextRequest request)
        {
            if (request == null)
            {
                return Ok(new { }, false, "客服消息参数不完整。");
            }

            try
            {
                var result = await _customerService.SendTextAsync(
                    request.AccountId,
                    request.OpenKfId,
                    request.ExternalUserId,
                    request.Content,
                    request.MessageId,
                    User?.Identity?.Name).ConfigureAwait(false);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public sealed class TransferRequest
        {
            public int AccountId { get; set; }
            public string OpenKfId { get; set; }
            public string ExternalUserId { get; set; }
            public int ServiceState { get; set; }
            public string ServicerUserId { get; set; }
        }

        public sealed class SyncRequest
        {
            public int AccountId { get; set; }
            public string OpenKfId { get; set; }
            public string SyncToken { get; set; }
            public string Cursor { get; set; }
            public int Limit { get; set; } = 100;
        }

        public sealed class SendTextRequest
        {
            public int AccountId { get; set; }
            public string OpenKfId { get; set; }
            public string ExternalUserId { get; set; }
            public string Content { get; set; }
            public string MessageId { get; set; }
        }
    }
}

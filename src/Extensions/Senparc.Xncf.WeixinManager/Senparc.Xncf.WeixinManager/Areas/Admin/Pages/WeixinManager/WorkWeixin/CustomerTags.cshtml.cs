/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: CustomerTags.cshtml.cs
    File description: Administrative WeCom external-contact customer tags page model.

    Created by: Senparc - 20261227

    Modified by: Senparc - 20261227
    Change description: v1.1.0-preview.9 Expand WeixinManager platform administration and operational workflows.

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
    public sealed class CustomerTagsModel : BaseAdminWeixinManagerModel
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinWorkCustomerTagService _customerTags;

        public WeixinPlatformAccountDto[] Accounts { get; private set; } =
            Array.Empty<WeixinPlatformAccountDto>();
        public int AccountId { get; private set; }

        public CustomerTagsModel(
            Lazy<XncfModuleService> xncfModuleService,
            WeixinPlatformAccountService accounts,
            WeixinWorkCustomerTagService customerTags)
            : base(xncfModuleService)
        {
            _accounts = accounts ?? throw new ArgumentNullException(nameof(accounts));
            _customerTags = customerTags
                ?? throw new ArgumentNullException(nameof(customerTags));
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

        public async Task<IActionResult> OnGetListAjaxAsync(int accountId)
        {
            try
            {
                var result = await _customerTags.ListAsync(
                    accountId, User?.Identity?.Name).ConfigureAwait(false);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostCreateAjaxAsync(
            [FromBody] CreateRequest request)
        {
            if (request == null)
            {
                return Ok(new { }, false, "客户标签创建参数不完整。");
            }

            try
            {
                var result = await _customerTags.CreateAsync(
                    request.AccountId,
                    request.GroupId,
                    request.GroupName,
                    request.TagNames,
                    request.GroupOrder,
                    request.TagOrder,
                    User?.Identity?.Name).ConfigureAwait(false);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostUpdateAjaxAsync(
            [FromBody] UpdateRequest request)
        {
            if (request == null)
            {
                return Ok(new { }, false, "客户标签更新参数不完整。");
            }

            try
            {
                var result = await _customerTags.UpdateAsync(
                    request.AccountId,
                    request.Id,
                    request.Name,
                    request.Order,
                    User?.Identity?.Name).ConfigureAwait(false);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostDeleteAjaxAsync(
            [FromBody] DeleteRequest request)
        {
            if (request == null)
            {
                return Ok(new { }, false, "客户标签删除参数不完整。");
            }

            try
            {
                var result = await _customerTags.DeleteAsync(
                    request.AccountId,
                    request.TagIds,
                    request.GroupIds,
                    request.Confirmed,
                    User?.Identity?.Name).ConfigureAwait(false);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostMarkAjaxAsync(
            [FromBody] MarkRequest request)
        {
            if (request == null)
            {
                return Ok(new { }, false, "客户标签操作参数不完整。");
            }

            try
            {
                var result = await _customerTags.MarkTagsAsync(
                    request.AccountId,
                    request.OwnerUserId,
                    request.ExternalUserId,
                    request.AddTagIds,
                    request.RemoveTagIds,
                    User?.Identity?.Name).ConfigureAwait(false);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public sealed class CreateRequest
        {
            public int AccountId { get; set; }
            public string GroupId { get; set; }
            public string GroupName { get; set; }
            public string[] TagNames { get; set; } = Array.Empty<string>();
            public long GroupOrder { get; set; }
            public long TagOrder { get; set; }
        }

        public sealed class UpdateRequest
        {
            public int AccountId { get; set; }
            public string Id { get; set; }
            public string Name { get; set; }
            public int Order { get; set; }
        }

        public sealed class DeleteRequest
        {
            public int AccountId { get; set; }
            public string[] TagIds { get; set; } = Array.Empty<string>();
            public string[] GroupIds { get; set; } = Array.Empty<string>();
            public bool Confirmed { get; set; }
        }

        public sealed class MarkRequest
        {
            public int AccountId { get; set; }
            public string OwnerUserId { get; set; }
            public string ExternalUserId { get; set; }
            public string[] AddTagIds { get; set; } = Array.Empty<string>();
            public string[] RemoveTagIds { get; set; } = Array.Empty<string>();
        }
    }
}

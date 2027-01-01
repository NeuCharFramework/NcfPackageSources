/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: CodeTemplates.cshtml.cs
    File description: Open Platform code-template management page model.

    Created by: Senparc - 20261227

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Service;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using Senparc.Xncf.WeixinManager.Domain.Services;
using Senparc.Xncf.WeixinManager.Domain.Services.OpenPlatform;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager.OpenPlatform
{
    public sealed class CodeTemplatesModel : BaseAdminWeixinManagerModel
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinOpenPlatformCodeTemplateService _templates;

        public CodeTemplatesModel(
            Lazy<XncfModuleService> xncfModuleService,
            WeixinPlatformAccountService accounts,
            WeixinOpenPlatformCodeTemplateService templates)
            : base(xncfModuleService)
        {
            _accounts = accounts;
            _templates = templates;
        }

        public IReadOnlyList<WeixinPlatformAccountDto> Accounts { get; private set; } =
            Array.Empty<WeixinPlatformAccountDto>();

        public int AccountId { get; private set; }

        public async Task OnGetAsync(int accountId = 0)
        {
            Accounts = (await _accounts.GetDtosAsync().ConfigureAwait(false))
                .Where(z => z.PlatformType == Senparc.Weixin.PlatformType.Open && z.Enabled)
                .ToList();
            AccountId = Accounts.Any(z => z.Id == accountId)
                ? accountId
                : Accounts.FirstOrDefault()?.Id ?? 0;
        }

        public async Task<IActionResult> OnGetListAjaxAsync(int accountId)
        {
            if (accountId <= 0)
            {
                return Ok(new { }, false, "A configured Open Platform account is required.");
            }

            try
            {
                var result = await _templates.ListAsync(
                    accountId,
                    User?.Identity?.Name).ConfigureAwait(false);
                return Ok(new
                {
                    accountId = result.AccountId,
                    drafts = result.Drafts.Select(ToClientItem).ToList(),
                    templates = result.Templates.Select(ToClientItem).ToList(),
                    retrievedAt = result.RetrievedAt
                });
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostAddAjaxAsync(
            [FromBody] AddTemplateRequest request)
        {
            if (request == null)
            {
                return Ok(new { }, false, "Template parameters are incomplete.");
            }

            try
            {
                var result = await _templates.AddAsync(
                    request.AccountId,
                    request.DraftId,
                    User?.Identity?.Name).ConfigureAwait(false);
                return Ok(new
                {
                    accountId = result.AccountId,
                    draftId = result.ItemId,
                    operation = result.Operation,
                    completedAt = result.CompletedAt
                });
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostDeleteAjaxAsync(
            [FromBody] DeleteTemplateRequest request)
        {
            if (request == null)
            {
                return Ok(new { }, false, "Template deletion parameters are incomplete.");
            }

            try
            {
                var result = await _templates.DeleteAsync(
                    request.AccountId,
                    request.TemplateId,
                    request.Confirmation,
                    User?.Identity?.Name).ConfigureAwait(false);
                return Ok(new
                {
                    accountId = result.AccountId,
                    templateId = result.ItemId,
                    operation = result.Operation,
                    completedAt = result.CompletedAt
                });
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public sealed class AddTemplateRequest
        {
            public int AccountId { get; set; }
            public int DraftId { get; set; }
        }

        public sealed class DeleteTemplateRequest
        {
            public int AccountId { get; set; }
            public int TemplateId { get; set; }
            public string Confirmation { get; set; }
        }

        private static object ToClientItem(WeixinOpenPlatformCodeTemplateItem item)
            => new
            {
                id = item.Id,
                userVersion = item.UserVersion,
                userDescription = item.UserDescription,
                createTime = item.CreateTime,
                isDraft = item.IsDraft
            };
    }
}

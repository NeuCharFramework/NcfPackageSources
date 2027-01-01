/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Subscriptions.cshtml.cs
    File description: Mini Program subscription-message administration page model.

    Created by: Senparc - 20261227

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

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager.MiniProgram
{
    public sealed class SubscriptionsModel : BaseAdminWeixinManagerModel
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinMiniProgramService _miniPrograms;

        public IReadOnlyList<WeixinPlatformAccountDto> Accounts { get; private set; } =
            Array.Empty<WeixinPlatformAccountDto>();
        public int AccountId { get; private set; }

        public SubscriptionsModel(
            Lazy<XncfModuleService> xncfModuleService,
            WeixinPlatformAccountService accounts,
            WeixinMiniProgramService miniPrograms) : base(xncfModuleService)
        {
            _accounts = accounts;
            _miniPrograms = miniPrograms;
        }

        public async Task OnGetAsync(int accountId = 0)
        {
            Accounts = (await _accounts.GetDtosAsync().ConfigureAwait(false))
                .Where(z => z.PlatformType == Senparc.Weixin.PlatformType.WxOpen && z.Enabled)
                .ToList();
            AccountId = Accounts.Any(z => z.Id == accountId)
                ? accountId
                : Accounts.FirstOrDefault()?.Id ?? 0;
        }

        public async Task<IActionResult> OnPostTemplatesAjaxAsync(
            [FromBody] TemplateRequest request)
        {
            if (request == null)
            {
                return Ok(new { }, false, "Mini Program template parameters are incomplete.");
            }

            try
            {
                var result = await _miniPrograms.GetSubscriptionTemplatesAsync(
                    request.AccountId,
                    request.Offset,
                    request.Count,
                    User?.Identity?.Name, request.Library).ConfigureAwait(false);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostKeywordsAjaxAsync([FromBody] TemplateRequest request)
        {
            if (request == null || !ModelState.IsValid) return BadRequest();
            try
            {
                var result = await _miniPrograms.GetSubscriptionKeywordsAsync(request.AccountId, request.Tid);
                return Ok(new { items = result["data"] });
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostInstallAjaxAsync([FromBody] TemplateRequest request)
        {
            if (request == null || !ModelState.IsValid) return BadRequest();
            try
            {
                var id = await _miniPrograms.InstallSubscriptionAsync(request.AccountId, request.Tid, request.Keywords, User?.Identity?.Name);
                return Ok(new { id });
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostSendAjaxAsync(
            [FromBody] SendRequest request)
        {
            if (request == null)
            {
                return Ok(new { }, false, "Mini Program subscription-message parameters are incomplete.");
            }

            try
            {
                var result = await _miniPrograms.SendSubscriptionMessageAsync(
                    request.AccountId,
                    request.OpenId,
                    request.TemplateId,
                    request.Page,
                    request.Data,
                    User?.Identity?.Name).ConfigureAwait(false);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public sealed class TemplateRequest
        {
            public int AccountId { get; set; }
            public int Offset { get; set; }
            public int Count { get; set; } = 20;
            public bool Library { get; set; }
            public int Tid { get; set; }
            public int[] Keywords { get; set; }
        }

        public sealed class SendRequest
        {
            public int AccountId { get; set; }
            public string OpenId { get; set; }
            public string TemplateId { get; set; }
            public string Page { get; set; }
            public string Data { get; set; }
        }
    }
}

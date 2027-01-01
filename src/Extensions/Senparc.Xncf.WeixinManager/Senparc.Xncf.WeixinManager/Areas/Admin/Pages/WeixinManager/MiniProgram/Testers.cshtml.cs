/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Testers.cshtml.cs
    File description: Mini Program experience tester page model.

    Created by: Senparc - 20261226

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Service;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager.MiniProgram
{
    public sealed class TestersModel : BaseAdminWeixinManagerModel
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinOpenPlatformAuthorizerService _authorizers;
        private readonly WeixinMiniProgramTesterService _testers;

        public IReadOnlyList<WeixinPlatformAccountDto> Accounts { get; private set; } =
            Array.Empty<WeixinPlatformAccountDto>();
        public IReadOnlyList<WeixinOpenPlatformAuthorizer> Authorizers { get; private set; } =
            Array.Empty<WeixinOpenPlatformAuthorizer>();
        public int AccountId { get; private set; }
        public int AuthorizerId { get; private set; }

        public TestersModel(
            Lazy<XncfModuleService> xncfModuleService,
            WeixinPlatformAccountService accounts,
            WeixinOpenPlatformAuthorizerService authorizers,
            WeixinMiniProgramTesterService testers) : base(xncfModuleService)
        {
            _accounts = accounts;
            _authorizers = authorizers;
            _testers = testers;
        }

        public async Task OnGetAsync(int accountId = 0, int authorizerId = 0)
        {
            Accounts = (await _accounts.GetDtosAsync().ConfigureAwait(false))
                .Where(z => z.PlatformType == Senparc.Weixin.PlatformType.Open && z.Enabled)
                .ToList();
            AccountId = Accounts.Any(z => z.Id == accountId)
                ? accountId
                : Accounts.FirstOrDefault()?.Id ?? 0;
            Authorizers = AccountId > 0
                ? await _authorizers.GetEnabledAsync(AccountId).ConfigureAwait(false)
                : Array.Empty<WeixinOpenPlatformAuthorizer>();
            AuthorizerId = Authorizers.Any(z => z.Id == authorizerId)
                ? authorizerId
                : Authorizers.FirstOrDefault()?.Id ?? 0;
        }

        public async Task<IActionResult> OnPostListAjaxAsync([FromBody] TesterRequest request)
        {
            if (request == null) return BadRequest();
            try
            {
                var result = await _testers.ListAsync(request.AccountId, request.AuthorizerId, User?.Identity?.Name);
                return Ok(new { members = result["members"]?.Select(member => new { userstr = (string)member["userstr"] }).ToArray() });
            }
            catch (Exception ex)
            {
                Senparc.CO2NET.Trace.SenparcTrace.BaseExceptionLog(ex);
                return Ok(new { }, false, WeixinManagerResource.Get("MiniProgram.TesterFailed", "Tester operation failed."));
            }
        }

        public async Task<IActionResult> OnPostBindAjaxAsync([FromBody] TesterRequest request)
            => await ExecuteAsync(request, true).ConfigureAwait(false);

        public async Task<IActionResult> OnPostUnbindAjaxAsync([FromBody] TesterRequest request)
            => await ExecuteAsync(request, false).ConfigureAwait(false);

        private async Task<IActionResult> ExecuteAsync(TesterRequest request, bool bind)
        {
            if (request == null)
            {
                return Ok(new { }, false, "Tester parameters are incomplete.");
            }
            try
            {
                var result = bind
                    ? await _testers.BindAsync(request.AccountId, request.AuthorizerId,
                        request.VerifyTicket, request.WechatId, User?.Identity?.Name).ConfigureAwait(false)
                    : await _testers.UnbindAsync(request.AccountId, request.AuthorizerId,
                        request.VerifyTicket, request.WechatId, User?.Identity?.Name).ConfigureAwait(false);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public sealed class TesterRequest
        {
            public int AccountId { get; set; }
            public int AuthorizerId { get; set; }
            public string VerifyTicket { get; set; }
            public string WechatId { get; set; }
        }
    }
}

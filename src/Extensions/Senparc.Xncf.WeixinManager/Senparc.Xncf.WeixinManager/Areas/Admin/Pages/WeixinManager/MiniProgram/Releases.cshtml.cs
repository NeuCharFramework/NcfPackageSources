/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: Releases.cshtml.cs
    File description: Mini Program version, review and release page model.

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
    public sealed class ReleasesModel : BaseAdminWeixinManagerModel
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinOpenPlatformAuthorizerService _authorizers;
        private readonly WeixinMiniProgramReleaseService _releases;

        public IReadOnlyList<WeixinPlatformAccountDto> Accounts { get; private set; } =
            Array.Empty<WeixinPlatformAccountDto>();
        public IReadOnlyList<WeixinOpenPlatformAuthorizer> Authorizers { get; private set; } =
            Array.Empty<WeixinOpenPlatformAuthorizer>();
        public int AccountId { get; private set; }
        public int AuthorizerId { get; private set; }

        public ReleasesModel(
            Lazy<XncfModuleService> xncfModuleService,
            WeixinPlatformAccountService accounts,
            WeixinOpenPlatformAuthorizerService authorizers,
            WeixinMiniProgramReleaseService releases) : base(xncfModuleService)
        {
            _accounts = accounts;
            _authorizers = authorizers;
            _releases = releases;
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

        public async Task<IActionResult> OnPostTemplatesAjaxAsync(
            [FromBody] ReleaseContextRequest request)
        {
            try
            {
                return Ok(await _releases.GetTemplateListAsync(
                    request.AccountId,
                    request.ComponentVerifyTicket,
                    User?.Identity?.Name).ConfigureAwait(false));
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostCommitAjaxAsync(
            [FromBody] CommitRequest request)
        {
            try
            {
                return Ok(await _releases.CommitAsync(
                    request.AccountId,
                    request.AuthorizerId,
                    request.ComponentVerifyTicket,
                    request.TemplateId,
                    request.ExtJson,
                    request.UserVersion,
                    request.UserDescription,
                    User?.Identity?.Name).ConfigureAwait(false));
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostReviewOptionsAjaxAsync([FromBody] ReleaseContextRequest request)
        {
            try
            {
                return Ok(await _releases.GetReviewOptionsAsync(request.AccountId, request.AuthorizerId, User?.Identity?.Name));
            }
            catch (InvalidOperationException ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostSubmitAuditAjaxAsync(
            [FromBody] SubmitAuditRequest request)
        {
            try
            {
                return Ok(await _releases.SubmitAuditAsync(
                    request.AccountId,
                    request.AuthorizerId,
                    request.ComponentVerifyTicket,
                    request.PageAddress,
                    request.FirstClass,
                    request.SecondClass,
                    request.ThirdClass,
                    User?.Identity?.Name, request.FirstId, request.SecondId, request.ThirdId, request.Title).ConfigureAwait(false));
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostAuditStatusAjaxAsync(
            [FromBody] ReleaseContextRequest request)
        {
            try
            {
                return Ok(await _releases.GetLatestAuditStatusAsync(
                    request.AccountId,
                    request.AuthorizerId,
                    request.ComponentVerifyTicket,
                    User?.Identity?.Name).ConfigureAwait(false));
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostReleaseAjaxAsync(
            [FromBody] ReleaseContextRequest request)
        {
            try
            {
                return Ok(await _releases.ReleaseAsync(
                    request.AccountId,
                    request.AuthorizerId,
                    request.ComponentVerifyTicket,
                    User?.Identity?.Name,
                    request.AuditId).ConfigureAwait(false));
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostGrayPlanAjaxAsync(
            [FromBody] ReleaseContextRequest request)
        {
            try
            {
                return Ok(await _releases.GetGrayReleasePlanAsync(
                    request.AccountId,
                    request.AuthorizerId,
                    request.ComponentVerifyTicket,
                    User?.Identity?.Name).ConfigureAwait(false));
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostGrayStartAjaxAsync(
            [FromBody] GrayReleaseRequest request)
        {
            try
            {
                return Ok(await _releases.StartGrayReleaseAsync(
                    request.AccountId,
                    request.AuthorizerId,
                    request.ComponentVerifyTicket,
                    request.GrayPercentage,
                    User?.Identity?.Name,
                    request.AuditId).ConfigureAwait(false));
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostGrayRevertAjaxAsync(
            [FromBody] ReleaseContextRequest request)
        {
            try
            {
                return Ok(await _releases.RevertGrayReleaseAsync(
                    request.AccountId,
                    request.AuthorizerId,
                    request.ComponentVerifyTicket,
                    User?.Identity?.Name).ConfigureAwait(false));
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public class ReleaseContextRequest
        {
            public int AccountId { get; set; }
            public int AuthorizerId { get; set; }
            public string ComponentVerifyTicket { get; set; }
            public string AuditId { get; set; }
        }

        public sealed class CommitRequest : ReleaseContextRequest
        {
            public int TemplateId { get; set; }
            public string ExtJson { get; set; }
            public string UserVersion { get; set; }
            public string UserDescription { get; set; }
        }

        public sealed class SubmitAuditRequest : ReleaseContextRequest
        {
            public string PageAddress { get; set; }
            public string Title { get; set; }
            public int FirstId { get; set; }
            public int SecondId { get; set; }
            public int ThirdId { get; set; }
            public string FirstClass { get; set; }
            public string SecondClass { get; set; }
            public string ThirdClass { get; set; }
        }

        public sealed class GrayReleaseRequest : ReleaseContextRequest
        {
            public int GrayPercentage { get; set; }
        }
    }
}

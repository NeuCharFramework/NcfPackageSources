/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Links.cshtml.cs
    File description: Mini Program URL Link, URL Scheme, and Short Link page model.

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
    public sealed class LinksModel : BaseAdminWeixinManagerModel
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinMiniProgramService _miniPrograms;

        public IReadOnlyList<WeixinPlatformAccountDto> Accounts { get; private set; } =
            Array.Empty<WeixinPlatformAccountDto>();
        public int AccountId { get; private set; }

        public LinksModel(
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

        public async Task<IActionResult> OnPostGenerateAjaxAsync(
            [FromBody] GenerateRequest request)
        {
            if (request == null)
            {
                return Ok(new { }, false, "Mini Program link parameters are incomplete.");
            }

            try
            {
                var result = await _miniPrograms.GenerateLinkAsync(
                    request.AccountId,
                    request.LinkType,
                    request.Path,
                    request.Query,
                    request.Title,
                    request.EnvironmentVersion,
                    request.IsPermanent,
                    request.ExpiresAtUtc,
                    User?.Identity?.Name).ConfigureAwait(false);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public sealed class GenerateRequest
        {
            public int AccountId { get; set; }
            public string LinkType { get; set; }
            public string Path { get; set; }
            public string Query { get; set; }
            public string Title { get; set; }
            public string EnvironmentVersion { get; set; }
            public bool IsPermanent { get; set; }
            public DateTimeOffset? ExpiresAtUtc { get; set; }
        }
    }
}

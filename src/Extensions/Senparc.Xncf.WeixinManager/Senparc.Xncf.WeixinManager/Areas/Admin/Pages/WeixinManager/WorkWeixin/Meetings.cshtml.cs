/*----------------------------------------------------------------
    Copyright (C) 2027 Senparc
    File name: Meetings.cshtml.cs
    File description: WeCom meeting and meeting-room administration page.
    Created by: Senparc - 20261231

    Modified by: Senparc - 20261231
    Change description: v1.1.2-preview.12 Add the WeCom meetings administration page.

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
    public sealed class MeetingsModel : BaseAdminWeixinManagerModel
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinWorkMeetingService _meetings;

        public WeixinPlatformAccountDto[] Accounts { get; private set; } =
            Array.Empty<WeixinPlatformAccountDto>();
        public int AccountId { get; private set; }

        public MeetingsModel(
            Lazy<XncfModuleService> xncfModuleService,
            WeixinPlatformAccountService accounts,
            WeixinWorkMeetingService meetings)
            : base(xncfModuleService)
        {
            _accounts = accounts;
            _meetings = meetings;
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

        public async Task<IActionResult> OnPostExecuteAjaxAsync([FromBody] WeixinWorkMeetingRequest request)
        {
            var identity = User?.Identity;
            if (identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(identity.Name)
                || XncfRegister is not Register)
            {
                return Forbid();
            }

            if (request == null)
            {
                return Ok(new { }, false, WeixinManagerResource.Get("WorkWeixin.MeetingInvalid"));
            }

            try
            {
                var page = await _meetings.ExecuteAsync(request, identity.Name).ConfigureAwait(false);
                return Ok(new { rows = page.Rows, nextCursor = page.NextCursor });
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }
    }
}

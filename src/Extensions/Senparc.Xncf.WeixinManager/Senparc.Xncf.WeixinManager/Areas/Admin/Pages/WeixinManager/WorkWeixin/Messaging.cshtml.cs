/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: Messaging.cshtml.cs
    File description: Administrative WeCom application messaging page model.

    Created by: Senparc - 20261226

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
    public sealed class MessagingModel : BaseAdminWeixinManagerModel
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinWorkMessagingService _messaging;

        public WeixinPlatformAccountDto[] Accounts { get; private set; } =
            Array.Empty<WeixinPlatformAccountDto>();
        public int AccountId { get; private set; }

        public MessagingModel(
            Lazy<XncfModuleService> xncfModuleService,
            WeixinPlatformAccountService accounts,
            WeixinWorkMessagingService messaging) : base(xncfModuleService)
        {
            _accounts = accounts;
            _messaging = messaging;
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

        public async Task<IActionResult> OnGetRecipientsAjaxAsync(
            [FromServices] WeixinWorkDiagnosticsService directory, int accountId, string kind, long departmentId = 0)
        {
            try
            {
                return Ok(await directory.GetRecipientsAsync(accountId, kind, departmentId, User?.Identity?.Name));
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
                return Ok(new { }, false, "Message parameters are incomplete.");
            }

            try
            {
                if (request.ToUser?.Contains("@all", StringComparison.OrdinalIgnoreCase) == true)
                    return Ok(new { }, false, WeixinManagerResource.Get("Work.All", "Select all members explicitly."));
                var result = await _messaging.SendTextAsync(
                    request.AccountId,
                    request.AgentId,
                    request.Content,
                    request.Everyone ? "@all" : request.ToUser,
                    request.Everyone ? null : request.ToParty,
                    request.Everyone ? null : request.ToTag,
                    request.Safe,
                    request.DuplicateCheck,
                    request.DuplicateCheckInterval,
                    User?.Identity?.Name).ConfigureAwait(false);
                return Ok(new
                {
                    id = (string)result["msgid"],
                    invalid = string.Join(" · ", new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" }
                        .Select(key => (string)result[key]).Where(value => !string.IsNullOrWhiteSpace(value)))
                });
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public sealed class SendRequest
        {
            public int AccountId { get; set; }
            public string AgentId { get; set; }
            public string Content { get; set; }
            public string ToUser { get; set; }
            public bool Everyone { get; set; }
            public string ToParty { get; set; }
            public string ToTag { get; set; }
            public bool Safe { get; set; }
            public bool DuplicateCheck { get; set; } = true;
            public int DuplicateCheckInterval { get; set; } = 1800;
        }
    }
}

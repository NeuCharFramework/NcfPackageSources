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

        public async Task<IActionResult> OnPostSendAjaxAsync(
            [FromBody] SendRequest request)
        {
            if (request == null)
            {
                return Ok(new { }, false, "Message parameters are incomplete.");
            }

            try
            {
                var result = await _messaging.SendTextAsync(
                    request.AccountId,
                    request.AgentId,
                    request.Content,
                    request.ToUser,
                    request.ToParty,
                    request.ToTag,
                    request.Safe,
                    request.DuplicateCheck,
                    request.DuplicateCheckInterval,
                    User?.Identity?.Name).ConfigureAwait(false);
                return Ok(result);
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
            public string ToParty { get; set; }
            public string ToTag { get; set; }
            public bool Safe { get; set; }
            public bool DuplicateCheck { get; set; } = true;
            public int DuplicateCheckInterval { get; set; } = 1800;
        }
    }
}

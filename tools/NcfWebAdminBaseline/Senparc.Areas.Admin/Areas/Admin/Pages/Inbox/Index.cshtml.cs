/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Index.cshtml.cs
    File description: Personal inbox page

    Created by: Senparc - 20261229

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Areas.Admin.Domain.Services;
using Senparc.Ncf.AreaBase.Admin.Filters;
using Senparc.Ncf.Core.Authorization;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Core.WorkContext.Provider;
using Senparc.Ncf.Shared.Abstractions.NeuBell;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Areas.Admin.Areas.Admin.Pages.Inbox;

[IgnoreAuth]
[AdminAuthorize(NcfAuthorizationPolicyNames.AdminOnly)]
public sealed class IndexModel(
    IServiceProvider serviceProvider,
    AdminInboxMessageService inboxService,
    IAdminWorkContextProvider adminWorkContextProvider,
    INeuBellPublisher neuBellPublisher) : BaseAdminPageModel(serviceProvider)
{
    private readonly AdminInboxMessageService _inboxService = inboxService;
    private readonly IAdminWorkContextProvider _adminWorkContextProvider =
        adminWorkContextProvider;
    private readonly INeuBellPublisher _neuBellPublisher = neuBellPublisher;

    public IActionResult OnGet() => Page();

    public async Task<IActionResult> OnGetListAsync(
        [FromQuery] bool unreadOnly = false,
        [FromQuery] int take = 100)
    {
        var userId = GetAdminUserId();
        if (userId <= 0)
        {
            return Unauthorized();
        }

        var messages = await _inboxService.GetForUserAsync(userId, unreadOnly, take)
            .ConfigureAwait(false);
        return Ok(new
        {
            unreadCount = await _inboxService.GetUnreadCountAsync(userId)
                .ConfigureAwait(false),
            items = messages.Select(ToDto).ToArray()
        });
    }

    public async Task<IActionResult> OnPostReadAsync([FromBody] MessageIdRequest request)
    {
        var userId = GetAdminUserId();
        if (userId <= 0 || request?.Id <= 0)
        {
            return BadRequest(new { success = false, errorMessage = "消息参数无效。" });
        }

        var changed = await _inboxService.MarkReadAsync(request.Id, userId)
            .ConfigureAwait(false);
        if (changed)
        {
            await _neuBellPublisher.NotifyChangedAsync(
                    AdminInboxNeuBellProvider.ProviderIdValue,
                    HttpContext.RequestAborted)
                .ConfigureAwait(false);
        }
        return changed
            ? Ok(new { success = true })
            : NotFound(new { success = false, errorMessage = "消息不存在或不属于当前账号。" });
    }

    public async Task<IActionResult> OnPostReadAllAsync()
    {
        var userId = GetAdminUserId();
        if (userId <= 0)
        {
            return Unauthorized();
        }

        var count = await _inboxService.MarkAllReadAsync(userId).ConfigureAwait(false);
        if (count > 0)
        {
            await _neuBellPublisher.NotifyChangedAsync(
                    AdminInboxNeuBellProvider.ProviderIdValue,
                    HttpContext.RequestAborted)
                .ConfigureAwait(false);
        }
        return Ok(new { success = true, count });
    }

    private int GetAdminUserId() =>
        _adminWorkContextProvider.GetAdminWorkContext()?.AdminUserId ?? 0;

    private static object ToDto(
        Senparc.Areas.Admin.Domain.Models.DatabaseModel.AdminInboxMessage message) =>
        new
        {
            message.Id,
            message.Category,
            message.Subject,
            message.Body,
            message.DetailUrl,
            message.SourceType,
            message.SourceId,
            message.Severity,
            message.IsRead,
            message.AddTime,
            message.ReadAt
        };

    public sealed class MessageIdRequest
    {
        public int Id { get; set; }
    }
}

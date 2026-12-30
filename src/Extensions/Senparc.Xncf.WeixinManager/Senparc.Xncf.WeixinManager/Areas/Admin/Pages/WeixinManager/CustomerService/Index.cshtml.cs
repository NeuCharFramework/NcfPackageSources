/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: Index.cshtml.cs
    File description: Official-account customer service management

    Created by: Senparc - 20261225

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Core.WorkContext.Provider;
using Senparc.Ncf.Service;
using Senparc.Ncf.Shared.Abstractions.Admin;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager.CustomerService;

public sealed class IndexModel : Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager.BaseAdminWeixinManagerModel
{
    private readonly MpAccountService _accounts;
    private readonly WeixinCustomerServiceService _customerService;
    private readonly IAdminWorkContextProvider _adminWorkContextProvider;
    private readonly IReadOnlyList<IAdminAssigneeDirectory> _assigneeDirectories;

    public IReadOnlyList<MpAccount> Accounts { get; private set; } = Array.Empty<MpAccount>();
    public IReadOnlyList<AdminAssigneeInfo> Assignees { get; private set; } = Array.Empty<AdminAssigneeInfo>();
    public int AccountId { get; private set; }

    public IndexModel(
        Lazy<XncfModuleService> xncfModuleService,
        MpAccountService accounts,
        WeixinCustomerServiceService customerService,
        IAdminWorkContextProvider adminWorkContextProvider,
        IEnumerable<IAdminAssigneeDirectory> assigneeDirectories)
        : base(xncfModuleService)
    {
        _accounts = accounts;
        _customerService = customerService;
        _adminWorkContextProvider = adminWorkContextProvider;
        _assigneeDirectories = assigneeDirectories?.ToArray()
            ?? Array.Empty<IAdminAssigneeDirectory>();
    }

    public async Task OnGetAsync(int accountId = 0)
    {
        Accounts = await _accounts.GetObjectListAsync(
                0,
                0,
                account => account.Enabled,
                account => account.Id,
                OrderingType.Descending)
            .ConfigureAwait(false);
        AccountId = accountId > 0
            ? accountId
            : Accounts.FirstOrDefault()?.Id ?? 0;
        Assignees = await GetAssigneesAsync(HttpContext.RequestAborted)
            .ConfigureAwait(false);
    }

    public async Task<IActionResult> OnGetDataAjaxAsync(
        int accountId,
        string status = "open",
        int? assignedAdminUserId = null,
        int conversationId = 0)
    {
        await EnsureAccountAsync(accountId).ConfigureAwait(false);
        var conversations = await _customerService.GetConversationsAsync(
                accountId,
                status,
                assignedAdminUserId,
                1,
                100)
            .ConfigureAwait(false);
        var messages = conversationId > 0
            ? await _customerService.GetMessagesAsync(conversationId)
                .ConfigureAwait(false)
            : Array.Empty<WeixinCustomerServiceMessage>();
        return Ok(new
        {
            conversations,
            messages,
            assignees = await GetAssigneesAsync(HttpContext.RequestAborted)
        });
    }

    public async Task<IActionResult> OnPostAssignAjaxAsync(
        [FromBody] ConversationAssignmentRequest request)
    {
        if (request == null || request.ConversationId <= 0)
        {
            return Ok(new { }, false, "客服会话参数无效。");
        }
        if (request.AssignedAdminUserId is < 0)
        {
            return Ok(new { }, false, "客服人员参数无效。");
        }
        if (request.AssignedAdminUserId > 0 &&
            !await IsAssignableAsync(request.AssignedAdminUserId, HttpContext.RequestAborted)
                .ConfigureAwait(false))
        {
            return Ok(new { }, false, "所选管理员不可分配。");
        }

        var conversation = await _customerService.AssignAsync(
                request.ConversationId,
                request.AssignedAdminUserId == 0
                    ? null
                    : request.AssignedAdminUserId)
            .ConfigureAwait(false);
        return Ok(new
        {
            id = conversation.Id,
            assignedAdminUserId = conversation.AssignedAdminUserId,
            status = conversation.Status
        });
    }

    public async Task<IActionResult> OnPostReadAjaxAsync(
        [FromBody] ConversationIdRequest request)
    {
        if (request == null || request.ConversationId <= 0)
        {
            return Ok(new { }, false, "客服会话参数无效。");
        }
        var conversation = await _customerService.MarkReadAsync(request.ConversationId)
            .ConfigureAwait(false);
        return Ok(new { id = conversation.Id, unreadCount = conversation.UnreadCount });
    }

    public async Task<IActionResult> OnPostCloseAjaxAsync(
        [FromBody] ConversationStateRequest request)
    {
        if (request == null || request.ConversationId <= 0)
        {
            return Ok(new { }, false, "客服会话参数无效。");
        }
        var conversation = await _customerService.SetClosedAsync(
                request.ConversationId,
                request.Closed)
            .ConfigureAwait(false);
        return Ok(new { id = conversation.Id, status = conversation.Status });
    }

    public async Task<IActionResult> OnPostSendAjaxAsync(
        [FromBody] SendMessageRequest request)
    {
        if (request == null || request.ConversationId <= 0 ||
            (string.Equals(request.MessageType, "text", StringComparison.OrdinalIgnoreCase)
                ? string.IsNullOrWhiteSpace(request.Content)
                : string.IsNullOrWhiteSpace(request.MediaId)))
        {
            return Ok(new { }, false, "客服消息不能为空。");
        }

        var message = string.Equals(request.MessageType, "text", StringComparison.OrdinalIgnoreCase)
            ? await _customerService.SendTextAsync(
                    request.ConversationId,
                    GetAdminUserId(),
                    request.Content,
                    HttpContext.RequestAborted)
                .ConfigureAwait(false)
            : await _customerService.SendMediaAsync(
                    request.ConversationId,
                    GetAdminUserId(),
                    request.MessageType,
                    request.MediaId,
                    request.Content,
                    request.Description,
                    request.ThumbMediaId,
                    HttpContext.RequestAborted)
                .ConfigureAwait(false);
        return Ok(new
        {
            id = message.Id,
            status = message.Status,
            conversationId = message.ConversationId
        });
    }

    private async Task EnsureAccountAsync(int accountId)
    {
        var account = await _accounts.GetObjectAsync(item => item.Id == accountId)
            .ConfigureAwait(false);
        if (account == null || !account.Enabled)
        {
            throw new InvalidOperationException("公众号配置不存在或已停用。");
        }
    }

    private async Task<IReadOnlyList<AdminAssigneeInfo>> GetAssigneesAsync(
        CancellationToken cancellationToken)
    {
        foreach (var directory in _assigneeDirectories)
        {
            var users = await directory.GetAssignableAsync(cancellationToken)
                .ConfigureAwait(false);
            if (users.Count > 0)
            {
                return users;
            }
        }

        var currentId = GetAdminUserId();
        return currentId > 0
            ? new[] { new AdminAssigneeInfo(currentId, User?.Identity?.Name ?? currentId.ToString()) }
            : Array.Empty<AdminAssigneeInfo>();
    }

    private async Task<bool> IsAssignableAsync(int adminUserId, CancellationToken cancellationToken)
    {
        var assignees = await GetAssigneesAsync(cancellationToken).ConfigureAwait(false);
        return assignees.Any(item => item.Id == adminUserId);
    }

    private int GetAdminUserId() =>
        _adminWorkContextProvider.GetAdminWorkContext()?.AdminUserId ?? 0;

    public class ConversationIdRequest
    {
        public int ConversationId { get; set; }
    }

    public sealed class ConversationStateRequest : ConversationIdRequest
    {
        public bool Closed { get; set; }
    }

    public sealed class ConversationAssignmentRequest : ConversationIdRequest
    {
        public int AssignedAdminUserId { get; set; }
    }

    public sealed class SendMessageRequest : ConversationIdRequest
    {
        public string MessageType { get; set; } = "text";
        public string Content { get; set; }
        public string MediaId { get; set; }
        public string Description { get; set; }
        public string ThumbMediaId { get; set; }
    }
}

/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Index.cshtml.cs
    File description: Official-account customer service management

    Created by: Senparc - 20261225

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

    Modified by: Senparc - 20270102
    Change description: Expose registered MessageHandler names for customer-service callback setup.

    Modified by: Senparc - 20270102
    Change description: Advertise built-in callback fallback availability to the customer-service page.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Core.WorkContext.Provider;
using Senparc.Ncf.Service;
using Senparc.Ncf.Shared.Abstractions.Admin;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager.CustomerService;

public sealed class IndexModel : Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager.BaseAdminWeixinManagerModel
{
    private readonly MpAccountService _accounts;
    private readonly WeixinCustomerServiceService _customerService;
    private readonly WeixinOfficialKfService _kf;
    private readonly IAdminWorkContextProvider _adminWorkContextProvider;
    private readonly IReadOnlyList<IAdminAssigneeDirectory> _assigneeDirectories;

    public IReadOnlyList<MpAccount> Accounts { get; private set; } = Array.Empty<MpAccount>();
    public IReadOnlyList<AdminAssigneeInfo> Assignees { get; private set; } = Array.Empty<AdminAssigneeInfo>();
    public IReadOnlyList<string> RegisteredMessageHandlerNames { get; private set; } = Array.Empty<string>();
    public bool BuiltInMessageHandlerAvailable => true;
    public int AccountId { get; private set; }
    public string InitialOpenId { get; private set; }

    public IndexModel(
        Lazy<XncfModuleService> xncfModuleService,
        MpAccountService accounts,
        WeixinCustomerServiceService customerService,
        WeixinOfficialKfService kf,
        IAdminWorkContextProvider adminWorkContextProvider,
        IEnumerable<IAdminAssigneeDirectory> assigneeDirectories)
        : base(xncfModuleService)
    {
        _accounts = accounts;
        _customerService = customerService;
        _kf = kf;
        _adminWorkContextProvider = adminWorkContextProvider;
        _assigneeDirectories = assigneeDirectories?.ToArray()
            ?? Array.Empty<IAdminAssigneeDirectory>();
    }

    public async Task OnGetAsync(int accountId = 0, string openId = null)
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
        InitialOpenId = WeixinCustomerServiceDeskRules.NormalizeOpenId(openId);
        RegisteredMessageHandlerNames = Register.MpMessageHandlerNames.Keys
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
        Assignees = await GetAssigneesAsync(HttpContext.RequestAborted)
            .ConfigureAwait(false);
    }

    public async Task<IActionResult> OnGetDataAjaxAsync(
        int accountId,
        string status = "open",
        int? assignedAdminUserId = null,
        int conversationId = 0,
        string keyword = null)
    {
        await EnsureAccountAsync(accountId).ConfigureAwait(false);
        var conversations = await _customerService.GetDeskConversationsAsync(
                accountId,
                status,
                assignedAdminUserId,
                keyword)
            .ConfigureAwait(false);
        var messages = conversationId > 0
            ? await _customerService.GetMessagesAsync(conversationId)
                .ConfigureAwait(false)
            : Array.Empty<WeixinCustomerServiceMessage>();
        var selected = conversationId > 0
            ? conversations.FirstOrDefault(item => item.Id == conversationId)
                ?? await _customerService.GetDeskConversationAsync(conversationId).ConfigureAwait(false)
            : null;
        return Ok(new
        {
            conversations,
            messages,
            selected,
            assignees = await GetAssigneesAsync(HttpContext.RequestAborted)
        });
    }

    public async Task<IActionResult> OnPostStartAjaxAsync([FromBody] StartConversationRequest request)
    {
        if (request == null || request.AccountId <= 0
            || string.IsNullOrWhiteSpace(request.OpenId))
        {
            return Ok(new { }, false, WeixinManagerResource.Get(
                "CustomerService.StartFailed", "Unable to start the conversation."));
        }

        try
        {
            await EnsureAccountAsync(request.AccountId).ConfigureAwait(false);
            var conversation = await _customerService.StartConversationAsync(
                    request.AccountId,
                    request.OpenId,
                    HttpContext.RequestAborted)
                .ConfigureAwait(false);
            return Ok(await _customerService.GetDeskConversationAsync(conversation.Id)
                .ConfigureAwait(false));
        }
        catch (Exception)
        {
            return Ok(new { }, false, WeixinManagerResource.Get(
                "CustomerService.StartFailed", "Unable to start the conversation."));
        }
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
            return Ok(new { }, false, WeixinManagerResource.Get(
                "CustomerService.MessageRequired", "Enter a customer-service message."));
        }

        WeixinCustomerServiceMessage message;
        try
        {
            message = string.Equals(request.MessageType, "text", StringComparison.OrdinalIgnoreCase)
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
        }
        catch (Exception ex)
        {
            return Ok(new { }, false, ex.Message);
        }

        if (string.Equals(message.Status, "failed", StringComparison.OrdinalIgnoreCase))
        {
            return Ok(new { id = message.Id, status = message.Status }, false,
                message.ErrorMessage ?? WeixinManagerResource.Get(
                    "CustomerService.SendFailed", "Failed to send the message."));
        }

        return Ok(new
        {
            id = message.Id,
            status = message.Status,
            conversationId = message.ConversationId
        });
    }

    public async Task<IActionResult> OnGetKfAjaxAsync(int accountId)
    {
        try
        {
            var accounts = await _kf.ListAsync(accountId).ConfigureAwait(false);
            var waiting = await _kf.GetWaitCasesAsync(accountId).ConfigureAwait(false);
            return Ok(new { accounts, waiting });
        }
        catch (Exception ex)
        {
            return Ok(new { }, false, ex.Message);
        }
    }

    public async Task<IActionResult> OnPostKfAddAjaxAsync([FromBody] KfAccountRequest request)
        => await RunKfAsync(request, () => _kf.AddAsync(request.AccountId, request.KfAccount, request.Nickname, request.Password, User?.Identity?.Name));

    public async Task<IActionResult> OnPostKfUpdateAjaxAsync([FromBody] KfAccountRequest request)
        => await RunKfAsync(request, () => _kf.UpdateAsync(request.AccountId, request.KfAccount, request.Nickname, request.Password, User?.Identity?.Name));

    public async Task<IActionResult> OnPostKfInviteAjaxAsync([FromBody] KfAccountRequest request)
        => await RunKfAsync(request, () => _kf.InviteAsync(request.AccountId, request.KfAccount, request.InviteWx, User?.Identity?.Name));

    public async Task<IActionResult> OnPostKfDeleteAjaxAsync([FromBody] KfAccountRequest request)
        => await RunKfAsync(request, () => _kf.DeleteAsync(request.AccountId, request.KfAccount, User?.Identity?.Name));

    public async Task<IActionResult> OnPostKfHeadimgAjaxAsync(
        [FromForm] int accountId, [FromForm] string kfAccount, [FromForm] IFormFile file)
    {
        if (file == null)
        {
            return Ok(new { }, false, WeixinManagerResource.Get("Kf.HeadimgInvalid", "Upload a JPG or PNG avatar."));
        }

        var tempPath = Path.Combine(Path.GetTempPath(), "ncf-kf-" + Guid.NewGuid().ToString("N") + Path.GetExtension(file.FileName));
        try
        {
            WeixinKfHeadimgRules.Validate(file.FileName, file.Length);
            await using (var input = file.OpenReadStream())
            await using (var output = System.IO.File.Create(tempPath))
            {
                await input.CopyToAsync(output).ConfigureAwait(false);
            }

            await _kf.UploadHeadimgAsync(accountId, kfAccount, tempPath, User?.Identity?.Name).ConfigureAwait(false);
            return Ok(new { saved = true });
        }
        catch (Exception ex)
        {
            return Ok(new { }, false, ex.Message);
        }
        finally
        {
            if (System.IO.File.Exists(tempPath))
            {
                System.IO.File.Delete(tempPath);
            }
        }
    }

    public async Task<IActionResult> OnGetKfSessionStateAjaxAsync(int accountId, string openId)
    {
        try
        {
            return Ok(await _kf.GetSessionStateAsync(accountId, openId).ConfigureAwait(false));
        }
        catch (Exception ex)
        {
            return Ok(new { }, false, ex.Message);
        }
    }

    public async Task<IActionResult> OnGetKfSessionsAjaxAsync(int accountId, string kfAccount)
    {
        try
        {
            return Ok(new { sessions = await _kf.GetSessionsAsync(accountId, kfAccount).ConfigureAwait(false) });
        }
        catch (Exception ex)
        {
            return Ok(new { }, false, ex.Message);
        }
    }

    public async Task<IActionResult> OnPostKfSessionAjaxAsync([FromBody] KfSessionRequest request)
    {
        if (request == null) return Ok(new { }, false, WeixinManagerResource.Get("Kf.OperationFailed", "Customer service operation failed."));
        return await RunKfAsync(new KfAccountRequest { AccountId = request.AccountId }, () => request.Close
            ? _kf.CloseSessionAsync(request.AccountId, request.OpenId, request.KfAccount, request.Text, User?.Identity?.Name)
            : _kf.CreateSessionAsync(request.AccountId, request.OpenId, request.KfAccount, request.Text, User?.Identity?.Name));
    }

    public async Task<IActionResult> OnGetKfRecordsAjaxAsync(int accountId, DateTime start, DateTime end, int pageIndex = 1)
    {
        try
        {
            return Ok(await _kf.GetRecordsAsync(accountId, start, end, pageIndex).ConfigureAwait(false));
        }
        catch (Exception ex)
        {
            return Ok(new { }, false, ex.Message);
        }
    }

    public async Task<IActionResult> OnGetKfMessagesAjaxAsync(
        int accountId, DateTime start, DateTime end, long messageId = 1)
    {
        try
        {
            return Ok(await _kf.GetMessagesAsync(accountId, start, end, messageId).ConfigureAwait(false));
        }
        catch (Exception ex)
        {
            return Ok(new { }, false, ex.Message);
        }
    }

    private async Task<IActionResult> RunKfAsync(KfAccountRequest request, Func<Task> action)
    {
        if (request == null || request.AccountId <= 0)
        {
            return Ok(new { }, false, WeixinManagerResource.Get("Kf.OperationFailed", "Customer service operation failed."));
        }

        try
        {
            await action().ConfigureAwait(false);
            return Ok(new { saved = true });
        }
        catch (Exception ex)
        {
            return Ok(new { }, false, ex.Message);
        }
    }

    public sealed class KfAccountRequest
    {
        public int AccountId { get; set; }
        public string KfAccount { get; set; }
        public string Nickname { get; set; }
        public string Password { get; set; }
        public string InviteWx { get; set; }
    }

    public sealed class KfSessionRequest
    {
        public int AccountId { get; set; }
        public string OpenId { get; set; }
        public string KfAccount { get; set; }
        public string Text { get; set; }
        public bool Close { get; set; }
    }

    private async Task EnsureAccountAsync(int accountId)
    {
        var account = await _accounts.GetObjectAsync(item => item.Id == accountId)
            .ConfigureAwait(false);
        if (account == null || !account.Enabled)
        {
            throw new InvalidOperationException(WeixinManagerResource.Format(
                "Account.ConfigurationNotFound",
                "Official account configuration was not found: {0}",
                accountId));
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

    public sealed class StartConversationRequest
    {
        public int AccountId { get; set; }
        public string OpenId { get; set; }
    }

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

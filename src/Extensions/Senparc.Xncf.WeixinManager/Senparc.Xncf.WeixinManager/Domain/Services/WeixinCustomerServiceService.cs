/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinCustomerServiceService.cs
    File description: Official-account customer service workflows

    Created by: Senparc - 20261225

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Service;
using Senparc.Ncf.Shared.Abstractions.Admin;
using Senparc.Weixin.MP.AdvancedAPIs;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services;

/// <summary>
/// Provides durable conversation assignment, message history and official
/// customer-service sending for one公众号 account.
/// </summary>
public sealed class WeixinCustomerServiceService
{
    private readonly MpAccountService _accounts;
    private readonly ServiceBase<WeixinCustomerServiceConversation> _conversations;
    private readonly ServiceBase<WeixinCustomerServiceMessage> _messages;
    private readonly WeixinAuditLogService _audit;
    private readonly IReadOnlyList<IAdminAssigneeDirectory> _assigneeDirectories;

    public WeixinCustomerServiceService(
        MpAccountService accounts,
        ServiceBase<WeixinCustomerServiceConversation> conversations,
        ServiceBase<WeixinCustomerServiceMessage> messages,
        WeixinAuditLogService audit,
        IEnumerable<IAdminAssigneeDirectory> assigneeDirectories)
    {
        _accounts = accounts;
        _conversations = conversations;
        _messages = messages;
        _audit = audit;
        _assigneeDirectories = assigneeDirectories?.ToArray()
            ?? Array.Empty<IAdminAssigneeDirectory>();
    }

    public async Task<WeixinCustomerServiceConversation> GetOrCreateConversationAsync(
        int accountId,
        string openId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var conversation = await _conversations.GetObjectAsync(
                item => item.MpAccountId == accountId && item.OpenId == openId)
            .ConfigureAwait(false);
        if (conversation != null)
        {
            return conversation;
        }

        conversation = new WeixinCustomerServiceConversation(accountId, openId);
        await _conversations.SaveObjectAsync(conversation).ConfigureAwait(false);
        return conversation;
    }

    public async Task RecordInboundAsync(
        int accountId,
        string openId,
        string messageType,
        string content,
        CancellationToken cancellationToken = default)
    {
        var conversation = await GetOrCreateConversationAsync(
                accountId,
                openId,
                cancellationToken)
            .ConfigureAwait(false);
        conversation.RecordMessage(content, fromUser: true);
        await _conversations.SaveObjectAsync(conversation).ConfigureAwait(false);

        var message = new WeixinCustomerServiceMessage(
            conversation.Id,
            accountId,
            openId,
            "inbound",
            messageType,
            content);
        await _messages.SaveObjectAsync(message).ConfigureAwait(false);
    }

    public async Task RecordOutboundAsync(
        int accountId,
        string openId,
        string messageType,
        string content,
        int? operatorAdminUserId = null,
        CancellationToken cancellationToken = default)
    {
        var conversation = await GetOrCreateConversationAsync(
                accountId,
                openId,
                cancellationToken)
            .ConfigureAwait(false);
        conversation.RecordMessage(content, fromUser: false);
        await _conversations.SaveObjectAsync(conversation).ConfigureAwait(false);

        var message = new WeixinCustomerServiceMessage(
            conversation.Id,
            accountId,
            openId,
            "outbound",
            messageType,
            content,
            operatorAdminUserId);
        message.MarkSent(null);
        await _messages.SaveObjectAsync(message).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<WeixinCustomerServiceConversation>> GetConversationsAsync(
        int accountId,
        string status,
        int? assignedAdminUserId,
        int pageIndex = 1,
        int pageSize = 50)
    {
        var normalizedStatus = string.IsNullOrWhiteSpace(status) ? null : status.Trim();
        var items = await _conversations.GetObjectListAsync(
                pageIndex,
                pageSize,
                item => item.MpAccountId == accountId
                    && (normalizedStatus == null || item.Status == normalizedStatus)
                    && (!assignedAdminUserId.HasValue ||
                        item.AssignedAdminUserId == assignedAdminUserId),
                item => item.LastMessageAt,
                OrderingType.Descending)
            .ConfigureAwait(false);
        return items?.ToList() ?? new List<WeixinCustomerServiceConversation>();
    }

    public async Task<IReadOnlyList<WeixinCustomerServiceMessage>> GetMessagesAsync(
        int conversationId,
        int pageSize = 200)
    {
        var items = await _messages.GetObjectListAsync(
                1,
                pageSize,
                item => item.ConversationId == conversationId,
                item => item.MessageAt,
                OrderingType.Ascending)
            .ConfigureAwait(false);
        return items?.ToList() ?? new List<WeixinCustomerServiceMessage>();
    }

    public async Task<WeixinCustomerServiceConversation> AssignAsync(
        int conversationId,
        int? adminUserId)
    {
        if (adminUserId.HasValue &&
            !await IsAssignableAsync(adminUserId.Value).ConfigureAwait(false))
        {
            throw new InvalidOperationException("所选管理员不可分配。");
        }
        var conversation = await GetConversationAsync(conversationId)
            .ConfigureAwait(false);
        conversation.AssignTo(adminUserId);
        await _conversations.SaveObjectAsync(conversation).ConfigureAwait(false);
        return conversation;
    }

    public async Task<WeixinCustomerServiceConversation> MarkReadAsync(int conversationId)
    {
        var conversation = await GetConversationAsync(conversationId)
            .ConfigureAwait(false);
        conversation.MarkRead();
        await _conversations.SaveObjectAsync(conversation).ConfigureAwait(false);
        return conversation;
    }

    public async Task<WeixinCustomerServiceConversation> SetClosedAsync(
        int conversationId,
        bool closed)
    {
        var conversation = await GetConversationAsync(conversationId)
            .ConfigureAwait(false);
        if (closed)
        {
            conversation.Close();
        }
        else
        {
            conversation.Reopen();
        }
        await _conversations.SaveObjectAsync(conversation).ConfigureAwait(false);
        return conversation;
    }

    public async Task<WeixinCustomerServiceMessage> SendTextAsync(
        int conversationId,
        int adminUserId,
        string content,
        CancellationToken cancellationToken = default)
    {
        if (adminUserId <= 0)
        {
            throw new InvalidOperationException("管理员身份无效。");
        }
        if (string.IsNullOrWhiteSpace(content))
        {
            throw new ArgumentException("客服消息不能为空。", nameof(content));
        }

        var conversation = await GetConversationAsync(conversationId)
            .ConfigureAwait(false);
        var account = await _accounts.GetObjectAsync(
                item => item.Id == conversation.MpAccountId)
            .ConfigureAwait(false);
        EnsureAccount(account);
        var credentials = _accounts.GetCredentials(account);
        var message = new WeixinCustomerServiceMessage(
            conversation.Id,
            account.Id,
            conversation.OpenId,
            "outbound",
            "text",
            content,
            adminUserId);
        await _messages.SaveObjectAsync(message).ConfigureAwait(false);

        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            var result = await CustomApi.SendTextAsync(
                    credentials.AppId,
                    conversation.OpenId,
                    content)
                .ConfigureAwait(false);
            if (result.errcode != 0)
            {
                message.MarkFailed(result.errmsg);
                await _messages.SaveObjectAsync(message).ConfigureAwait(false);
                throw new InvalidOperationException(result.errmsg);
            }

            message.MarkSent(null);
            conversation.RecordMessage(content, fromUser: false);
            await _messages.SaveObjectAsync(message).ConfigureAwait(false);
            await _conversations.SaveObjectAsync(conversation).ConfigureAwait(false);
            await _audit.RecordAsync(
                    account.Id,
                    Senparc.Weixin.PlatformType.MP,
                    adminUserId.ToString(),
                    "customer-service.send-text",
                    true,
                    $"conversation:{conversation.Id}")
                .ConfigureAwait(false);
            return message;
        }
        catch (Exception ex)
        {
            message.MarkFailed(ex.Message);
            await _messages.SaveObjectAsync(message).ConfigureAwait(false);
            await _audit.RecordAsync(
                    account.Id,
                    Senparc.Weixin.PlatformType.MP,
                    adminUserId.ToString(),
                    "customer-service.send-text",
                    false,
                    ex.Message)
                .ConfigureAwait(false);
            throw;
        }
    }

    /// <summary>
    /// Sends an official customer-service media message. The media id must be
    /// obtained from the account-scoped Weixin media workflow; callers cannot
    /// submit arbitrary URLs or access tokens.
    /// </summary>
    public async Task<WeixinCustomerServiceMessage> SendMediaAsync(
        int conversationId,
        int adminUserId,
        string messageType,
        string mediaId,
        string title = null,
        string description = null,
        string thumbMediaId = null,
        CancellationToken cancellationToken = default)
    {
        if (adminUserId <= 0 || string.IsNullOrWhiteSpace(mediaId))
        {
            throw new ArgumentException("客服媒体消息参数无效。");
        }

        var conversation = await GetConversationAsync(conversationId).ConfigureAwait(false);
        var account = await _accounts.GetObjectAsync(item => item.Id == conversation.MpAccountId)
            .ConfigureAwait(false);
        EnsureAccount(account);
        var credentials = _accounts.GetCredentials(account);
        var normalizedType = (messageType ?? string.Empty).Trim().ToLowerInvariant();
        var message = new WeixinCustomerServiceMessage(
            conversation.Id,
            account.Id,
            conversation.OpenId,
            "outbound",
            normalizedType,
            title ?? mediaId,
            adminUserId);
        await _messages.SaveObjectAsync(message).ConfigureAwait(false);

        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            var result = normalizedType switch
            {
                "image" => await CustomApi.SendImageAsync(
                    credentials.AppId, conversation.OpenId, mediaId, 120000, null),
                "voice" => await CustomApi.SendVoiceAsync(
                    credentials.AppId, conversation.OpenId, mediaId, 120000, null),
                "video" => await CustomApi.SendVideoAsync(
                    credentials.AppId,
                    conversation.OpenId,
                    mediaId,
                    title ?? string.Empty,
                    description ?? string.Empty,
                    120000,
                    null,
                    thumbMediaId),
                "mpnews" => await CustomApi.SendMpNewsAsync(
                    credentials.AppId, conversation.OpenId, mediaId, 120000, null),
                _ => throw new InvalidOperationException($"不支持的客服消息类型：{normalizedType}")
            };
            if (result.errcode != 0)
            {
                throw new InvalidOperationException(result.errmsg);
            }

            message.MarkSent(null);
            conversation.RecordMessage(title ?? mediaId, fromUser: false);
            await _messages.SaveObjectAsync(message).ConfigureAwait(false);
            await _conversations.SaveObjectAsync(conversation).ConfigureAwait(false);
            return message;
        }
        catch (Exception ex)
        {
            message.MarkFailed(ex.Message);
            await _messages.SaveObjectAsync(message).ConfigureAwait(false);
            throw;
        }
    }

    private async Task<WeixinCustomerServiceConversation> GetConversationAsync(int id)
    {
        var conversation = await _conversations.GetObjectAsync(item => item.Id == id)
            .ConfigureAwait(false);
        return conversation
            ?? throw new InvalidOperationException("客服会话不存在。");
    }

    private async Task<bool> IsAssignableAsync(int adminUserId)
    {
        if (adminUserId <= 0 || _assigneeDirectories.Count == 0)
        {
            return false;
        }

        foreach (var directory in _assigneeDirectories)
        {
            var assignees = await directory.GetAssignableAsync().ConfigureAwait(false);
            if (assignees.Any(item => item.Id == adminUserId))
            {
                return true;
            }
        }

        return false;
    }

    private static void EnsureAccount(MpAccount account)
    {
        if (account == null)
        {
            throw new InvalidOperationException("公众号配置不存在。");
        }
        if (!account.Enabled)
        {
            throw new InvalidOperationException("公众号已停用。");
        }
    }
}

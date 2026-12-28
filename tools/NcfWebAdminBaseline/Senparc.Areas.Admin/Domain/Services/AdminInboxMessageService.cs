/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: AdminInboxMessageService.cs
    File description: Personal inbox message service and publisher

    Created by: Senparc - 20261229

----------------------------------------------------------------*/

using Senparc.Areas.Admin.ACL.Repository;
using Senparc.Areas.Admin.Domain.Models.DatabaseModel;
using Senparc.Ncf.Service;
using Senparc.Ncf.Shared.Abstractions.UserMessages;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Areas.Admin.Domain.Services;

/// <summary>
/// Persists durable personal messages and exposes recipient-scoped read operations.
/// </summary>
public sealed class AdminInboxMessageService
    : BaseClientService<AdminInboxMessage>, IUserMessagePublisher
{
    public AdminInboxMessageService(
        IAdminInboxMessageRepository repository,
        IServiceProvider serviceProvider)
        : base(repository, serviceProvider)
    {
    }

    public async Task PublishAsync(
        UserMessageRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        var message = new AdminInboxMessage(
            request.TenantId,
            request.RecipientUserId,
            request.Category,
            request.Subject,
            request.Body,
            request.DetailUrl,
            request.SourceType,
            request.SourceId,
            request.Severity);
        await SaveObjectAsync(message).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<AdminInboxMessage>> GetForUserAsync(
        int recipientUserId,
        bool unreadOnly,
        int take = 100)
    {
        if (recipientUserId <= 0)
        {
            return Array.Empty<AdminInboxMessage>();
        }

        take = Math.Clamp(take, 1, 500);
        var messages = await GetFullListAsync(
                message => message.RecipientAdminUserId == recipientUserId
                    && (!unreadOnly || !message.IsRead),
                message => message.AddTime,
                Senparc.Ncf.Core.Enums.OrderingType.Descending)
            .ConfigureAwait(false);
        return messages?.Take(take).ToArray()
            ?? Array.Empty<AdminInboxMessage>();
    }

    public async Task<int> GetUnreadCountAsync(int recipientUserId)
    {
        var messages = await GetForUserAsync(recipientUserId, true, 500)
            .ConfigureAwait(false);
        return messages.Count;
    }

    public async Task<bool> MarkReadAsync(int messageId, int recipientUserId)
    {
        var message = await GetObjectAsync(item =>
                item.Id == messageId
                && item.RecipientAdminUserId == recipientUserId)
            .ConfigureAwait(false);
        if (message == null)
        {
            return false;
        }

        message.MarkRead();
        await SaveObjectAsync(message).ConfigureAwait(false);
        return true;
    }

    public async Task<int> MarkAllReadAsync(int recipientUserId)
    {
        var messages = await GetForUserAsync(recipientUserId, true, 500)
            .ConfigureAwait(false);
        foreach (var message in messages)
        {
            message.MarkRead();
            await SaveObjectAsync(message).ConfigureAwait(false);
        }

        return messages.Count;
    }
}

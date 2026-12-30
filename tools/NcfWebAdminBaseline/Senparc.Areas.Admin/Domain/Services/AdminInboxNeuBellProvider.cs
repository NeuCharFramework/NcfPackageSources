/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: AdminInboxNeuBellProvider.cs
    File description: NeuBell bridge for durable personal inbox messages

    Created by: Senparc - 20261229

----------------------------------------------------------------*/

using Microsoft.Extensions.DependencyInjection;
using Senparc.Ncf.Core.MultiTenant;
using Senparc.Ncf.Shared.Abstractions.NeuBell;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Areas.Admin.Domain.Services;

/// <summary>
/// Exposes unread durable inbox messages through NeuBell without making
/// NeuBell the system of record.
/// </summary>
public sealed class AdminInboxNeuBellProvider
    : INeuBellProvider,
      INeuBellConsumableProvider
{
    public const string ProviderIdValue = "admin-inbox";

    private readonly IServiceScopeFactory _scopeFactory;

    public AdminInboxNeuBellProvider(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public string ProviderId => ProviderIdValue;

    public string ModuleUid => new Senparc.Areas.Admin.Register().Uid;

    public async ValueTask<NeuBellSnapshot> GetSnapshotAsync(
        NeuBellRequestContext context,
        CancellationToken cancellationToken = default)
    {
        if (!int.TryParse(context.UserId, out var userId) || userId <= 0)
        {
            return CreateSnapshot(Array.Empty<NeuBellItem>());
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        ApplyTenantScope(scope.ServiceProvider, context.TenantId);
        var service = scope.ServiceProvider.GetRequiredService<AdminInboxMessageService>();
        var messages = await service.GetForUserAsync(userId, true, 100)
            .ConfigureAwait(false);
        return CreateSnapshot(messages.Select(message => new NeuBellItem(
            message.Id.ToString(),
            message.Subject,
            message.Body,
            1,
            message.Severity,
            message.DetailUrl ?? $"/Admin/Inbox/Index?id={message.Id}",
            new DateTimeOffset(message.LastUpdateTime))).ToArray());
    }

    public async ValueTask<int> ConsumeItemAsync(
        NeuBellRequestContext context,
        string itemId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!int.TryParse(context.UserId, out var userId)
            || userId <= 0
            || !int.TryParse(itemId, out var messageId)
            || messageId <= 0)
        {
            return 0;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        ApplyTenantScope(scope.ServiceProvider, context.TenantId);
        var service = scope.ServiceProvider.GetRequiredService<AdminInboxMessageService>();
        return await service.MarkReadAsync(messageId, userId).ConfigureAwait(false)
            ? 1
            : 0;
    }

    public async ValueTask<int> ConsumeAllAsync(
        NeuBellRequestContext context,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!int.TryParse(context.UserId, out var userId) || userId <= 0)
        {
            return 0;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        ApplyTenantScope(scope.ServiceProvider, context.TenantId);
        var service = scope.ServiceProvider.GetRequiredService<AdminInboxMessageService>();
        return await service.MarkAllReadAsync(userId).ConfigureAwait(false);
    }

    private static void ApplyTenantScope(
        IServiceProvider serviceProvider,
        string tenantIdValue)
    {
        if (!int.TryParse(tenantIdValue, out var tenantId) || tenantId <= 0)
        {
            return;
        }

        var tenant = serviceProvider.GetRequiredService<RequestTenantInfo>();
        tenant.Id = tenantId;
        tenant.TryMatch(true);
    }

    private NeuBellSnapshot CreateSnapshot(IReadOnlyList<NeuBellItem> items) =>
        new(
            ProviderId,
            ModuleUid,
            "个人站内信",
            "fa fa-envelope",
            true,
            items);
}

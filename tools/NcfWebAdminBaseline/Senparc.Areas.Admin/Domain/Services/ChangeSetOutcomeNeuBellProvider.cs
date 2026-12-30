/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: ChangeSetOutcomeNeuBellProvider.cs
    File description: Owner-targeted ChangeSet approval outcome notifications

    Created by: Senparc - 20261229

----------------------------------------------------------------*/

using Senparc.Ncf.Shared.Abstractions.Looping;
using Senparc.Ncf.Shared.Abstractions.NeuBell;
using Senparc.Xncf.SystemManager.Domain.DatabaseModel;
using Senparc.Xncf.SystemManager.Domain.Services;
using Microsoft.Extensions.DependencyInjection;
using Senparc.Ncf.Core.MultiTenant;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Areas.Admin.Domain.Services;

/// <summary>
/// Shows approval/rejection outcomes to the original ChangeSet owner and
/// provides a one-click path back to the related operation page.
/// </summary>
public sealed class ChangeSetOutcomeNeuBellProvider :
    INeuBellProvider,
    INeuBellConsumableProvider
{
    public const string ProviderIdValue = "system-manager-changeset-outcomes";

    private readonly IServiceScopeFactory _scopeFactory;

    public ChangeSetOutcomeNeuBellProvider(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public string ProviderId => ProviderIdValue;

    public string ModuleUid => new Senparc.Xncf.SystemManager.Register().Uid;

    public async ValueTask<NeuBellSnapshot> GetSnapshotAsync(
        NeuBellRequestContext context,
        CancellationToken cancellationToken = default)
    {
        if (!int.TryParse(context.UserId, out var ownerId) || ownerId <= 0)
        {
            return CreateSnapshot(Array.Empty<NeuBellItem>());
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        ApplyTenantScope(scope.ServiceProvider, context.TenantId);
        var service = scope.ServiceProvider.GetRequiredService<LoopingChangeSetService>();
        var outcomes = await service.GetOwnerNotificationListAsync(ownerId)
            .ConfigureAwait(false);
        return CreateSnapshot(outcomes.Select(ToItem).ToArray());
    }

    public async ValueTask<int> ConsumeItemAsync(
        NeuBellRequestContext context,
        string itemId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!Guid.TryParse(itemId, out var changeSetId) ||
            !int.TryParse(context.UserId, out var ownerId) ||
            ownerId <= 0)
        {
            return 0;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        ApplyTenantScope(scope.ServiceProvider, context.TenantId);
        var service = scope.ServiceProvider.GetRequiredService<LoopingChangeSetService>();
        return await service.ConsumeOwnerNotificationAsync(changeSetId, ownerId)
            .ConfigureAwait(false)
            ? 1
            : 0;
    }

    public async ValueTask<int> ConsumeAllAsync(
        NeuBellRequestContext context,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!int.TryParse(context.UserId, out var ownerId) || ownerId <= 0)
        {
            return 0;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        ApplyTenantScope(scope.ServiceProvider, context.TenantId);
        var service = scope.ServiceProvider.GetRequiredService<LoopingChangeSetService>();
        var outcomes = await service.GetOwnerNotificationListAsync(ownerId)
            .ConfigureAwait(false);
        var consumed = 0;
        foreach (var outcome in outcomes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await service.ConsumeOwnerNotificationAsync(
                    Guid.Parse(outcome.ChangeSetId),
                    ownerId)
                .ConfigureAwait(false))
            {
                consumed++;
            }
        }
        return consumed;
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

    private static NeuBellItem ToItem(LoopingChangeSet changeSet)
    {
        var approved = changeSet.Status == ChangeSetStatus.Approved;
        var statusText = approved ? "已审批通过" : "审批被拒绝";
        var summary = approved
            ? $"你的 ChangeSet 已由其他管理员审批通过，请继续执行发布或后续操作。目标：{changeSet.TargetId}"
            : $"你的 ChangeSet 未通过审批，请查看审批记录并修改后重新提交。目标：{changeSet.TargetId}";
        return new NeuBellItem(
            changeSet.ChangeSetId,
            $"{statusText}：{changeSet.TargetType}",
            summary,
            1,
            approved ? "success" : "danger",
            BuildDetailUrl(changeSet),
            new DateTimeOffset(changeSet.OwnerNotificationAt ?? changeSet.LastUpdateTime));
    }

    private static string BuildDetailUrl(LoopingChangeSet changeSet)
    {
        if (changeSet.TargetType == ChangeSetTargetType.PivotPage)
        {
            var separator = changeSet.TargetId.IndexOf(':');
            if (separator > 0 && separator < changeSet.TargetId.Length - 1)
            {
                var moduleUid = changeSet.TargetId[..separator];
                return NeuCharPivotVirtualPageService.BuildEditorUrl(
                    moduleUid,
                    changeSet.TargetId);
            }
        }

        return $"/Admin/Looping/Review?changeSetId={Uri.EscapeDataString(changeSet.ChangeSetId)}";
    }

    private NeuBellSnapshot CreateSnapshot(IReadOnlyList<NeuBellItem> items) =>
        new(
            ProviderId,
            ModuleUid,
            "ChangeSet 结果",
            "fa fa-check-circle",
            true,
            items);
}

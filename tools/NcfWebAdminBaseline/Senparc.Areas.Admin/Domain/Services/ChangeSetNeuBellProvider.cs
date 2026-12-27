/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: ChangeSetNeuBellProvider.cs
    File description: Senparc.Areas.Admin.Domain.Services related implementation

    Created by: Senparc - 20261224

    Modified by: Senparc - 20261227
    Change description: v1.2.1-preview.9 Expand administration workflows and shared admin capabilities.

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Senparc.Ncf.Core.MultiTenant;
using Senparc.Ncf.Shared.Abstractions.Looping;
using Senparc.Ncf.Shared.Abstractions.NeuBell;
using Senparc.Ncf.Shared.Abstractions.Security;
using Senparc.Xncf.SystemManager.Domain.DatabaseModel;
using Senparc.Xncf.SystemManager.Domain.Services;

namespace Senparc.Areas.Admin.Domain.Services;

/// <summary>
/// Exposes actionable pending ChangeSet approvals through the shared NeuBell surface.
/// </summary>
public sealed class ChangeSetNeuBellProvider : INeuBellProvider
{
    public const string ProviderIdValue = "system-manager-changesets";

    private readonly IServiceScopeFactory _scopeFactory;

    public ChangeSetNeuBellProvider(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public string ProviderId => ProviderIdValue;

    public string ModuleUid => new Senparc.Xncf.SystemManager.Register().Uid;

    public async ValueTask<NeuBellSnapshot> GetSnapshotAsync(
        NeuBellRequestContext context,
        CancellationToken cancellationToken = default)
    {
        if (!int.TryParse(context.UserId, out var userId) || userId <= 0)
        {
            return CreateSnapshot(Array.Empty<NeuBellItem>());
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        var tenant = scope.ServiceProvider.GetRequiredService<RequestTenantInfo>();
        if (int.TryParse(context.TenantId, out var tenantId) && tenantId > 0)
        {
            tenant.Id = tenantId;
            tenant.TryMatch(true);
        }

        var service = scope.ServiceProvider.GetRequiredService<LoopingChangeSetService>();
        var pending = await service.GetPendingApprovalListAsync().ConfigureAwait(false);
        var items = pending
            .Where(item => item.RiskClass < CapabilityRiskClass.R2 || item.OwnerId != userId)
            .Select(CreateItem)
            .ToArray();
        return CreateSnapshot(items);
    }

    private static NeuBellItem CreateItem(LoopingChangeSet changeSet)
    {
        var target = $"{changeSet.TargetType} {changeSet.TargetId}";
        var summary = $"{changeSet.Intent} · {changeSet.RiskClass} · 提交人 {changeSet.OwnerId}";
        return new NeuBellItem(
            changeSet.ChangeSetId,
            $"待审核：{target}",
            Limit(summary, 4_000),
            1,
            changeSet.RiskClass >= CapabilityRiskClass.R3 ? "danger" : "warning",
            $"/Admin/Looping/Review?changeSetId={Uri.EscapeDataString(changeSet.ChangeSetId)}",
            new DateTimeOffset(changeSet.CreatedAt));
    }

    private NeuBellSnapshot CreateSnapshot(IReadOnlyList<NeuBellItem> items) =>
        new(
            ProviderId,
            ModuleUid,
            "ChangeSet",
            "fa fa-code-branch",
            true,
            items);

    private static string Limit(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];
}

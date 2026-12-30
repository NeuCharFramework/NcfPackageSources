/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: LoopingChangeSetService.cs
    File description: Looping ChangeSet persistence service

    Created by: Senparc - 20261201

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261227
    Change description: v1.1.0-preview.4 Extend Senparc.Xncf.SystemManager capabilities and integration behavior.

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Senparc.Ncf.Service;
using Senparc.Ncf.Shared.Abstractions.Looping;
using Senparc.Ncf.Shared.Abstractions.UserMessages;
using Senparc.Xncf.SystemManager.ACL.Repository;
using Senparc.Xncf.SystemManager.Domain.DatabaseModel;

namespace Senparc.Xncf.SystemManager.Domain.Services;

/// <summary>
/// Provides tenant-filtered persistence operations for Looping ChangeSets.
/// </summary>
public sealed class LoopingChangeSetService : ServiceBase<LoopingChangeSet>
{
    private const string OwnerOutcomeNeuBellProviderId =
        "system-manager-changeset-outcomes";
    private readonly LoopingChangeSetEvidenceService _evidence;
    private readonly IReadOnlyList<IChangeSetTargetHandler> _targetHandlers;
    private readonly IReadOnlyList<IChangeSetTargetPromoter> _promoters;
    private readonly Senparc.Ncf.Shared.Abstractions.NeuBell.INeuBellPublisher? _neuBellPublisher;
    private readonly IUserMessagePublisher? _userMessagePublisher;
    private readonly ILogger<LoopingChangeSetService>? _logger;

    public LoopingChangeSetService(
        ILoopingChangeSetRepository repository,
        LoopingChangeSetEvidenceService evidence,
        IEnumerable<IChangeSetTargetHandler> targetHandlers,
        IEnumerable<IChangeSetTargetPromoter> promoters,
        IServiceProvider serviceProvider)
        : base(repository, serviceProvider)
    {
        _evidence = evidence;
        _targetHandlers = targetHandlers?.ToList() ?? new List<IChangeSetTargetHandler>();
        _promoters = promoters?.ToList() ?? new List<IChangeSetTargetPromoter>();
        _neuBellPublisher = serviceProvider.GetService<
            Senparc.Ncf.Shared.Abstractions.NeuBell.INeuBellPublisher>();
        _userMessagePublisher = serviceProvider.GetService<IUserMessagePublisher>();
        _logger = serviceProvider.GetService<ILogger<LoopingChangeSetService>>();
    }

    /// <summary>Creates and persists a trusted draft descriptor.</summary>
    public async Task<LoopingChangeSet> CreateDraftAsync(ChangeSetDescriptor descriptor)
    {
        var entity = new LoopingChangeSet(descriptor);
        await SaveObjectAsync(entity).ConfigureAwait(false);
        return entity;
    }

    /// <summary>
    /// Loads one ChangeSet within the current tenant and owner scope.
    /// </summary>
    public Task<LoopingChangeSet> GetOwnedAsync(Guid changeSetId, int ownerId) =>
        GetObjectAsync(item => item.ChangeSetId == changeSetId.ToString("D")
            && item.OwnerId == ownerId);

    /// <summary>Lists unconsumed approval outcomes for one ChangeSet owner.</summary>
    public async Task<IReadOnlyList<LoopingChangeSet>> GetOwnerNotificationListAsync(
        int ownerId)
    {
        var items = await GetFullListAsync(
                item => item.OwnerId == ownerId &&
                        item.OwnerNotificationAt.HasValue &&
                        !item.OwnerNotificationConsumed &&
                        (item.Status == ChangeSetStatus.Approved ||
                         item.Status == ChangeSetStatus.Rejected),
                item => item.OwnerNotificationAt,
                Senparc.Ncf.Core.Enums.OrderingType.Descending)
            .ConfigureAwait(false);
        return items?.ToList() ?? new List<LoopingChangeSet>();
    }

    /// <summary>Consumes one owner outcome notification after authorization.</summary>
    public async Task<bool> ConsumeOwnerNotificationAsync(
        Guid changeSetId,
        int ownerId)
    {
        var changeSet = await GetOwnedAsync(changeSetId, ownerId)
            .ConfigureAwait(false);
        if (changeSet?.OwnerNotificationAt == null ||
            changeSet.OwnerNotificationConsumed)
        {
            return false;
        }

        changeSet.ConsumeOwnerNotification();
        await SaveObjectAsync(changeSet).ConfigureAwait(false);
        return true;
    }

    /// <summary>
    /// Loads a ChangeSet in the current tenant for approval. Approval itself
    /// enforces that higher-risk changes cannot be approved by the owner.
    /// </summary>
    public Task<LoopingChangeSet> GetForApprovalAsync(Guid changeSetId) =>
        GetObjectAsync(item => item.ChangeSetId == changeSetId.ToString("D"));

    /// <summary>Lists awaiting approvals in the current tenant without exposing secrets.</summary>
    public async Task<IReadOnlyList<LoopingChangeSet>> GetPendingApprovalListAsync()
    {
        var items = await GetFullListAsync(
                item => item.Status == ChangeSetStatus.AwaitingApproval,
                item => item.CreatedAt,
                Senparc.Ncf.Core.Enums.OrderingType.Descending)
            .ConfigureAwait(false);
        return items?.ToList() ?? new List<LoopingChangeSet>();
    }

    /// <summary>Applies a guarded lifecycle transition and persists it.</summary>
    public async Task TransitionAsync(LoopingChangeSet changeSet, ChangeSetStatus status)
    {
        ArgumentNullException.ThrowIfNull(changeSet);
        if (status == ChangeSetStatus.ReadyToPromote)
        {
            var targetHandler = FindTargetHandler(changeSet.TargetType);
            if (targetHandler != null)
            {
                if (string.IsNullOrWhiteSpace(changeSet.BaseRevision))
                {
                    throw new ChangeSetTargetConflictException(
                        "A base revision is required before promotion.");
                }

                var current = await targetHandler.GetCurrentAsync(
                    changeSet.TenantId,
                    changeSet.OwnerId,
                    changeSet.TargetId).ConfigureAwait(false);
                if (current == null
                    || !string.Equals(
                        current.CurrentRevision,
                        changeSet.BaseRevision,
                        StringComparison.Ordinal))
                {
                    throw new ChangeSetTargetConflictException(
                        "The ChangeSet base revision is stale.");
                }
            }

            var evidence = await _evidence
                .GetForChangeSetAsync(changeSet.ChangeSetId)
                .ConfigureAwait(false);
            if (!LoopingChangeSetEvidenceService.HasPassedValidation(evidence))
            {
                throw new InvalidOperationException(
                    "A passing validation evidence record is required before promotion.");
            }
        }
        changeSet.SetStatus(status);
        await SaveObjectAsync(changeSet).ConfigureAwait(false);
        await PublishChangeAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// Approves an awaiting ChangeSet using the server-derived approver id.
    /// </summary>
    public async Task ApproveAsync(LoopingChangeSet changeSet, int approverId)
    {
        ArgumentNullException.ThrowIfNull(changeSet);
        changeSet.Approve(approverId);
        await SaveObjectAsync(changeSet).ConfigureAwait(false);
        await PublishChangeAsync().ConfigureAwait(false);
        await PublishOwnerMessageAsync(changeSet).ConfigureAwait(false);
        if (_neuBellPublisher != null)
        {
            await _neuBellPublisher.NotifyChangedAsync(
                    OwnerOutcomeNeuBellProviderId)
                .ConfigureAwait(false);
            await _neuBellPublisher.NotifyChangedAsync("admin-inbox")
                .ConfigureAwait(false);
        }
    }

    /// <summary>Rejects an awaiting ChangeSet and persists the decision.</summary>
    public async Task RejectAsync(LoopingChangeSet changeSet, int approverId, string reason)
    {
        ArgumentNullException.ThrowIfNull(changeSet);
        changeSet.Reject(approverId, reason);
        await SaveObjectAsync(changeSet).ConfigureAwait(false);
        await PublishChangeAsync().ConfigureAwait(false);
        await PublishOwnerMessageAsync(changeSet).ConfigureAwait(false);
        if (_neuBellPublisher != null)
        {
            await _neuBellPublisher.NotifyChangedAsync(
                    OwnerOutcomeNeuBellProviderId)
                .ConfigureAwait(false);
            await _neuBellPublisher.NotifyChangedAsync("admin-inbox")
                .ConfigureAwait(false);
        }
    }

    /// <summary>Rolls back a promoted ChangeSet and records its rollback reference.</summary>
    public async Task RollbackAsync(LoopingChangeSet changeSet, string rollbackRef)
    {
        ArgumentNullException.ThrowIfNull(changeSet);
        var targetHandler = FindTargetHandler(changeSet.TargetType)
            ?? throw new InvalidOperationException(
                "No target handler is registered for this ChangeSet type.");
        var result = await targetHandler.RollbackAsync(
            changeSet.TenantId,
            changeSet.OwnerId,
            changeSet.TargetId,
            rollbackRef).ConfigureAwait(false);
        if (!result.Success)
        {
            throw new InvalidOperationException(
                result.ErrorMessage ?? "The target rollback operation failed.");
        }
        changeSet.Rollback(rollbackRef);
        await SaveObjectAsync(changeSet).ConfigureAwait(false);
    }

    /// <summary>
    /// Promotes a ChangeSet through a target-specific handler only after the
    /// generic validation-evidence gate has accepted the ReadyToPromote state.
    /// </summary>
    public async Task PromoteAsync(LoopingChangeSet changeSet)
    {
        ArgumentNullException.ThrowIfNull(changeSet);
        if (changeSet.Status != ChangeSetStatus.ReadyToPromote)
        {
            throw new InvalidOperationException(
                $"ChangeSet cannot be promoted from {changeSet.Status}.");
        }

        var promoter = _promoters
            .FirstOrDefault(handler => handler.TargetType == changeSet.TargetType);
        if (promoter == null)
        {
            throw new InvalidOperationException(
                "No target promoter is registered for this ChangeSet type.");
        }

        var result = await promoter.PromoteAsync(
                changeSet.TenantId,
                changeSet.OwnerId,
                changeSet.TargetId,
                changeSet.ProposedRevision ?? string.Empty,
                changeSet.ChangeSetId)
            .ConfigureAwait(false);
        if (!result.Success)
        {
            throw new InvalidOperationException(
                result.ErrorMessage ?? "The target promotion operation failed.");
        }

        changeSet.SetStatus(ChangeSetStatus.Promoted);
        await SaveObjectAsync(changeSet).ConfigureAwait(false);
        await PublishChangeAsync().ConfigureAwait(false);
    }

    private Task PublishChangeAsync() =>
        _neuBellPublisher?.NotifyChangedAsync("system-manager-changesets").AsTask()
        ?? Task.CompletedTask;

    private async Task PublishOwnerMessageAsync(LoopingChangeSet changeSet)
    {
        if (_userMessagePublisher == null || changeSet.OwnerId <= 0)
        {
            return;
        }

        var approved = changeSet.Status == ChangeSetStatus.Approved;
        var target = $"{changeSet.TargetType} {changeSet.TargetId}";
        try
        {
            await _userMessagePublisher.PublishAsync(
                    new UserMessageRequest(
                        changeSet.TenantId,
                        changeSet.OwnerId,
                        "changeset-outcome",
                        approved ? "ChangeSet 审批已通过" : "ChangeSet 审批未通过",
                        approved
                            ? $"你的 ChangeSet 已审批通过，可以继续发布或执行后续操作。目标：{target}"
                            : $"你的 ChangeSet 未通过审批，请查看审批记录、修改草稿后重新提交。目标：{target}",
                        BuildOwnerMessageUrl(changeSet),
                        "ChangeSet",
                        changeSet.ChangeSetId,
                        approved ? "success" : "danger"))
                .ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            _logger?.LogError(
                exception,
                "Unable to persist the owner message for ChangeSet {ChangeSetId}.",
                changeSet.ChangeSetId);
        }
    }

    private static string BuildOwnerMessageUrl(LoopingChangeSet changeSet)
    {
        if (changeSet.TargetType == ChangeSetTargetType.PivotPage)
        {
            var separator = changeSet.TargetId.IndexOf(':');
            if (separator > 0 && separator < changeSet.TargetId.Length - 1)
            {
                return "/Admin/NeuCharPivot/Editor?moduleUid="
                    + Uri.EscapeDataString(changeSet.TargetId[..separator])
                    + "&pageKey="
                    + Uri.EscapeDataString(changeSet.TargetId);
            }
        }

        return "/Admin/Looping/Review?changeSetId="
            + Uri.EscapeDataString(changeSet.ChangeSetId);
    }

    private IChangeSetTargetHandler? FindTargetHandler(ChangeSetTargetType targetType) =>
        _targetHandlers.FirstOrDefault(handler => handler.TargetType == targetType);
}

public sealed class ChangeSetTargetConflictException : InvalidOperationException
{
    public ChangeSetTargetConflictException(string message) : base(message) { }
}

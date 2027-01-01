/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: ChangeSetContracts.cs
    File description: Shared Proposal and ChangeSet contracts

    Created by: Senparc - 20261201

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261227
    Change description: v1.1.0-preview.4 Extend Senparc.Ncf.Shared.Abstractions capabilities and integration behavior.

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Linq;
using Senparc.Ncf.Shared.Abstractions.Security;

namespace Senparc.Ncf.Shared.Abstractions.Looping;

/// <summary>Identifies the artifact targeted by a proposed change.</summary>
public enum ChangeSetTargetType
{
    Source,
    Prompt,
    Skill,
    Agent,
    Workflow,
    WorkflowCreation,
    Function,
    PivotPage,
    Template
}

/// <summary>Describes the lifecycle state of a proposed change.</summary>
public enum ChangeSetStatus
{
    Draft,
    Planned,
    AwaitingApproval,
    Approved,
    Applying,
    Validating,
    ReadyToPromote,
    Promoted,
    Rejected,
    Conflicted,
    ValidationFailed,
    Expired,
    Cancelled,
    PromoteFailed,
    RolledBack
}

/// <summary>Describes approval state independently from publication state.</summary>
public enum ChangeSetApprovalState
{
    NotRequired,
    Pending,
    Approved,
    Rejected
}

/// <summary>Describes publication state independently from proposal state.</summary>
public enum ChangeSetPublishState
{
    NotReady,
    Ready,
    Promoted,
    Failed,
    RolledBack
}

/// <summary>Provides the minimum risk required for each ChangeSet target type.</summary>
public static class ChangeSetRiskPolicy
{
    public static CapabilityRiskClass GetMinimumRisk(ChangeSetTargetType targetType) =>
        targetType switch
        {
            ChangeSetTargetType.Source or ChangeSetTargetType.Template
                => CapabilityRiskClass.R3,
            ChangeSetTargetType.PivotPage or ChangeSetTargetType.Workflow
                or ChangeSetTargetType.WorkflowCreation or ChangeSetTargetType.Agent
                => CapabilityRiskClass.R2,
            _ => CapabilityRiskClass.R1
        };

    public static CapabilityRiskClass Normalize(
        ChangeSetTargetType targetType,
        CapabilityRiskClass requestedRisk) =>
        requestedRisk < GetMinimumRisk(targetType)
            ? GetMinimumRisk(targetType)
            : requestedRisk;
}

/// <summary>
/// Describes one auditable Proposal/ChangeSet without binding it to a database module.
/// </summary>
public sealed record ChangeSetDescriptor
{
    private ChangeSetDescriptor(
        Guid changeSetId,
        int tenantId,
        int ownerId,
        string? actorId,
        ChangeSetTargetType targetType,
        string targetId,
        string? baseRevision,
        string? proposedRevision,
        string intent,
        CapabilityRiskClass riskClass,
        IReadOnlyList<string> filesOrObjects,
        string? diffSummary,
        string? secretHandling,
        string? validationPlan,
        ChangeSetStatus status,
        ChangeSetApprovalState approvalState,
        ChangeSetPublishState publishState,
        string? parentChangeSetId,
        string? rollbackRef,
        DateTimeOffset createdAt,
        DateTimeOffset? expiresAt)
    {
        ChangeSetId = changeSetId;
        TenantId = tenantId;
        OwnerId = ownerId;
        ActorId = actorId;
        TargetType = targetType;
        TargetId = targetId;
        BaseRevision = baseRevision;
        ProposedRevision = proposedRevision;
        Intent = intent;
        RiskClass = riskClass;
        FilesOrObjects = filesOrObjects;
        DiffSummary = diffSummary;
        SecretHandling = secretHandling;
        ValidationPlan = validationPlan;
        Status = status;
        ApprovalState = approvalState;
        PublishState = publishState;
        ParentChangeSetId = parentChangeSetId;
        RollbackRef = rollbackRef;
        CreatedAt = createdAt;
        ExpiresAt = expiresAt;
    }

    public Guid ChangeSetId { get; }
    public int TenantId { get; }
    public int OwnerId { get; }
    public string? ActorId { get; }
    public ChangeSetTargetType TargetType { get; }
    public string TargetId { get; }
    public string? BaseRevision { get; }
    public string? ProposedRevision { get; }
    public string Intent { get; }
    public CapabilityRiskClass RiskClass { get; }
    public IReadOnlyList<string> FilesOrObjects { get; }
    public string? DiffSummary { get; }
    public string? SecretHandling { get; }
    public string? ValidationPlan { get; }
    public ChangeSetStatus Status { get; }
    public ChangeSetApprovalState ApprovalState { get; }
    public ChangeSetPublishState PublishState { get; }
    public string? ParentChangeSetId { get; }
    public string? RollbackRef { get; }
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset? ExpiresAt { get; }

    /// <summary>
    /// Creates a normalized draft ChangeSet descriptor from trusted server values.
    /// </summary>
    public static ChangeSetDescriptor CreateDraft(
        int tenantId,
        int ownerId,
        string? actorId,
        ChangeSetTargetType targetType,
        string targetId,
        string intent,
        CapabilityRiskClass riskClass,
        IEnumerable<string>? filesOrObjects = null,
        string? baseRevision = null,
        string? proposedRevision = null,
        string? diffSummary = null,
        string? secretHandling = null,
        string? validationPlan = null,
        string? parentChangeSetId = null,
        DateTimeOffset? expiresAt = null)
    {
        if (string.IsNullOrWhiteSpace(targetId))
        {
            throw new ArgumentException("A ChangeSet target is required.", nameof(targetId));
        }
        if (string.IsNullOrWhiteSpace(intent))
        {
            throw new ArgumentException("A ChangeSet intent is required.", nameof(intent));
        }

        var targets = new List<string>();
        foreach (var value in filesOrObjects ?? Array.Empty<string>())
        {
            if (!string.IsNullOrWhiteSpace(value)
                && !targets.Any(item => string.Equals(item, value.Trim(), StringComparison.Ordinal)))
            {
                targets.Add(value.Trim());
            }
        }

        return new ChangeSetDescriptor(
            Guid.NewGuid(),
            tenantId,
            ownerId,
            Normalize(actorId),
            targetType,
            targetId.Trim(),
            Normalize(baseRevision),
            Normalize(proposedRevision),
            intent.Trim(),
            ChangeSetRiskPolicy.Normalize(targetType, riskClass),
            targets,
            Normalize(diffSummary),
            Normalize(secretHandling),
            Normalize(validationPlan),
            ChangeSetStatus.Draft,
            ChangeSetApprovalState.Pending,
            ChangeSetPublishState.NotReady,
            Normalize(parentChangeSetId),
            null,
            DateTimeOffset.UtcNow,
            expiresAt);
    }

    public ChangeSetDescriptor WithStatus(ChangeSetStatus status)
    {
        if (!ChangeSetLifecycle.CanTransition(Status, status))
        {
            throw new InvalidOperationException(
                $"ChangeSet cannot transition from {Status} to {status}.");
        }

        return new ChangeSetDescriptor(
            ChangeSetId,
            TenantId,
            OwnerId,
            ActorId,
            TargetType,
            TargetId,
            BaseRevision,
            ProposedRevision,
            Intent,
            RiskClass,
            FilesOrObjects,
            DiffSummary,
            SecretHandling,
            ValidationPlan,
            status,
            ApprovalState,
            PublishState,
            ParentChangeSetId,
            RollbackRef,
            CreatedAt,
            ExpiresAt);
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

/// <summary>Guards legal ChangeSet lifecycle transitions.</summary>
public static class ChangeSetLifecycle
{
    public static bool CanTransition(ChangeSetStatus from, ChangeSetStatus to) =>
        from == to
        || (from, to) switch
        {
            (ChangeSetStatus.Draft, ChangeSetStatus.Planned) => true,
            (ChangeSetStatus.Planned, ChangeSetStatus.AwaitingApproval) => true,
            (ChangeSetStatus.AwaitingApproval, ChangeSetStatus.Approved) => true,
            (ChangeSetStatus.AwaitingApproval, ChangeSetStatus.Rejected) => true,
            (ChangeSetStatus.Approved, ChangeSetStatus.Applying) => true,
            (ChangeSetStatus.Applying, ChangeSetStatus.Validating) => true,
            (ChangeSetStatus.Validating, ChangeSetStatus.ReadyToPromote) => true,
            (ChangeSetStatus.Validating, ChangeSetStatus.ValidationFailed) => true,
            (ChangeSetStatus.ReadyToPromote, ChangeSetStatus.Promoted) => true,
            (ChangeSetStatus.ReadyToPromote, ChangeSetStatus.PromoteFailed) => true,
            (ChangeSetStatus.Promoted, ChangeSetStatus.RolledBack) => true,
            (_, ChangeSetStatus.Expired) => true,
            (_, ChangeSetStatus.Cancelled) => true,
            _ => false
        };
}

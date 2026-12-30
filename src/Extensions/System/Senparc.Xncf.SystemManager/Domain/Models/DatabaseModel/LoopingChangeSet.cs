/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: LoopingChangeSet.cs
    File description: Persistent Looping Engineering ChangeSet

    Created by: Senparc - 20261201

    Modified by: Senparc - 20261227
    Change description: v1.1.0-preview.4 Extend Senparc.Xncf.SystemManager capabilities and integration behavior.

----------------------------------------------------------------*/

using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Shared.Abstractions.Looping;
using Senparc.Ncf.Shared.Abstractions.Security;

namespace Senparc.Xncf.SystemManager.Domain.DatabaseModel;

/// <summary>
/// Persists one tenant-scoped Proposal/ChangeSet for later approval, validation,
/// promotion, and rollback processing.
/// </summary>
[Table(Register.DATABASE_PREFIX + nameof(LoopingChangeSet))]
public sealed class LoopingChangeSet : EntityBase<int>
{
    [Required, MaxLength(64)]
    public string ChangeSetId { get; private set; } = string.Empty;

    [Required]
    public int OwnerId { get; private set; }

    [MaxLength(150)]
    public string? ActorId { get; private set; }

    [Required]
    public ChangeSetTargetType TargetType { get; private set; }

    [Required, MaxLength(200)]
    public string TargetId { get; private set; } = string.Empty;

    [MaxLength(200)]
    public string? BaseRevision { get; private set; }

    [MaxLength(200)]
    public string? ProposedRevision { get; private set; }

    [Required, MaxLength(2000)]
    public string Intent { get; private set; } = string.Empty;

    [Required]
    public CapabilityRiskClass RiskClass { get; private set; }

    [MaxLength(4000)]
    public string FilesOrObjectsJson { get; private set; } = "[]";

    public string? DiffSummary { get; private set; }
    public string? SecretHandling { get; private set; }
    public string? ValidationPlan { get; private set; }

    [Required]
    public ChangeSetStatus Status { get; private set; }

    [Required]
    public ChangeSetApprovalState ApprovalState { get; private set; }

    [Required]
    public ChangeSetPublishState PublishState { get; private set; }

    [MaxLength(64)]
    public string? ParentChangeSetId { get; private set; }

    [MaxLength(200)]
    public string? RollbackRef { get; private set; }

    [MaxLength(150)]
    public string? ApprovedBy { get; private set; }

    public DateTime? ApprovedAt { get; private set; }

    [Required]
    public DateTime CreatedAt { get; private set; }

    public DateTime? ExpiresAt { get; private set; }

    /// <summary>Gets whether the owner has consumed the outcome notification.</summary>
    public bool OwnerNotificationConsumed { get; private set; }

    /// <summary>Gets the outcome notification kind shown to the owner.</summary>
    [MaxLength(30)]
    public string? OwnerNotificationKind { get; private set; }

    /// <summary>Gets when the owner outcome notification was created.</summary>
    public DateTime? OwnerNotificationAt { get; private set; }

    /// <summary>Reserved for EF Core materialization.</summary>
    private LoopingChangeSet() { }

    /// <summary>Creates a persisted draft from a shared ChangeSet descriptor.</summary>
    public LoopingChangeSet(ChangeSetDescriptor descriptor)
    {
        ArgumentNullException.ThrowIfNull(descriptor);

        ChangeSetId = descriptor.ChangeSetId.ToString("D");
        TenantId = descriptor.TenantId;
        OwnerId = descriptor.OwnerId;
        ActorId = descriptor.ActorId;
        TargetType = descriptor.TargetType;
        TargetId = descriptor.TargetId;
        BaseRevision = descriptor.BaseRevision;
        ProposedRevision = descriptor.ProposedRevision;
        Intent = descriptor.Intent;
        RiskClass = descriptor.RiskClass;
        FilesOrObjectsJson = System.Text.Json.JsonSerializer.Serialize(descriptor.FilesOrObjects);
        DiffSummary = descriptor.DiffSummary;
        SecretHandling = descriptor.SecretHandling;
        ValidationPlan = descriptor.ValidationPlan;
        Status = descriptor.Status;
        ApprovalState = descriptor.ApprovalState;
        PublishState = descriptor.PublishState;
        ParentChangeSetId = descriptor.ParentChangeSetId;
        RollbackRef = descriptor.RollbackRef;
        CreatedAt = descriptor.CreatedAt.UtcDateTime;
        ExpiresAt = descriptor.ExpiresAt?.UtcDateTime;
        OwnerNotificationConsumed = true;
    }

    /// <summary>Applies a guarded lifecycle status transition.</summary>
    public void SetStatus(ChangeSetStatus status)
    {
        if (!ChangeSetLifecycle.CanTransition(Status, status))
        {
            throw new InvalidOperationException(
                $"ChangeSet cannot transition from {Status} to {status}.");
        }

        Status = status;
        ApprovalState = status switch
        {
            ChangeSetStatus.Approved => ChangeSetApprovalState.Approved,
            ChangeSetStatus.Rejected => ChangeSetApprovalState.Rejected,
            _ => ApprovalState
        };
        PublishState = status switch
        {
            ChangeSetStatus.ReadyToPromote => ChangeSetPublishState.Ready,
            ChangeSetStatus.Promoted => ChangeSetPublishState.Promoted,
            ChangeSetStatus.PromoteFailed => ChangeSetPublishState.Failed,
            ChangeSetStatus.RolledBack => ChangeSetPublishState.RolledBack,
            _ => PublishState
        };
        SetUpdateTime();
    }

    /// <summary>
    /// Approves an awaiting ChangeSet and records the approving administrator.
    /// Higher-risk changes cannot be self-approved by their owner.
    /// </summary>
    public void Approve(int approverId)
    {
        if (approverId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(approverId));
        }
        if (Status != ChangeSetStatus.AwaitingApproval)
        {
            throw new InvalidOperationException(
                $"ChangeSet cannot be approved from {Status}.");
        }
        if (RiskClass >= CapabilityRiskClass.R2 && approverId == OwnerId)
        {
            throw new InvalidOperationException(
                "Higher-risk ChangeSets require an approver different from the owner.");
        }

        ApprovedBy = approverId.ToString();
        ApprovedAt = DateTime.UtcNow;
        SetStatus(ChangeSetStatus.Approved);
        MarkOwnerNotification("approved");
    }

    /// <summary>
    /// Rejects an awaiting ChangeSet and requires a durable reason to be recorded
    /// by the application service as review evidence.
    /// </summary>
    public void Reject(int approverId, string reason)
    {
        if (approverId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(approverId));
        }
        if (Status != ChangeSetStatus.AwaitingApproval)
        {
            throw new InvalidOperationException(
                $"ChangeSet cannot be rejected from {Status}.");
        }
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("A rejection reason is required.", nameof(reason));
        }

        SetStatus(ChangeSetStatus.Rejected);
        MarkOwnerNotification("rejected");
    }

    /// <summary>Marks a promoted ChangeSet as rolled back with a durable rollback reference.</summary>
    public void Rollback(string rollbackRef)
    {
        if (Status != ChangeSetStatus.Promoted)
        {
            throw new InvalidOperationException(
                $"ChangeSet cannot be rolled back from {Status}.");
        }
        if (string.IsNullOrWhiteSpace(rollbackRef))
        {
            throw new ArgumentException("A rollback reference is required.", nameof(rollbackRef));
        }

        RollbackRef = rollbackRef.Trim();
        SetStatus(ChangeSetStatus.RolledBack);
    }

    /// <summary>Creates a one-time owner notification for an approval outcome.</summary>
    public void MarkOwnerNotification(string kind)
    {
        if (string.IsNullOrWhiteSpace(kind))
        {
            throw new ArgumentException("A notification kind is required.", nameof(kind));
        }

        OwnerNotificationKind = kind.Trim();
        OwnerNotificationAt = DateTime.UtcNow;
        OwnerNotificationConsumed = false;
        SetUpdateTime();
    }

    /// <summary>Marks the owner outcome notification as consumed.</summary>
    public void ConsumeOwnerNotification()
    {
        OwnerNotificationConsumed = true;
        SetUpdateTime();
    }
}

/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: LoopFeedback.cs
    File description: Bounded tenant-scoped Loop feedback persistence

    Created by: Senparc - 20261201

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Shared.Abstractions.Looping;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Senparc.Xncf.SystemManager.Domain.DatabaseModel;

/// <summary>Persists one bounded feedback signal for later candidate proposal generation.</summary>
[Table(Register.DATABASE_PREFIX + nameof(LoopFeedback))]
public sealed class LoopFeedback : EntityBase<int>
{
    [Required, MaxLength(64)]
    public string FeedbackId { get; private set; } = string.Empty;
    public int OwnerId { get; private set; }
    [Required, MaxLength(200)]
    public string TargetId { get; private set; } = string.Empty;
    public ChangeSetTargetType TargetType { get; private set; }
    [Required, MaxLength(120)]
    public string Category { get; private set; } = string.Empty;
    [Required, MaxLength(2000)]
    public string Summary { get; private set; } = string.Empty;
    public LoopFeedbackSource Source { get; private set; }
    public LoopFeedbackSeverity Severity { get; private set; }
    public LoopFeedbackDisposition Disposition { get; private set; }
    [MaxLength(64)]
    public string? ChangeSetId { get; private set; }
    [MaxLength(64)]
    public string? EvidenceId { get; private set; }
    [MaxLength(150)]
    public string? CorrelationId { get; private set; }
    public DateTime ObservedAt { get; private set; }

    private LoopFeedback() { }

    public LoopFeedback(LoopFeedbackRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        FeedbackId = record.FeedbackId.ToString("D");
        TenantId = record.TenantId;
        OwnerId = record.OwnerId;
        TargetId = record.TargetId;
        TargetType = record.TargetType;
        Category = record.Category;
        Summary = record.Summary;
        Source = record.Source;
        Severity = record.Severity;
        Disposition = record.Disposition;
        ChangeSetId = record.ChangeSetId;
        EvidenceId = record.EvidenceId;
        CorrelationId = record.CorrelationId;
        ObservedAt = record.ObservedAt.UtcDateTime;
    }
}

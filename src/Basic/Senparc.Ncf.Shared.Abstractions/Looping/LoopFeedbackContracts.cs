/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: LoopFeedbackContracts.cs
    File description: Feedback-driven Looping Engineering contracts

    Created by: Senparc - 20261201

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Linq;

namespace Senparc.Ncf.Shared.Abstractions.Looping;

/// <summary>Identifies the origin of one Loop feedback signal.</summary>
public enum LoopFeedbackSource
{
    User,
    Runtime,
    Test,
    Sandbox,
    Provider,
    Security
}

/// <summary>Classifies the operational severity of feedback.</summary>
public enum LoopFeedbackSeverity
{
    Info,
    Warning,
    Error,
    Critical
}

/// <summary>Describes the safe disposition proposed for feedback.</summary>
public enum LoopFeedbackDisposition
{
    Observe,
    CreateProposal,
    BlockPromotion,
    CreateRollbackProposal
}

/// <summary>
/// Controls what feedback automation may do. All production-changing actions
/// remain disabled unless a later policy explicitly enables a gated workflow.
/// </summary>
public sealed record LoopFeedbackPolicy
{
    public bool AutomaticProposalAllowed { get; init; } = true;
    public bool AutomaticPublishAllowed { get; init; }
    public bool AutomaticMergeAllowed { get; init; }
    public bool AutomaticRollbackAllowed { get; init; }
    public int MaxSummaryLength { get; init; } = 2000;

    /// <summary>Normalizes policy to the safe defaults and bounded summary size.</summary>
    public LoopFeedbackPolicy Normalize() => new()
    {
        AutomaticProposalAllowed = AutomaticProposalAllowed,
        AutomaticPublishAllowed = false,
        AutomaticMergeAllowed = false,
        AutomaticRollbackAllowed = false,
        MaxSummaryLength = MaxSummaryLength is > 100 and <= 10_000 ? MaxSummaryLength : 2000
    };
}

/// <summary>Stores a bounded feedback signal without embedding secrets or source content.</summary>
public sealed record LoopFeedbackRecord
{
    private LoopFeedbackRecord(
        Guid feedbackId,
        int tenantId,
        int ownerId,
        string targetId,
        ChangeSetTargetType targetType,
        string category,
        string summary,
        LoopFeedbackSource source,
        LoopFeedbackSeverity severity,
        LoopFeedbackDisposition disposition,
        string? changeSetId,
        string? evidenceId,
        string? correlationId,
        DateTimeOffset observedAt)
    {
        FeedbackId = feedbackId;
        TenantId = tenantId;
        OwnerId = ownerId;
        TargetId = targetId;
        TargetType = targetType;
        Category = category;
        Summary = summary;
        Source = source;
        Severity = severity;
        Disposition = disposition;
        ChangeSetId = changeSetId;
        EvidenceId = evidenceId;
        CorrelationId = correlationId;
        ObservedAt = observedAt;
    }

    public Guid FeedbackId { get; }
    public int TenantId { get; }
    public int OwnerId { get; }
    public string TargetId { get; }
    public ChangeSetTargetType TargetType { get; }
    public string Category { get; }
    public string Summary { get; }
    public LoopFeedbackSource Source { get; }
    public LoopFeedbackSeverity Severity { get; }
    public LoopFeedbackDisposition Disposition { get; }
    public string? ChangeSetId { get; }
    public string? EvidenceId { get; }
    public string? CorrelationId { get; }
    public DateTimeOffset ObservedAt { get; }

    /// <summary>Creates a normalized bounded feedback record.</summary>
    public static LoopFeedbackRecord Create(
        int tenantId,
        int ownerId,
        string targetId,
        ChangeSetTargetType targetType,
        string category,
        string summary,
        LoopFeedbackSource source,
        LoopFeedbackSeverity severity,
        LoopFeedbackDisposition disposition = LoopFeedbackDisposition.Observe,
        string? changeSetId = null,
        string? evidenceId = null,
        string? correlationId = null,
        DateTimeOffset? observedAt = null,
        LoopFeedbackPolicy? policy = null)
    {
        var normalizedPolicy = (policy ?? new LoopFeedbackPolicy()).Normalize();
        var normalizedSummary = Require(summary, nameof(summary));
        if (normalizedSummary.Length > normalizedPolicy.MaxSummaryLength)
        {
            throw new ArgumentException("The feedback summary exceeds the configured limit.", nameof(summary));
        }
        if (severity == LoopFeedbackSeverity.Critical
            && disposition == LoopFeedbackDisposition.CreateProposal
            && !normalizedPolicy.AutomaticProposalAllowed)
        {
            throw new InvalidOperationException("Automatic proposals are disabled by policy.");
        }

        return new(
            Guid.NewGuid(),
            tenantId,
            ownerId,
            Require(targetId, nameof(targetId)),
            targetType,
            Require(category, nameof(category)),
            normalizedSummary,
            source,
            severity,
            disposition,
            Normalize(changeSetId),
            Normalize(evidenceId),
            Normalize(correlationId),
            observedAt ?? DateTimeOffset.UtcNow);
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string Require(string value, string parameterName) =>
        string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("A feedback value is required.", parameterName)
            : value.Trim();
}

/// <summary>
/// Describes a candidate next iteration. It is never a publish or merge command.
/// </summary>
public sealed record LoopIterationProposal
{
    private LoopIterationProposal(
        Guid proposalId,
        Guid? parentFeedbackId,
        int tenantId,
        int ownerId,
        ChangeSetTargetType targetType,
        string targetId,
        string intent,
        IReadOnlyList<Guid> feedbackIds,
        bool humanApprovalRequired)
    {
        ProposalId = proposalId;
        ParentFeedbackId = parentFeedbackId;
        TenantId = tenantId;
        OwnerId = ownerId;
        TargetType = targetType;
        TargetId = targetId;
        Intent = intent;
        FeedbackIds = feedbackIds;
        HumanApprovalRequired = humanApprovalRequired;
    }

    public Guid ProposalId { get; }
    public Guid? ParentFeedbackId { get; }
    public int TenantId { get; }
    public int OwnerId { get; }
    public ChangeSetTargetType TargetType { get; }
    public string TargetId { get; }
    public string Intent { get; }
    public IReadOnlyList<Guid> FeedbackIds { get; }
    public bool HumanApprovalRequired { get; }

    /// <summary>Creates a candidate proposal with mandatory human approval.</summary>
    public static LoopIterationProposal Create(
        LoopFeedbackRecord feedback,
        string intent,
        IEnumerable<Guid>? additionalFeedbackIds = null)
    {
        ArgumentNullException.ThrowIfNull(feedback);
        var ids = (additionalFeedbackIds ?? Array.Empty<Guid>())
            .Append(feedback.FeedbackId)
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToArray();
        return new(
            Guid.NewGuid(),
            feedback.FeedbackId,
            feedback.TenantId,
            feedback.OwnerId,
            feedback.TargetType,
            feedback.TargetId,
            Require(intent, nameof(intent)),
            ids,
            true);
    }

    private static string Require(string value, string parameterName) =>
        string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("A proposal intent is required.", parameterName)
            : value.Trim();
}

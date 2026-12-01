/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: SourceLoopReviewContracts.cs
    File description: Source Loop review and PR artifact contracts

    Created by: Senparc - 20261201

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Linq;

namespace Senparc.Ncf.Shared.Abstractions.Looping;

/// <summary>Identifies the source-control review artifact kind.</summary>
public enum SourceLoopReviewArtifactKind
{
    LocalDiff,
    PullRequest,
    MergeRequest
}

/// <summary>
/// Describes a review artifact without granting merge or publish permissions.
/// </summary>
public sealed record SourceLoopReviewArtifact
{
    private SourceLoopReviewArtifact(
        Guid changeSetId,
        SourceLoopReviewArtifactKind kind,
        string workspaceId,
        string baseRevision,
        string proposedRevision,
        IReadOnlyList<string> validationEvidenceIds,
        string? branchName,
        string? reviewUrl,
        bool automaticMergeAllowed)
    {
        ChangeSetId = changeSetId;
        Kind = kind;
        WorkspaceId = NormalizeRequired(workspaceId, nameof(workspaceId));
        BaseRevision = NormalizeRequired(baseRevision, nameof(baseRevision));
        ProposedRevision = NormalizeRequired(proposedRevision, nameof(proposedRevision));
        ValidationEvidenceIds = validationEvidenceIds;
        BranchName = Normalize(branchName);
        ReviewUrl = Normalize(reviewUrl);
        AutomaticMergeAllowed = automaticMergeAllowed;
    }

    public Guid ChangeSetId { get; }
    public SourceLoopReviewArtifactKind Kind { get; }
    public string WorkspaceId { get; }
    public string BaseRevision { get; }
    public string ProposedRevision { get; }
    public IReadOnlyList<string> ValidationEvidenceIds { get; }
    public string? BranchName { get; }
    public string? ReviewUrl { get; }
    public bool AutomaticMergeAllowed { get; }

    /// <summary>Creates a normalized review artifact with automatic merge disabled.</summary>
    public static SourceLoopReviewArtifact Create(
        Guid changeSetId,
        SourceLoopReviewArtifactKind kind,
        string workspaceId,
        string baseRevision,
        string proposedRevision,
        IEnumerable<string>? validationEvidenceIds = null,
        string? branchName = null,
        string? reviewUrl = null,
        bool automaticMergeAllowed = false)
    {
        if (changeSetId == Guid.Empty)
        {
            throw new ArgumentException("A ChangeSet id is required.", nameof(changeSetId));
        }
        if (automaticMergeAllowed)
        {
            throw new InvalidOperationException("Automatic source merge is disabled by policy.");
        }

        var evidence = (validationEvidenceIds ?? Array.Empty<string>())
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        return new(
            changeSetId,
            kind,
            workspaceId,
            baseRevision,
            proposedRevision,
            evidence,
            branchName,
            reviewUrl,
            automaticMergeAllowed);
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string NormalizeRequired(string value, string parameterName) =>
        Normalize(value) ?? throw new ArgumentException("A review value is required.", parameterName);
}

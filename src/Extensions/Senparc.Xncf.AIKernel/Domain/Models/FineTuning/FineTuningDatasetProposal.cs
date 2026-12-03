/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: FineTuningDatasetProposal.cs
    File description: Workspace evidence to fine-tuning dataset proposal contracts

    Created by: Senparc - 20261202

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

#nullable enable
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Senparc.Xncf.Workspace.Abstractions;

namespace Senparc.Xncf.AIKernel.Domain.Models.FineTuning;

/// <summary>
/// Identifies how a candidate training answer was approved.
/// </summary>
public enum FineTuningEvidenceApproval
{
    Pending = 0,
    UserApproved = 1,
    TestVerified = 2,
    ManuallyApproved = 3,
    Rejected = 4
}

/// <summary>
/// Captures one bounded, immutable Workspace observation used to propose training data.
/// </summary>
public sealed record FineTuningEvidenceExample(
    string EvidenceId,
    int TenantId,
    int OwnerId,
    string WorkspaceId,
    string SourceRevision,
    string SourceHash,
    string UserContent,
    string AssistantContent,
    FineTuningEvidenceApproval Approval,
    string? SystemContent = null);

/// <summary>
/// Defines the tenant, owner, Workspace snapshot, and limits for one dataset proposal.
/// </summary>
public sealed record FineTuningDatasetProposalRequest(
    int TenantId,
    int OwnerId,
    string WorkspaceId,
    string SourceRevision,
    IReadOnlyList<FineTuningEvidenceExample> Examples,
    double EvaluationRatio = 0.2,
    int MaxRows = 10_000,
    long MaxBytes = 50L * 1024 * 1024);

/// <summary>
/// Requests a bounded, read-only evidence capture from explicitly selected Workspace files.
/// </summary>
public sealed record FineTuningWorkspaceEvidenceRequest(
    int TenantId,
    int OwnerId,
    string WorkspaceId,
    string SourceRevision,
    WorkspaceAccessContext AccessContext,
    IReadOnlyList<string> RelativePaths,
    int MaxFiles = 32,
    int MaxFileBytes = 2 * 1024 * 1024,
    long MaxTotalBytes = 50L * 1024 * 1024);

/// <summary>
/// Contains evidence extracted from one immutable Workspace read snapshot.
/// </summary>
public sealed record FineTuningWorkspaceEvidenceSnapshot(
    int TenantId,
    int OwnerId,
    string WorkspaceId,
    string SourceRevision,
    string SourceSnapshotHash,
    IReadOnlyList<FineTuningEvidenceExample> Examples,
    int RejectedRows,
    IReadOnlyList<string> Warnings);

/// <summary>
/// Provides explicitly scoped, read-only Workspace evidence for Dataset Proposals.
/// </summary>
public interface IFineTuningWorkspaceEvidenceProvider
{
    /// <summary>
    /// Captures scoped evidence without approving any training label.
    /// </summary>
    Task<FineTuningWorkspaceEvidenceSnapshot> CaptureAsync(
        FineTuningWorkspaceEvidenceRequest request,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Contains deterministic training/evaluation JSONL and the evidence needed for approval.
/// </summary>
public sealed class FineTuningDatasetProposal
{
    public string ProposalId { get; init; } = "";
    public int TenantId { get; init; }
    public int OwnerId { get; init; }
    public string WorkspaceId { get; init; } = "";
    public string SourceRevision { get; init; } = "";
    public string SourceSnapshotHash { get; init; } = "";
    public string TrainingJsonl { get; init; } = "";
    public string EvaluationJsonl { get; init; } = "";
    public string ContentSha256 { get; init; } = "";
    public int TrainingRows { get; init; }
    public int EvaluationRows { get; init; }
    public int ExcludedRows { get; init; }
    public bool ContainsRedactions { get; init; }
    public bool ReadyForApproval { get; init; }
    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}

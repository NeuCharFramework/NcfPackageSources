/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: SourceLoopContracts.cs
    File description: Safe source and XNCF Loop Engineering contracts

    Created by: Senparc - 20261201

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Linq;

namespace Senparc.Ncf.Shared.Abstractions.Looping;

/// <summary>Identifies the source artifact being iterated.</summary>
public enum SourceLoopTargetKind
{
    Framework,
    Template,
    XncfModule
}

/// <summary>Describes the lifecycle of an isolated source Loop workspace.</summary>
public enum SourceLoopWorkspaceState
{
    Requested,
    SnapshotCreated,
    Editing,
    Validating,
    ReadyForReview,
    AwaitingApproval,
    Applied,
    Discarded,
    Failed
}

/// <summary>
/// Captures server-derived safety policy for one source Loop operation.
/// </summary>
public sealed record SourceLoopSafetyPolicy
{
    public bool TargetWriteRequiresApproval { get; init; } = true;
    public bool AutomaticMergeAllowed { get; init; }
    public bool MainProcessExecutionAllowed { get; init; }
    public int MaxChangedFiles { get; init; } = 200;
    public long MaxChangedBytes { get; init; } = 50 * 1024 * 1024;

    /// <summary>Returns the normalized deny-by-default policy.</summary>
    public SourceLoopSafetyPolicy Normalize() => new()
    {
        TargetWriteRequiresApproval = true,
        AutomaticMergeAllowed = false,
        MainProcessExecutionAllowed = false,
        MaxChangedFiles = MaxChangedFiles is > 0 and <= 10_000 ? MaxChangedFiles : 200,
        MaxChangedBytes = MaxChangedBytes is > 0 and <= 1_073_741_824 ? MaxChangedBytes : 50 * 1024 * 1024
    };
}

/// <summary>
/// Describes an isolated source workspace bound to one ChangeSet.
/// </summary>
public sealed record SourceLoopWorkspaceDescriptor
{
    private SourceLoopWorkspaceDescriptor(
        Guid changeSetId,
        int tenantId,
        int ownerId,
        string workspaceId,
        SourceLoopTargetKind targetKind,
        string targetId,
        string baseRevision,
        string? proposedRevision,
        IReadOnlyList<string> changedFiles,
        long changedBytes,
        SourceLoopWorkspaceState state,
        SourceLoopSafetyPolicy policy)
    {
        ChangeSetId = changeSetId;
        TenantId = tenantId;
        OwnerId = ownerId;
        WorkspaceId = NormalizeRequired(workspaceId, nameof(workspaceId));
        TargetKind = targetKind;
        TargetId = NormalizeRequired(targetId, nameof(targetId));
        BaseRevision = NormalizeRequired(baseRevision, nameof(baseRevision));
        ProposedRevision = Normalize(proposedRevision);
        ChangedFiles = changedFiles;
        ChangedBytes = changedBytes;
        State = state;
        Policy = policy.Normalize();
    }

    public Guid ChangeSetId { get; }
    public int TenantId { get; }
    public int OwnerId { get; }
    public string WorkspaceId { get; }
    public SourceLoopTargetKind TargetKind { get; }
    public string TargetId { get; }
    public string BaseRevision { get; }
    public string? ProposedRevision { get; }
    public IReadOnlyList<string> ChangedFiles { get; }
    public long ChangedBytes { get; }
    public SourceLoopWorkspaceState State { get; }
    public SourceLoopSafetyPolicy Policy { get; }

    /// <summary>
    /// Creates a normalized isolated workspace descriptor from server-owned identity.
    /// </summary>
    public static SourceLoopWorkspaceDescriptor Create(
        Guid changeSetId,
        int tenantId,
        int ownerId,
        string workspaceId,
        SourceLoopTargetKind targetKind,
        string targetId,
        string baseRevision,
        IEnumerable<string>? changedFiles = null,
        long changedBytes = 0,
        string? proposedRevision = null,
        SourceLoopWorkspaceState state = SourceLoopWorkspaceState.Requested,
        SourceLoopSafetyPolicy? policy = null)
    {
        if (changeSetId == Guid.Empty)
        {
            throw new ArgumentException("A ChangeSet id is required.", nameof(changeSetId));
        }
        if (changedBytes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(changedBytes));
        }

        var files = (changedFiles ?? Array.Empty<string>())
            .Where(file => !string.IsNullOrWhiteSpace(file))
            .Select(file => file.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        var normalizedPolicy = (policy ?? new SourceLoopSafetyPolicy()).Normalize();
        if (files.Length > normalizedPolicy.MaxChangedFiles)
        {
            throw new InvalidOperationException("The source Loop changed-file limit was exceeded.");
        }
        if (changedBytes > normalizedPolicy.MaxChangedBytes)
        {
            throw new InvalidOperationException("The source Loop changed-byte limit was exceeded.");
        }

        return new(
            changeSetId,
            tenantId,
            ownerId,
            workspaceId,
            targetKind,
            targetId,
            baseRevision,
            proposedRevision,
            files,
            changedBytes,
            state,
            normalizedPolicy);
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string NormalizeRequired(string value, string parameterName) =>
        Normalize(value) ?? throw new ArgumentException("A source Loop value is required.", parameterName);
}

/// <summary>Represents one bounded source Loop validation result.</summary>
public sealed record SourceLoopValidationResult(
    bool Passed,
    string CheckName,
    string Summary,
    string? Fingerprint = null,
    string? ToolVersion = null);

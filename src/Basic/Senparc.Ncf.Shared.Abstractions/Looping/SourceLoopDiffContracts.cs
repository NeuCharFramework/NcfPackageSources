/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: SourceLoopDiffContracts.cs
    File description: Bounded Source Loop diff artifact contracts

    Created by: Senparc - 20261201

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Linq;

namespace Senparc.Ncf.Shared.Abstractions.Looping;

/// <summary>Identifies the kind of one source diff entry.</summary>
public enum SourceLoopChangeKind
{
    Added,
    Modified,
    Deleted,
    Renamed
}

/// <summary>Describes one bounded source file change without embedding file content.</summary>
public sealed record SourceLoopChangedFile
{
    private SourceLoopChangedFile(
        string relativePath,
        SourceLoopChangeKind changeKind,
        string? oldSha256,
        string? newSha256,
        int additions,
        int deletions)
    {
        RelativePath = NormalizePath(relativePath);
        ChangeKind = changeKind;
        OldSha256 = NormalizeHash(oldSha256);
        NewSha256 = NormalizeHash(newSha256);
        Additions = NormalizeCount(additions, nameof(additions));
        Deletions = NormalizeCount(deletions, nameof(deletions));
    }

    public string RelativePath { get; }
    public SourceLoopChangeKind ChangeKind { get; }
    public string? OldSha256 { get; }
    public string? NewSha256 { get; }
    public int Additions { get; }
    public int Deletions { get; }

    /// <summary>Creates a normalized file change entry.</summary>
    public static SourceLoopChangedFile Create(
        string relativePath,
        SourceLoopChangeKind changeKind,
        string? oldSha256 = null,
        string? newSha256 = null,
        int additions = 0,
        int deletions = 0) =>
        new(relativePath, changeKind, oldSha256, newSha256, additions, deletions);

    private static string NormalizePath(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("A relative source path is required.", nameof(value));
        }

        var normalized = value.Trim().Replace('\\', '/');
        if (normalized.StartsWith('/')
            || normalized.Contains(':', StringComparison.Ordinal)
            || normalized.Split('/').Any(segment => segment == ".."))
        {
            throw new ArgumentException("The source path must stay relative to the workspace.", nameof(value));
        }
        return normalized;
    }

    private static string? NormalizeHash(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToLowerInvariant();

    private static int NormalizeCount(int value, string parameterName) =>
        value < 0 ? throw new ArgumentOutOfRangeException(parameterName) : value;
}

/// <summary>
/// Describes a bounded, auditable source diff artifact linked to one ChangeSet.
/// </summary>
public sealed record SourceLoopDiffArtifact
{
    private SourceLoopDiffArtifact(
        Guid changeSetId,
        string baseRevision,
        string proposedRevision,
        IReadOnlyList<SourceLoopChangedFile> files,
        IReadOnlyList<string> validationEvidenceIds,
        long changedBytes)
    {
        ChangeSetId = changeSetId;
        BaseRevision = NormalizeRequired(baseRevision, nameof(baseRevision));
        ProposedRevision = NormalizeRequired(proposedRevision, nameof(proposedRevision));
        Files = files;
        ValidationEvidenceIds = validationEvidenceIds;
        ChangedBytes = changedBytes;
    }

    public Guid ChangeSetId { get; }
    public string BaseRevision { get; }
    public string ProposedRevision { get; }
    public IReadOnlyList<SourceLoopChangedFile> Files { get; }
    public IReadOnlyList<string> ValidationEvidenceIds { get; }
    public long ChangedBytes { get; }

    /// <summary>
    /// Creates a normalized diff artifact and rejects empty or oversized changes.
    /// </summary>
    public static SourceLoopDiffArtifact Create(
        Guid changeSetId,
        string baseRevision,
        string proposedRevision,
        IEnumerable<SourceLoopChangedFile> files,
        IEnumerable<string>? validationEvidenceIds = null,
        long changedBytes = 0,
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

        var normalizedPolicy = (policy ?? new SourceLoopSafetyPolicy()).Normalize();
        var normalizedFiles = (files ?? Array.Empty<SourceLoopChangedFile>()).ToArray();
        if (normalizedFiles.Length == 0)
        {
            throw new InvalidOperationException("A source diff must contain at least one file.");
        }
        if (normalizedFiles.Length > normalizedPolicy.MaxChangedFiles)
        {
            throw new InvalidOperationException("The source diff file limit was exceeded.");
        }
        if (changedBytes > normalizedPolicy.MaxChangedBytes)
        {
            throw new InvalidOperationException("The source diff byte limit was exceeded.");
        }

        var evidence = (validationEvidenceIds ?? Array.Empty<string>())
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        return new(
            changeSetId,
            baseRevision,
            proposedRevision,
            normalizedFiles,
            evidence,
            changedBytes);
    }

    private static string NormalizeRequired(string value, string parameterName) =>
        string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("A revision is required.", parameterName)
            : value.Trim();
}

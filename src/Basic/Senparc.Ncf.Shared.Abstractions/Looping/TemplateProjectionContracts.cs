/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: TemplateProjectionContracts.cs
    File description: Auditable Template projection provenance contract

    Created by: Senparc - 20261201

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Linq;

namespace Senparc.Ncf.Shared.Abstractions.Looping;

/// <summary>
/// Records the source, target, package and check-result provenance of one
/// deterministic NCF Template projection.
/// </summary>
public sealed record TemplateProjectionProvenance
{
    private TemplateProjectionProvenance(
        string sourceRoot,
        string sourceCommit,
        string projectionManifestHash,
        string targetRepository,
        string targetCommit,
        IReadOnlyDictionary<string, string> packageVersionMap,
        string projectionCheckResult)
    {
        SourceRoot = NormalizeRequired(sourceRoot, nameof(sourceRoot));
        SourceCommit = NormalizeRequired(sourceCommit, nameof(sourceCommit));
        ProjectionManifestHash = NormalizeRequired(
            projectionManifestHash,
            nameof(projectionManifestHash));
        TargetRepository = NormalizeRequired(targetRepository, nameof(targetRepository));
        TargetCommit = NormalizeRequired(targetCommit, nameof(targetCommit));
        PackageVersionMap = packageVersionMap;
        ProjectionCheckResult = NormalizeRequired(
            projectionCheckResult,
            nameof(projectionCheckResult));
    }

    public string SourceRoot { get; }
    public string SourceCommit { get; }
    public string ProjectionManifestHash { get; }
    public string TargetRepository { get; }
    public string TargetCommit { get; }
    public IReadOnlyDictionary<string, string> PackageVersionMap { get; }
    public string ProjectionCheckResult { get; }

    /// <summary>
    /// Creates normalized provenance from tool output and rejects empty or
    /// duplicate package entries before the record enters ChangeSet evidence.
    /// </summary>
    public static TemplateProjectionProvenance Create(
        string sourceRoot,
        string sourceCommit,
        string projectionManifestHash,
        string targetRepository,
        string targetCommit,
        IEnumerable<KeyValuePair<string, string>>? packageVersionMap,
        string projectionCheckResult)
    {
        var packages = (packageVersionMap ?? Array.Empty<KeyValuePair<string, string>>())
            .Where(item => !string.IsNullOrWhiteSpace(item.Key))
            .Select(item => new
            {
                Id = NormalizePackageId(item.Key),
                Version = NormalizeRequired(item.Value, nameof(packageVersionMap))
            })
            .GroupBy(item => item.Id, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                group => group.Key,
                group => group.Last().Version,
                StringComparer.OrdinalIgnoreCase);

        return new TemplateProjectionProvenance(
            sourceRoot,
            sourceCommit,
            projectionManifestHash,
            targetRepository,
            targetCommit,
            packages,
            projectionCheckResult);
    }

    private static string NormalizeRequired(string? value, string parameterName) =>
        string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("Projection provenance value is required.", parameterName)
            : value.Trim();

    private static string NormalizePackageId(string value)
    {
        var normalized = NormalizeRequired(value, nameof(value));
        return string.Equals(
            normalized,
            "Senparc.Xncf.NeuChar",
            StringComparison.OrdinalIgnoreCase)
            ? "Senparc.Xncf.NeuCharChat"
            : normalized;
    }
}

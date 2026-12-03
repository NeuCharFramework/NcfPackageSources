/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: FineTuningDatasetProposal_Request.cs
    File description: Dataset Proposal API request contracts

    Created by: Senparc - 20261202

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

#nullable enable
using System.ComponentModel.DataAnnotations;

namespace Senparc.Xncf.AIKernel.OHS.Local.PL;

/// <summary>
/// Carries a generated train/evaluation JSONL proposal to the approval boundary.
/// Tenant and owner are always taken from the authenticated request context.
/// </summary>
public sealed class FineTuningDatasetProposal_CreateRequest
{
    [Required, StringLength(128)]
    public string ProposalKey { get; set; } = "";

    [Required, StringLength(128)]
    public string WorkspaceId { get; set; } = "";

    [Required, StringLength(256)]
    public string SourceRevision { get; set; } = "";

    [Required, StringLength(64)]
    public string SourceSnapshotHash { get; set; } = "";

    [Required, StringLength(32)]
    public string SchemaVersion { get; set; } = "messages-v1";

    [Required, StringLength(128)]
    public string ChangeSetId { get; set; } = "";

    [Required, StringLength(12_000)]
    public string SourceManifestJson { get; set; } = "{}";

    [StringLength(8_000)]
    public string WarningsJson { get; set; } = "[]";

    [Required, StringLength(100)]
    public string LabelPolicy { get; set; } = "user-approved";

    [Required, StringLength(100)]
    public string RedactionPolicy { get; set; } = "default-v1";

    [Required]
    public string TrainingJsonl { get; set; } = "";

    public string EvaluationJsonl { get; set; } = "";

    [Range(1, 1_000_000)]
    public int TrainingRows { get; set; }

    [Range(0, 1_000_000)]
    public int EvaluationRows { get; set; }

    [Range(0, 1_000_000)]
    public int ExcludedRows { get; set; }
}

/// <summary>
/// Requests a Dataset Proposal generated from a registered behavior evidence provider.
/// </summary>
public sealed class FineTuningBehaviorDatasetProposal_CreateRequest
{
    [Required, StringLength(128)]
    public string ProposalKey { get; set; } = "";

    [Required, StringLength(64)]
    public string ProviderKey { get; set; } = "";

    [Required, StringLength(128)]
    public string WorkspaceId { get; set; } = "";

    [Required, StringLength(256)]
    public string SourceRevision { get; set; } = "";

    [Required, StringLength(128)]
    public string ChangeSetId { get; set; } = "";

    [Range(1, 10_000)]
    public int MaxExamples { get; set; } = 10_000;

    [Range(1, 10_000)]
    public int MaxRows { get; set; } = 10_000;

    [Range(0, 1)]
    public double EvaluationRatio { get; set; } = 0.2;

    [Range(1, 50L * 1024 * 1024)]
    public long MaxBytes { get; set; } = 50L * 1024 * 1024;
}

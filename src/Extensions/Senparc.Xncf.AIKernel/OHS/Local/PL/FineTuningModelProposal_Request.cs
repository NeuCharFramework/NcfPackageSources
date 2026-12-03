/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: FineTuningModelProposal_Request.cs
    File description: Model Proposal creation request contract.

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
/// Requests conversion of one validated FileManager artifact into a Model Proposal.
/// Tenant and owner are always resolved from the authenticated request.
/// </summary>
public sealed class FineTuningModelProposal_CreateRequest
{
    [Range(1, int.MaxValue)]
    public int DatasetProposalId { get; set; }

    [Required, StringLength(50)]
    public string WorkerAlias { get; set; } = "";

    [Required, StringLength(128)]
    public string JobExternalId { get; set; } = "";

    [Required, StringLength(128)]
    public string ArtifactExternalId { get; set; } = "";

    [Required, StringLength(128)]
    public string ProposalKey { get; set; } = "";

    [Required, StringLength(128)]
    public string ChangeSetId { get; set; } = "";

    [Required, StringLength(64)]
    public string ModelAlias { get; set; } = "";

    [Required, StringLength(128)]
    public string ModelId { get; set; } = "";

    [StringLength(8_000)]
    public string CapabilityProfileJson { get; set; } = """{"chat":true}""";

    [StringLength(8_000)]
    public string EvaluationSummaryJson { get; set; } = "{}";

    [StringLength(100)]
    public string ExpectedBaseModelId { get; set; } = "";
}

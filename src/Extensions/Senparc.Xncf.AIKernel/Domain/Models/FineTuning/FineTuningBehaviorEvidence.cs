/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: FineTuningBehaviorEvidence.cs
    File description: Pluggable behavior evidence capture contracts

    Created by: Senparc - 20261202

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

#nullable enable
using System.Threading;
using System.Threading.Tasks;
using Senparc.Xncf.AIKernel.Abstractions.Training;

namespace Senparc.Xncf.AIKernel.Domain.Models.FineTuning;

/// <summary>
/// Requests behavior evidence from one tenant/owner/workspace source.
/// </summary>
public sealed record FineTuningBehaviorEvidenceRequest(
    int TenantId,
    int OwnerId,
    string WorkspaceId,
    string SourceRevision,
    int MaxExamples = 10_000,
    bool RequireExplicitApproval = true);

/// <summary>
/// Provides bounded behavior evidence without approving or publishing a Dataset Proposal.
/// </summary>
public interface IFineTuningBehaviorEvidenceProvider : ITrainingEvidenceSource
{
    /// <summary>
    /// Gets the stable provider key used by the administrative API.
    /// </summary>
    string ProviderKey { get; }

    /// <summary>
    /// Captures tenant/owner/workspace-scoped evidence.
    /// </summary>
    Task<FineTuningWorkspaceEvidenceSnapshot> CaptureAsync(
        FineTuningBehaviorEvidenceRequest request,
        CancellationToken cancellationToken = default);
}

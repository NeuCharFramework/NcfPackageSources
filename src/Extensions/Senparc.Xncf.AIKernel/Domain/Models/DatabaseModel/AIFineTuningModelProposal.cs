/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: AIFineTuningModelProposal.cs
    File description: Validated Fine-Tuning Artifact to AIModel Proposal

    Created by: Senparc - 20261202

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

#nullable enable
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Senparc.Ncf.Core.Models;

namespace Senparc.Xncf.AIKernel.Models;

/// <summary>
/// Stores a validated Artifact's proposed AIModel metadata before publication approval.
/// </summary>
[Table(Register.DATABASE_PREFIX + nameof(AIFineTuningModelProposal))]
[Serializable]
public sealed class AIFineTuningModelProposal : EntityBase<int>
{
    [Required, MaxLength(128)]
    public string ProposalKey { get; private set; }

    [Required]
    public int OwnerId { get; private set; }

    [Required]
    public int DatasetProposalId { get; private set; }

    [Required, MaxLength(128)]
    public string ChangeSetId { get; private set; }

    [Required, MaxLength(50)]
    public string WorkerAlias { get; private set; }

    [Required, MaxLength(128)]
    public string JobExternalId { get; private set; }

    [Required, MaxLength(128)]
    public string ArtifactExternalId { get; private set; }

    public int? ArtifactFileId { get; private set; }

    [Required, MaxLength(100)]
    public string BaseModelId { get; private set; }

    [Required, MaxLength(64)]
    public string BaseModelFingerprint { get; private set; }

    [Required, MaxLength(64)]
    public string ArtifactSha256 { get; private set; }

    [Required, MaxLength(64)]
    public string ModelAlias { get; private set; }

    [Required, MaxLength(128)]
    public string ModelId { get; private set; }

    [Required, MaxLength(250)]
    public string Endpoint { get; private set; }

    [Required, MaxLength(50)]
    public string AiPlatform { get; private set; }

    [Required, MaxLength(50)]
    public string ConfigModelType { get; private set; }

    [Required, MaxLength(32)]
    public string ApprovalState { get; private set; }

    [Required, MaxLength(32)]
    public string PublishState { get; private set; }

    [MaxLength(8_000)]
    public string CapabilityProfileJson { get; private set; }

    [MaxLength(12_000)]
    public string ArtifactManifestJson { get; private set; }

    [MaxLength(8_000)]
    public string EvaluationSummaryJson { get; private set; }

    [MaxLength(2_000)]
    public string LastError { get; private set; } = "";

    /// <summary>
    /// Gets the infrastructure-only Runtime profile alias used for published inference.
    /// </summary>
    [MaxLength(64)]
    public string RuntimeProfileAlias { get; private set; } = "";

    public int? ApprovedByOwnerId { get; private set; }
    public DateTime? ApprovedUtc { get; private set; }
    public DateTime? PublishedUtc { get; private set; }
    public int? AIModelId { get; private set; }
    public int? PreviousAIModelId { get; private set; }

    /// <summary>
    /// Gets whether the previous AIModel was visible before this proposal replaced it.
    /// </summary>
    public bool PreviousAIModelWasVisible { get; private set; }

    private AIFineTuningModelProposal()
    {
    }

    /// <summary>
    /// Initializes a Model Proposal from a validated Artifact and approved Dataset Proposal.
    /// </summary>
    public AIFineTuningModelProposal(
        string proposalKey,
        int tenantId,
        int ownerId,
        int datasetProposalId,
        string changeSetId,
        string workerAlias,
        string jobExternalId,
        string artifactExternalId,
        int? artifactFileId,
        string baseModelId,
        string baseModelFingerprint,
        string artifactSha256,
        string modelAlias,
        string modelId,
        string endpoint,
        string aiPlatform,
        string configModelType,
        string capabilityProfileJson,
        string artifactManifestJson,
        string evaluationSummaryJson)
    {
        ProposalKey = proposalKey;
        TenantId = tenantId;
        OwnerId = ownerId;
        DatasetProposalId = datasetProposalId;
        ChangeSetId = changeSetId;
        WorkerAlias = workerAlias;
        JobExternalId = jobExternalId;
        ArtifactExternalId = artifactExternalId;
        ArtifactFileId = artifactFileId;
        BaseModelId = baseModelId;
        BaseModelFingerprint = baseModelFingerprint;
        ArtifactSha256 = artifactSha256;
        ModelAlias = modelAlias;
        ModelId = modelId;
        Endpoint = endpoint;
        AiPlatform = aiPlatform;
        ConfigModelType = configModelType;
        CapabilityProfileJson = capabilityProfileJson;
        ArtifactManifestJson = artifactManifestJson;
        EvaluationSummaryJson = evaluationSummaryJson;
        ApprovalState = "AwaitingApproval";
        PublishState = "Draft";
    }

    /// <summary>
    /// Approves this Model Proposal for a later AIModel draft/publish operation.
    /// </summary>
    public void Approve(int approverOwnerId, DateTime approvedUtc)
    {
        if (approverOwnerId <= 0)
            throw new ArgumentOutOfRangeException(nameof(approverOwnerId));
        if (approverOwnerId == OwnerId)
            throw new InvalidOperationException(
                "Model Proposal approval requires a reviewer different from the owner.");
        if (!string.Equals(ApprovalState, "AwaitingApproval", StringComparison.Ordinal))
            throw new InvalidOperationException("Only Model Proposals awaiting approval can be approved.");

        ApprovalState = "Approved";
        ApprovedByOwnerId = approverOwnerId;
        ApprovedUtc = approvedUtc;
    }

    /// <summary>
    /// Rejects this Model Proposal without removing its evidence.
    /// </summary>
    public void Reject()
    {
        if (string.Equals(PublishState, "Published", StringComparison.Ordinal))
            throw new InvalidOperationException("A published Model Proposal cannot be rejected.");
        ApprovalState = "Rejected";
        PublishState = "Rejected";
    }

    /// <summary>
    /// Binds a hidden AIModel draft without making it visible to the model router.
    /// </summary>
    public void AttachAIModelDraft(
        int aiModelId,
        int? previousAIModelId = null,
        bool previousAIModelWasVisible = false)
    {
        if (aiModelId <= 0)
            throw new ArgumentOutOfRangeException(nameof(aiModelId));
        if (!string.Equals(ApprovalState, "Approved", StringComparison.Ordinal))
            throw new InvalidOperationException("Only approved Model Proposals can create AIModel drafts.");
        if (AIModelId.HasValue)
            throw new InvalidOperationException("An AIModel draft is already attached.");

        AIModelId = aiModelId;
        PreviousAIModelId = previousAIModelId;
        PreviousAIModelWasVisible = previousAIModelWasVisible;
        PublishState = "Draft";
    }

    /// <summary>
    /// Records explicit publication after the caller has applied its runtime gate.
    /// </summary>
    public void MarkPublished(DateTime publishedUtc)
    {
        if (!AIModelId.HasValue || !string.Equals(ApprovalState, "Approved", StringComparison.Ordinal))
            throw new InvalidOperationException("Only an approved Proposal with an AIModel draft can be published.");
        PublishState = "Published";
        PublishedUtc = publishedUtc;
    }

    /// <summary>
    /// Binds the approved proposal to an infrastructure Runtime profile alias.
    /// </summary>
    /// <param name="runtimeProfileAlias">The configured Runtime profile alias.</param>
    public void BindRuntimeProfile(string runtimeProfileAlias)
    {
        if (string.IsNullOrWhiteSpace(runtimeProfileAlias)
            || runtimeProfileAlias.Length > 64)
        {
            throw new ArgumentException("A valid inference Runtime profile alias is required.",
                nameof(runtimeProfileAlias));
        }

        RuntimeProfileAlias = runtimeProfileAlias.Trim();
    }

    /// <summary>
    /// Records a rollback without deleting the model or its audit evidence.
    /// </summary>
    public void MarkRolledBack()
    {
        if (!AIModelId.HasValue)
            throw new InvalidOperationException("The Model Proposal has no AIModel draft.");
        PublishState = "RolledBack";
    }
}

/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: AIFineTuningDatasetProposal.cs
    File description: Persistent Workspace-scoped Fine-Tuning Dataset Proposal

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
/// Stores immutable provenance and approval metadata for one bounded Dataset Proposal.
/// JSONL content remains in FileManager and is referenced by file identifiers.
/// </summary>
[Table(Register.DATABASE_PREFIX + nameof(AIFineTuningDatasetProposal))]
[Serializable]
public sealed class AIFineTuningDatasetProposal : EntityBase<int>
{
    [Required, MaxLength(128)]
    public string ProposalKey { get; private set; }

    [Required]
    public int OwnerId { get; private set; }

    [Required, MaxLength(128)]
    public string WorkspaceId { get; private set; }

    [Required, MaxLength(256)]
    public string SourceRevision { get; private set; }

    [Required, MaxLength(64)]
    public string SourceSnapshotHash { get; private set; }

    [Required, MaxLength(32)]
    public string SchemaVersion { get; private set; }

    [Required, MaxLength(32)]
    public string ApprovalState { get; private set; }

    [MaxLength(128)]
    public string ChangeSetId { get; private set; }

    [MaxLength(12_000)]
    public string SourceManifestJson { get; private set; }

    [MaxLength(8_000)]
    public string WarningsJson { get; private set; }

    [MaxLength(100)]
    public string LabelPolicy { get; private set; }

    [MaxLength(100)]
    public string RedactionPolicy { get; private set; }

    [MaxLength(50)]
    public string WorkerAlias { get; private set; } = "";

    [MaxLength(128)]
    public string BaseModelId { get; private set; } = "";

    [MaxLength(128)]
    public string TrainingDatasetExternalId { get; private set; } = "";

    [MaxLength(128)]
    public string EvaluationDatasetExternalId { get; private set; } = "";

    [MaxLength(128)]
    public string JobExternalId { get; private set; } = "";

    [Required, MaxLength(32)]
    public string TrainingState { get; private set; }

    public string LastError { get; private set; } = "";

    public int? TrainingFileId { get; private set; }
    public int? EvaluationFileId { get; private set; }

    [Required]
    public int TrainingRows { get; private set; }

    [Required]
    public int EvaluationRows { get; private set; }

    [Required]
    public int ExcludedRows { get; private set; }

    [Required, MaxLength(64)]
    public string TrainingSha256 { get; private set; }

    [Required, MaxLength(64)]
    public string EvaluationSha256 { get; private set; }

    [Required, MaxLength(64)]
    public string ContentSha256 { get; private set; }

    public int? ApprovedByOwnerId { get; private set; }
    public DateTime? ApprovedUtc { get; private set; }

    private AIFineTuningDatasetProposal()
    {
    }

    /// <summary>
    /// Initializes a Dataset Proposal with immutable source and content fingerprints.
    /// </summary>
    public AIFineTuningDatasetProposal(
        string proposalKey,
        int tenantId,
        int ownerId,
        string workspaceId,
        string sourceRevision,
        string sourceSnapshotHash,
        string schemaVersion,
        string approvalState,
        string changeSetId,
        string sourceManifestJson,
        string warningsJson,
        string labelPolicy,
        string redactionPolicy,
        int? trainingFileId,
        int? evaluationFileId,
        int trainingRows,
        int evaluationRows,
        int excludedRows,
        string trainingSha256,
        string evaluationSha256,
        string contentSha256)
    {
        ProposalKey = proposalKey;
        TenantId = tenantId;
        OwnerId = ownerId;
        WorkspaceId = workspaceId;
        SourceRevision = sourceRevision;
        SourceSnapshotHash = sourceSnapshotHash;
        SchemaVersion = schemaVersion;
        ApprovalState = approvalState;
        ChangeSetId = changeSetId;
        SourceManifestJson = sourceManifestJson;
        WarningsJson = warningsJson;
        LabelPolicy = labelPolicy;
        RedactionPolicy = redactionPolicy;
        TrainingState = "AwaitingApproval";
        LastError = "";
        TrainingFileId = trainingFileId;
        EvaluationFileId = evaluationFileId;
        TrainingRows = trainingRows;
        EvaluationRows = evaluationRows;
        ExcludedRows = excludedRows;
        TrainingSha256 = trainingSha256;
        EvaluationSha256 = evaluationSha256;
        ContentSha256 = contentSha256;
    }

    /// <summary>
    /// Records explicit approval while keeping the proposal's source immutable.
    /// </summary>
    public void Approve(int approverOwnerId, DateTime approvedUtc)
    {
        if (approverOwnerId <= 0)
            throw new ArgumentOutOfRangeException(nameof(approverOwnerId));
        if (approverOwnerId == OwnerId)
            throw new InvalidOperationException(
                "Dataset Proposal approval requires a reviewer different from the owner.");
        if (!string.Equals(ApprovalState, "AwaitingApproval", StringComparison.Ordinal))
            throw new InvalidOperationException("Only proposals awaiting approval can be approved.");

        ApprovalState = "Approved";
        ApprovedByOwnerId = approverOwnerId;
        ApprovedUtc = approvedUtc;
    }

    /// <summary>
    /// Marks a proposal as rejected without deleting its audit record.
    /// </summary>
    public void Reject()
    {
        if (string.Equals(ApprovalState, "Published", StringComparison.Ordinal))
            throw new InvalidOperationException("A published proposal cannot be rejected.");
        ApprovalState = "Rejected";
    }

    /// <summary>
    /// Marks an approved Proposal as submitting and prevents duplicate submissions.
    /// </summary>
    public void BeginTrainingSubmission()
    {
        if (!string.Equals(ApprovalState, "Approved", StringComparison.Ordinal))
            throw new InvalidOperationException("Only approved proposals can start training.");
        if (string.Equals(TrainingState, "Submitting", StringComparison.Ordinal)
            || string.Equals(TrainingState, "JobCreated", StringComparison.Ordinal))
            throw new InvalidOperationException("Training has already been submitted for this proposal.");

        TrainingState = "Submitting";
        LastError = "";
    }

    /// <summary>
    /// Binds the Worker datasets and Job after a successful submission.
    /// </summary>
    public void BindTrainingJob(
        string workerAlias,
        string baseModelId,
        string trainingDatasetExternalId,
        string evaluationDatasetExternalId,
        string jobExternalId)
    {
        WorkerAlias = workerAlias;
        BaseModelId = baseModelId;
        TrainingDatasetExternalId = trainingDatasetExternalId;
        EvaluationDatasetExternalId = evaluationDatasetExternalId;
        JobExternalId = jobExternalId;
        TrainingState = "JobCreated";
        LastError = "";
    }

    /// <summary>
    /// Records a bounded submission failure while preserving the Proposal for retry review.
    /// </summary>
    public void MarkTrainingFailed(string error)
    {
        TrainingState = "Failed";
        LastError = string.IsNullOrWhiteSpace(error)
            ? "Fine-tuning submission failed."
            : error.Length > 2000 ? error[..2000] : error;
    }
}

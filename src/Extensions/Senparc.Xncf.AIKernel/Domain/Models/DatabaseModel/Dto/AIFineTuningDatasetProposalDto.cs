/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: AIFineTuningDatasetProposalDto.cs
    File description: Dataset Proposal API response contract

    Created by: Senparc - 20261202

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

#nullable enable
using System;
using Senparc.Ncf.Core.Models;

namespace Senparc.Xncf.AIKernel.Models.DatabaseModel.Dto;

/// <summary>
/// Exposes Dataset Proposal metadata without returning raw JSONL or secrets.
/// </summary>
public sealed class AIFineTuningDatasetProposalDto : DtoBase<int>
{
    public int OwnerId { get; set; }
    public string ProposalKey { get; set; } = "";
    public string WorkspaceId { get; set; } = "";
    public string SourceRevision { get; set; } = "";
    public string SourceSnapshotHash { get; set; } = "";
    public string SchemaVersion { get; set; } = "";
    public string ApprovalState { get; set; } = "";
    public string ChangeSetId { get; set; } = "";
    public string SourceManifestJson { get; set; } = "";
    public string WarningsJson { get; set; } = "";
    public string LabelPolicy { get; set; } = "";
    public string RedactionPolicy { get; set; } = "";
    public string WorkerAlias { get; set; } = "";
    public string BaseModelId { get; set; } = "";
    public string TrainingDatasetExternalId { get; set; } = "";
    public string EvaluationDatasetExternalId { get; set; } = "";
    public string JobExternalId { get; set; } = "";
    public string TrainingState { get; set; } = "";
    public string LastError { get; set; } = "";
    public int? TrainingFileId { get; set; }
    public int? EvaluationFileId { get; set; }
    public int TrainingRows { get; set; }
    public int EvaluationRows { get; set; }
    public int ExcludedRows { get; set; }
    public string TrainingSha256 { get; set; } = "";
    public string EvaluationSha256 { get; set; } = "";
    public string ContentSha256 { get; set; } = "";
    public int? ApprovedByOwnerId { get; set; }
    public DateTime? ApprovedUtc { get; set; }
    public DateTime AddTime { get; set; }

    public AIFineTuningDatasetProposalDto()
    {
    }

    public AIFineTuningDatasetProposalDto(AIFineTuningDatasetProposal proposal)
    {
        Id = proposal.Id;
        TenantId = proposal.TenantId;
        OwnerId = proposal.OwnerId;
        ProposalKey = proposal.ProposalKey;
        WorkspaceId = proposal.WorkspaceId;
        SourceRevision = proposal.SourceRevision;
        SourceSnapshotHash = proposal.SourceSnapshotHash;
        SchemaVersion = proposal.SchemaVersion;
        ApprovalState = proposal.ApprovalState;
        ChangeSetId = proposal.ChangeSetId;
        SourceManifestJson = proposal.SourceManifestJson;
        WarningsJson = proposal.WarningsJson;
        LabelPolicy = proposal.LabelPolicy;
        RedactionPolicy = proposal.RedactionPolicy;
        WorkerAlias = proposal.WorkerAlias;
        BaseModelId = proposal.BaseModelId;
        TrainingDatasetExternalId = proposal.TrainingDatasetExternalId;
        EvaluationDatasetExternalId = proposal.EvaluationDatasetExternalId;
        JobExternalId = proposal.JobExternalId;
        TrainingState = proposal.TrainingState;
        LastError = proposal.LastError;
        TrainingFileId = proposal.TrainingFileId;
        EvaluationFileId = proposal.EvaluationFileId;
        TrainingRows = proposal.TrainingRows;
        EvaluationRows = proposal.EvaluationRows;
        ExcludedRows = proposal.ExcludedRows;
        TrainingSha256 = proposal.TrainingSha256;
        EvaluationSha256 = proposal.EvaluationSha256;
        ContentSha256 = proposal.ContentSha256;
        ApprovedByOwnerId = proposal.ApprovedByOwnerId;
        ApprovedUtc = proposal.ApprovedUtc;
        AddTime = proposal.AddTime;
    }
}

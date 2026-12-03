/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: AIFineTuningModelProposalDto.cs
    File description: Fine-Tuning Model Proposal API response contract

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
/// Exposes Model Proposal metadata without credentials or raw Artifact content.
/// </summary>
public sealed class AIFineTuningModelProposalDto : DtoBase<int>
{
    public int OwnerId { get; set; }
    public string ProposalKey { get; set; } = "";
    public int DatasetProposalId { get; set; }
    public string ChangeSetId { get; set; } = "";
    public string WorkerAlias { get; set; } = "";
    public string JobExternalId { get; set; } = "";
    public string ArtifactExternalId { get; set; } = "";
    public int? ArtifactFileId { get; set; }
    public string BaseModelId { get; set; } = "";
    public string BaseModelFingerprint { get; set; } = "";
    public string ArtifactSha256 { get; set; } = "";
    public string ModelAlias { get; set; } = "";
    public string ModelId { get; set; } = "";
    public string Endpoint { get; set; } = "";
    public string AiPlatform { get; set; } = "";
    public string ConfigModelType { get; set; } = "";
    public string ApprovalState { get; set; } = "";
    public string PublishState { get; set; } = "";
    public int? AIModelId { get; set; }
    public int? PreviousAIModelId { get; set; }
    public bool PreviousAIModelWasVisible { get; set; }
    public DateTime? ApprovedUtc { get; set; }
    public DateTime? PublishedUtc { get; set; }

    public AIFineTuningModelProposalDto()
    {
    }

    public AIFineTuningModelProposalDto(AIFineTuningModelProposal proposal)
    {
        Id = proposal.Id;
        TenantId = proposal.TenantId;
        OwnerId = proposal.OwnerId;
        ProposalKey = proposal.ProposalKey;
        DatasetProposalId = proposal.DatasetProposalId;
        ChangeSetId = proposal.ChangeSetId;
        WorkerAlias = proposal.WorkerAlias;
        JobExternalId = proposal.JobExternalId;
        ArtifactExternalId = proposal.ArtifactExternalId;
        ArtifactFileId = proposal.ArtifactFileId;
        BaseModelId = proposal.BaseModelId;
        BaseModelFingerprint = proposal.BaseModelFingerprint;
        ArtifactSha256 = proposal.ArtifactSha256;
        ModelAlias = proposal.ModelAlias;
        ModelId = proposal.ModelId;
        Endpoint = proposal.Endpoint;
        AiPlatform = proposal.AiPlatform;
        ConfigModelType = proposal.ConfigModelType;
        ApprovalState = proposal.ApprovalState;
        PublishState = proposal.PublishState;
        AIModelId = proposal.AIModelId;
        PreviousAIModelId = proposal.PreviousAIModelId;
        PreviousAIModelWasVisible = proposal.PreviousAIModelWasVisible;
        ApprovedUtc = proposal.ApprovedUtc;
        PublishedUtc = proposal.PublishedUtc;
    }
}

/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: FineTuningModelProposalService.cs
    File description: Owner-scoped Fine-Tuning Model Proposal persistence

    Created by: Senparc - 20261202

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Senparc.AI;
using Senparc.Ncf.Repository;
using Senparc.Ncf.Service;
using Senparc.Xncf.AIKernel.Domain.Models;
using Senparc.Xncf.AIKernel.OHS.Local.PL;
using Senparc.Xncf.AIKernel.Models;

namespace Senparc.Xncf.AIKernel.Domain.Services;

/// <summary>
/// Persists validated Artifact-to-AIModel proposals before publication.
/// </summary>
public sealed class FineTuningModelProposalService : ServiceBase<AIFineTuningModelProposal>
{
    private readonly FineTuningDatasetProposalService _datasetProposals;
    private readonly AIModelService _aiModels;
    private readonly FineTuningModelPublishPolicy _publishPolicy;

    public FineTuningModelProposalService(
        IRepositoryBase<AIFineTuningModelProposal> repository,
        IServiceProvider serviceProvider,
        FineTuningDatasetProposalService datasetProposals,
        AIModelService aiModels,
        FineTuningModelPublishPolicy publishPolicy)
        : base(repository, serviceProvider)
    {
        _datasetProposals = datasetProposals;
        _aiModels = aiModels;
        _publishPolicy = publishPolicy;
    }

    /// <summary>
    /// Creates a Model Proposal only when its Dataset Proposal is approved and the Artifact is publishable.
    /// </summary>
    public async Task<AIFineTuningModelProposal> CreateAsync(
        AIFineTuningModelProposal proposal,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(proposal);
        cancellationToken.ThrowIfCancellationRequested();
        if (proposal.TenantId < 0 || proposal.OwnerId <= 0)
            throw new InvalidOperationException("Model Proposal requires tenant and owner binding.");
        var dataset = await _datasetProposals.GetOwnedAsync(
            proposal.OwnerId, proposal.DatasetProposalId, cancellationToken).ConfigureAwait(false);
        if (dataset == null || !string.Equals(dataset.ApprovalState, "Approved", StringComparison.Ordinal))
            throw new InvalidOperationException("The Dataset Proposal must be approved before Model Proposal creation.");
        if (!string.Equals(dataset.WorkerAlias, proposal.WorkerAlias, StringComparison.Ordinal)
            || !string.Equals(dataset.JobExternalId, proposal.JobExternalId, StringComparison.Ordinal)
            || !string.Equals(dataset.ChangeSetId, proposal.ChangeSetId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "The Model Proposal Worker, Job, and ChangeSet bindings must match the approved Dataset Proposal.");
        }
        if (string.IsNullOrWhiteSpace(proposal.BaseModelFingerprint)
            || string.IsNullOrWhiteSpace(proposal.ArtifactSha256))
            throw new InvalidOperationException("A publishable Artifact requires immutable fingerprints.");

        var duplicate = await GetObjectAsync(item =>
            item.ProposalKey == proposal.ProposalKey && item.OwnerId == proposal.OwnerId)
            .ConfigureAwait(false);
        if (duplicate != null)
            throw new InvalidOperationException("The Model Proposal key already exists for this owner.");

        await SaveObjectAsync(proposal).ConfigureAwait(false);
        return proposal;
    }

    /// <summary>
    /// Lists Model Proposals in the current tenant for one owner.
    /// </summary>
    public async Task<List<AIFineTuningModelProposal>> GetOwnedListAsync(
        int ownerId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var items = await GetFullListAsync(item => item.OwnerId == ownerId).ConfigureAwait(false);
        return items.OrderByDescending(item => item.Id).ToList();
    }

    /// <summary>Lists Model Proposals awaiting an independent reviewer in the current tenant.</summary>
    public async Task<List<AIFineTuningModelProposal>> GetPendingApprovalListAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var items = await GetFullListAsync(
                item => item.ApprovalState == "AwaitingApproval")
            .ConfigureAwait(false);
        return items.OrderByDescending(item => item.Id).ToList();
    }

    /// <summary>
    /// Loads one Model Proposal in the current tenant and owner scope.
    /// </summary>
    public Task<AIFineTuningModelProposal?> GetOwnedAsync(
        int ownerId,
        int id,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return GetObjectAsync(item => item.Id == id && item.OwnerId == ownerId);
    }

    /// <summary>
    /// Loads one Model Proposal through explicit tenant and owner boundaries.
    /// </summary>
    public Task<AIFineTuningModelProposal?> GetOwnedAsync(
        int tenantId,
        int ownerId,
        int id,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return GetObjectAsync(item =>
            item.Id == id
            && item.TenantId == tenantId
            && item.OwnerId == ownerId);
    }

    /// <summary>
    /// Approves one owner-scoped Model Proposal.
    /// </summary>
    public async Task<AIFineTuningModelProposal> ApproveAsync(
        int ownerId,
        int id,
        CancellationToken cancellationToken = default)
    {
        var proposal = await GetObjectAsync(item => item.Id == id && item.OwnerId == ownerId)
            .ConfigureAwait(false)
            ?? throw new InvalidOperationException("The Model Proposal does not exist in the current owner scope.");
        proposal.Approve(ownerId, DateTime.UtcNow);
        await SaveObjectAsync(proposal).ConfigureAwait(false);
        return proposal;
    }

    /// <summary>Approves a Model Proposal as an independent current-tenant reviewer.</summary>
    public async Task<AIFineTuningModelProposal> ApproveForReviewerAsync(
        int reviewerId,
        int id,
        CancellationToken cancellationToken = default)
    {
        if (reviewerId <= 0)
            throw new ArgumentOutOfRangeException(nameof(reviewerId));
        var proposal = await GetObjectAsync(item => item.Id == id)
            .ConfigureAwait(false)
            ?? throw new InvalidOperationException("The Model Proposal does not exist in the current tenant.");
        proposal.Approve(reviewerId, DateTime.UtcNow);
        await SaveObjectAsync(proposal).ConfigureAwait(false);
        return proposal;
    }

    /// <summary>
    /// Creates a hidden AIModel draft from an approved Model Proposal.
    /// </summary>
    public async Task<AIFineTuningModelProposal> CreateAIModelDraftAsync(
        int ownerId,
        int id,
        CancellationToken cancellationToken = default)
    {
        var proposal = await GetObjectAsync(item => item.Id == id && item.OwnerId == ownerId)
            .ConfigureAwait(false)
            ?? throw new InvalidOperationException("The Model Proposal does not exist in the current owner scope.");
        if (!Enum.TryParse<AiPlatform>(proposal.AiPlatform, true, out var platform)
            || !Enum.TryParse<ConfigModelType>(proposal.ConfigModelType, true, out var modelType))
        {
            throw new InvalidOperationException("The Model Proposal contains unsupported AIModel metadata.");
        }

        var existing = await _aiModels.GetObjectAsync(item => item.Alias == proposal.ModelAlias)
            .ConfigureAwait(false);

        var draft = await _aiModels.AddDraftAsync(new AIModel_CreateOrEditRequest
        {
            Alias = proposal.ModelAlias,
            ModelId = proposal.ModelId,
            Endpoint = proposal.Endpoint,
            AiPlatform = platform,
            ConfigModelType = modelType,
            CapabilityProfileJson = proposal.CapabilityProfileJson,
            OrganizationId = "",
            ApiKey = "",
            ApiVersion = "",
            Note = $"Fine-Tuning Model Proposal {proposal.ProposalKey}",
            MaxToken = 0,
            Show = false,
            IsShared = false
        }).ConfigureAwait(false);

        proposal.AttachAIModelDraft(
            draft.Id,
            existing?.Id,
            existing?.Show == true);
        await SaveObjectAsync(proposal).ConfigureAwait(false);
        return proposal;
    }

    /// <summary>
    /// Publishes a hidden AIModel draft only after Runtime and Canary policy approval.
    /// </summary>
    public async Task<AIFineTuningModelProposal> PublishAsync(
        int ownerId,
        int id,
        FineTuningInferenceRuntimeDescriptor runtime,
        string runtimeProfileAlias,
        bool canaryConfigured,
        CancellationToken cancellationToken = default)
    {
        var proposal = await GetObjectAsync(item => item.Id == id && item.OwnerId == ownerId)
            .ConfigureAwait(false)
            ?? throw new InvalidOperationException("The Model Proposal does not exist in the current owner scope.");
        var decision = _publishPolicy.Evaluate(proposal, runtime, canaryConfigured);
        if (!decision.Allowed)
            throw new InvalidOperationException($"{decision.DecisionCode}: {decision.Reason}");

        var model = await _aiModels.GetObjectAsync(item => item.Id == proposal.AIModelId!.Value)
            .ConfigureAwait(false)
            ?? throw new InvalidOperationException("The AIModel draft does not exist.");
        // Validate all new-version metadata before changing the currently visible model.
        proposal.BindRuntimeProfile(runtimeProfileAlias);
        model.BindRuntimeEndpoint(runtime.Endpoint);
        model.BindRuntimeProfile(runtimeProfileAlias);
        AIModel? previousModel = null;
        proposal.MarkPublished(DateTime.UtcNow);
        await Senparc.Ncf.Service.ServiceBase.ResilientTransaction.New(BaseData.BaseDB.BaseDataContext)
            .ExecuteAsync(async () =>
            {
                if (proposal.PreviousAIModelId.HasValue)
                {
                    previousModel = await _aiModels.GetObjectAsync(
                        item => item.Id == proposal.PreviousAIModelId.Value).ConfigureAwait(false);
                    if (previousModel != null)
                    {
                        previousModel.SwitchShow(false);
                        await _aiModels.SaveObjectAsync(previousModel).ConfigureAwait(false);
                    }
                }

                model.SwitchShow(true);
                await _aiModels.SaveObjectAsync(model).ConfigureAwait(false);
                await SaveObjectAsync(proposal).ConfigureAwait(false);
            }).ConfigureAwait(false);
        return proposal;
    }

    /// <summary>
    /// Hides a published AIModel and records a rollback state.
    /// </summary>
    public async Task<AIFineTuningModelProposal> RollbackAsync(
        int ownerId,
        int id,
        CancellationToken cancellationToken = default)
    {
        var proposal = await GetObjectAsync(item => item.Id == id && item.OwnerId == ownerId)
            .ConfigureAwait(false)
            ?? throw new InvalidOperationException("The Model Proposal does not exist in the current owner scope.");
        if (!proposal.AIModelId.HasValue
            || !string.Equals(proposal.PublishState, "Published", StringComparison.Ordinal))
            throw new InvalidOperationException("Only a published Model Proposal can be rolled back.");

        var model = await _aiModels.GetObjectAsync(item => item.Id == proposal.AIModelId.Value)
            .ConfigureAwait(false)
            ?? throw new InvalidOperationException("The published AIModel does not exist.");
        proposal.MarkRolledBack();
        await Senparc.Ncf.Service.ServiceBase.ResilientTransaction.New(BaseData.BaseDB.BaseDataContext)
            .ExecuteAsync(async () =>
            {
                model.SwitchShow(false);
                await _aiModels.SaveObjectAsync(model).ConfigureAwait(false);
                if (proposal.PreviousAIModelId.HasValue && proposal.PreviousAIModelWasVisible)
                {
                    var previousModel = await _aiModels.GetObjectAsync(
                        item => item.Id == proposal.PreviousAIModelId.Value).ConfigureAwait(false);
                    if (previousModel != null)
                    {
                        previousModel.SwitchShow(true);
                        await _aiModels.SaveObjectAsync(previousModel).ConfigureAwait(false);
                    }
                }

                await SaveObjectAsync(proposal).ConfigureAwait(false);
            }).ConfigureAwait(false);
        return proposal;
    }
}

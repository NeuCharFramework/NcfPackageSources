/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: FineTuningDatasetProposalService.cs
    File description: Tenant/owner-scoped Dataset Proposal persistence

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
using Senparc.Ncf.Repository;
using Senparc.Ncf.Service;
using Senparc.Xncf.AIKernel.Models;

namespace Senparc.Xncf.AIKernel.Domain.Services;

/// <summary>
/// Persists Dataset Proposal metadata without storing raw JSONL in the database.
/// </summary>
public sealed class FineTuningDatasetProposalService : ServiceBase<AIFineTuningDatasetProposal>
{
    public FineTuningDatasetProposalService(
        IRepositoryBase<AIFineTuningDatasetProposal> repository,
        IServiceProvider serviceProvider)
        : base(repository, serviceProvider)
    {
    }

    /// <summary>
    /// Creates one proposal in the caller's current tenant scope.
    /// </summary>
    public async Task<AIFineTuningDatasetProposal> CreateAsync(
        AIFineTuningDatasetProposal proposal,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(proposal);
        cancellationToken.ThrowIfCancellationRequested();
        if (proposal.TenantId < 0 || proposal.OwnerId <= 0)
            throw new InvalidOperationException("Dataset Proposal requires tenant and owner binding.");
        if (string.IsNullOrWhiteSpace(proposal.ProposalKey))
            throw new InvalidOperationException("Dataset Proposal key is required.");

        var duplicate = await GetObjectAsync(item =>
            item.ProposalKey == proposal.ProposalKey
            && item.OwnerId == proposal.OwnerId).ConfigureAwait(false);
        if (duplicate != null)
            throw new InvalidOperationException("The Dataset Proposal key already exists for this owner.");

        await SaveObjectAsync(proposal).ConfigureAwait(false);
        return proposal;
    }

    /// <summary>
    /// Loads one proposal only when it belongs to the requested owner.
    /// </summary>
    public Task<AIFineTuningDatasetProposal?> GetOwnedAsync(
        int ownerId,
        int id,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return GetObjectAsync(item => item.Id == id && item.OwnerId == ownerId);
    }

    /// <summary>
    /// Lists proposals in the current tenant for one owner.
    /// </summary>
    public async Task<List<AIFineTuningDatasetProposal>> GetOwnedListAsync(
        int ownerId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var proposals = await GetFullListAsync(item => item.OwnerId == ownerId).ConfigureAwait(false);
        return proposals.OrderByDescending(item => item.Id).ToList();
    }

    /// <summary>Lists proposals awaiting an independent reviewer in the current tenant.</summary>
    public async Task<List<AIFineTuningDatasetProposal>> GetPendingApprovalListAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var proposals = await GetFullListAsync(
                item => item.ApprovalState == "AwaitingApproval")
            .ConfigureAwait(false);
        return proposals.OrderByDescending(item => item.Id).ToList();
    }

    /// <summary>
    /// Approves one owner-scoped proposal after the caller has reviewed its evidence.
    /// </summary>
    public async Task<AIFineTuningDatasetProposal> ApproveAsync(
        int ownerId,
        int id,
        CancellationToken cancellationToken = default)
    {
        var proposal = await GetOwnedAsync(ownerId, id, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("The Dataset Proposal does not exist in the current owner scope.");
        proposal.Approve(ownerId, DateTime.UtcNow);
        await SaveObjectAsync(proposal).ConfigureAwait(false);
        return proposal;
    }

    /// <summary>Approves a proposal as an independent current-tenant reviewer.</summary>
    public async Task<AIFineTuningDatasetProposal> ApproveForReviewerAsync(
        int reviewerId,
        int id,
        CancellationToken cancellationToken = default)
    {
        if (reviewerId <= 0)
            throw new ArgumentOutOfRangeException(nameof(reviewerId));
        var proposal = await GetObjectAsync(item => item.Id == id)
            .ConfigureAwait(false)
            ?? throw new InvalidOperationException("The Dataset Proposal does not exist in the current tenant.");
        proposal.Approve(reviewerId, DateTime.UtcNow);
        await SaveObjectAsync(proposal).ConfigureAwait(false);
        return proposal;
    }

    /// <summary>
    /// Rejects one owner-scoped proposal while preserving its audit metadata.
    /// </summary>
    public async Task<AIFineTuningDatasetProposal> RejectAsync(
        int ownerId,
        int id,
        CancellationToken cancellationToken = default)
    {
        var proposal = await GetOwnedAsync(ownerId, id, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("The Dataset Proposal does not exist in the current owner scope.");
        proposal.Reject();
        await SaveObjectAsync(proposal).ConfigureAwait(false);
        return proposal;
    }

    /// <summary>
    /// Moves an approved Proposal into the durable submitting state.
    /// </summary>
    public async Task<AIFineTuningDatasetProposal> BeginTrainingSubmissionAsync(
        int ownerId,
        int id,
        CancellationToken cancellationToken = default)
    {
        var proposal = await GetOwnedAsync(ownerId, id, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("The Dataset Proposal does not exist in the current owner scope.");
        proposal.BeginTrainingSubmission();
        await SaveObjectAsync(proposal).ConfigureAwait(false);
        return proposal;
    }

    /// <summary>
    /// Binds a Worker Job or records a bounded submission failure.
    /// </summary>
    public async Task<AIFineTuningDatasetProposal> UpdateTrainingSubmissionAsync(
        int ownerId,
        int id,
        Action<AIFineTuningDatasetProposal> update,
        CancellationToken cancellationToken = default)
    {
        var proposal = await GetOwnedAsync(ownerId, id, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("The Dataset Proposal does not exist in the current owner scope.");
        update(proposal);
        await SaveObjectAsync(proposal).ConfigureAwait(false);
        return proposal;
    }
}

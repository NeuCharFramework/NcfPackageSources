/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: FineTuningRuntimeReconciliationService.cs
    File description: Bounded Runtime registry consistency detection

    Created by: Senparc - 20261202

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

#nullable enable
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Senparc.Ncf.Repository;
using Senparc.Ncf.Service;
using Senparc.Xncf.AIKernel.Models;

namespace Senparc.Xncf.AIKernel.Domain.Services;

public sealed record FineTuningRuntimeReconciliationResult(
    int Scanned,
    int Healthy,
    int ExpiredLeases,
    int ReconciliationRequired);

/// <summary>
/// Detects cross-entity Runtime/Proposal/AIModel inconsistencies without auto-publishing or hiding models.
/// </summary>
public sealed class FineTuningRuntimeReconciliationService
    : ServiceBase<AIFineTuningRuntimeDeployment>
{
    private readonly FineTuningModelProposalService _modelProposals;
    private readonly AIModelService _aiModels;

    public FineTuningRuntimeReconciliationService(
        IRepositoryBase<AIFineTuningRuntimeDeployment> repository,
        FineTuningModelProposalService modelProposals,
        AIModelService aiModels,
        IServiceProvider serviceProvider)
        : base(repository, serviceProvider)
    {
        _modelProposals = modelProposals;
        _aiModels = aiModels;
    }

    public async Task<FineTuningRuntimeReconciliationResult> ReconcileAsync(
        int tenantId,
        int ownerId,
        int maxItems = 100,
        CancellationToken cancellationToken = default)
    {
        if (tenantId <= 0 || ownerId <= 0 || maxItems is < 1 or > 1000)
            throw new ArgumentOutOfRangeException(nameof(maxItems));

        var deployments = (await GetFullListAsync(item =>
                    item.TenantId == tenantId && item.OwnerId == ownerId)
                .ConfigureAwait(false))
            .OrderBy(item => item.Id)
            .Take(maxItems)
            .ToList();
        var expired = 0;
        var inconsistent = 0;
        var healthy = 0;

        foreach (var deployment in deployments)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var beforeState = deployment.State;
            deployment.ExpireLease();
            if (!string.Equals(beforeState, deployment.State, StringComparison.Ordinal))
            {
                expired++;
                await SaveObjectAsync(deployment).ConfigureAwait(false);
                continue;
            }

            var proposal = await _modelProposals.GetOwnedAsync(
                    tenantId,
                    ownerId, deployment.ModelProposalId, cancellationToken)
                .ConfigureAwait(false);
            var model = proposal?.AIModelId is { } modelId
                ? await _aiModels.GetObjectAsync(item => item.Id == modelId).ConfigureAwait(false)
                : null;
            var proposalPublished = string.Equals(
                proposal?.PublishState, "Published", StringComparison.Ordinal);
            var deploymentPublished = string.Equals(
                deployment.State, "Published", StringComparison.Ordinal);
            var modelVisible = model?.Show == true;

            if (proposal == null
                || proposalPublished != deploymentPublished
                || (deploymentPublished && !modelVisible))
            {
                deployment.MarkReconciliationRequired(
                    proposal == null ? "proposal-missing" :
                    deploymentPublished && !modelVisible ? "published-model-hidden" :
                    "proposal-runtime-state-mismatch");
                await SaveObjectAsync(deployment).ConfigureAwait(false);
                inconsistent++;
                continue;
            }

            healthy++;
        }

        return new FineTuningRuntimeReconciliationResult(
            deployments.Count, healthy, expired, inconsistent);
    }
}

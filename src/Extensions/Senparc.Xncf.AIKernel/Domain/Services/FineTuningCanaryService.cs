/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: FineTuningCanaryService.cs
    File description: Owner-scoped durable inference Canary evidence

    Created by: Senparc - 20261202

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

#nullable enable
using System;
using System.Threading;
using System.Threading.Tasks;
using Senparc.Ncf.Repository;
using Senparc.Ncf.Service;
using Senparc.Xncf.AIKernel.Models;

namespace Senparc.Xncf.AIKernel.Domain.Services;

/// <summary>
/// Persists bounded Canary evidence for Model Proposal publication.
/// </summary>
public sealed class FineTuningCanaryService : ServiceBase<AIFineTuningCanaryRun>
{
    public FineTuningCanaryService(
        IRepositoryBase<AIFineTuningCanaryRun> repository,
        IServiceProvider serviceProvider)
        : base(repository, serviceProvider)
    {
    }

    /// <summary>
    /// Starts a Canary record in the current tenant and owner scope.
    /// </summary>
    public async Task<AIFineTuningCanaryRun> StartAsync(
        int tenantId,
        int ownerId,
        int modelProposalId,
        FineTuningInferenceRuntimeDescriptor runtime,
        CancellationToken cancellationToken = default)
    {
        if (ownerId <= 0 || modelProposalId <= 0 || runtime == null)
            throw new InvalidOperationException("Canary scope and Runtime metadata are required.");
        var run = new AIFineTuningCanaryRun(
            modelProposalId,
            tenantId,
            ownerId,
            runtime.RuntimeId,
            runtime.ModelId,
            runtime.BaseModelFingerprint,
            DateTime.UtcNow);
        await SaveObjectAsync(run).ConfigureAwait(false);
        return run;
    }

    /// <summary>
    /// Completes a Canary record only for its original owner.
    /// </summary>
    public async Task<AIFineTuningCanaryRun> CompleteAsync(
        int ownerId,
        int id,
        bool succeeded,
        int requestCount,
        int successCount,
        int failureCount,
        int maxResponseMilliseconds,
        string errorCode = "",
        CancellationToken cancellationToken = default)
    {
        var run = await GetObjectAsync(item => item.Id == id && item.OwnerId == ownerId)
            .ConfigureAwait(false)
            ?? throw new InvalidOperationException("The Canary record does not exist in the current owner scope.");
        run.Complete(succeeded, requestCount, successCount, failureCount,
            maxResponseMilliseconds, DateTime.UtcNow, errorCode);
        await SaveObjectAsync(run).ConfigureAwait(false);
        return run;
    }
}

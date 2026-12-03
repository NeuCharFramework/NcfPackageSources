/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: FineTuningRuntimeRegistryService.cs
    File description: Tenant/owner-scoped durable inference Runtime registry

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
using Microsoft.EntityFrameworkCore;
using Senparc.Ncf.Repository;
using Senparc.Ncf.Service;
using Senparc.Xncf.AIKernel.Models;

namespace Senparc.Xncf.AIKernel.Domain.Services;

/// <summary>
/// Persists Runtime deployment evidence without storing endpoint credentials.
/// </summary>
public sealed class FineTuningRuntimeRegistryService : ServiceBase<AIFineTuningRuntimeDeployment>
{
    public FineTuningRuntimeRegistryService(
        IRepositoryBase<AIFineTuningRuntimeDeployment> repository,
        IServiceProvider serviceProvider)
        : base(repository, serviceProvider)
    {
    }

    public async Task<AIFineTuningRuntimeDeployment> RecordProbeAsync(
        int tenantId,
        int ownerId,
        int modelProposalId,
        string runtimeAlias,
        FineTuningInferenceRuntimeDescriptor runtime,
        CancellationToken cancellationToken = default)
    {
        if (ownerId <= 0 || modelProposalId <= 0 || string.IsNullOrWhiteSpace(runtimeAlias))
            throw new InvalidOperationException("Runtime registry scope is invalid.");

        var deployment = await GetObjectAsync(item =>
                item.TenantId == tenantId
                && item.OwnerId == ownerId
                && item.ModelProposalId == modelProposalId
                && item.RuntimeAlias == runtimeAlias)
            .ConfigureAwait(false);
        if (deployment != null)
        {
            deployment.RefreshProbe(runtime);
            await SaveObjectAsync(deployment).ConfigureAwait(false);
            return deployment;
        }

        deployment = new AIFineTuningRuntimeDeployment(
            modelProposalId, tenantId, ownerId, runtimeAlias, runtime);
        await SaveObjectAsync(deployment).ConfigureAwait(false);
        return deployment;
    }

    public async Task<AIFineTuningRuntimeDeployment> RecordCanaryAsync(
        int tenantId,
        int ownerId,
        int id,
        string leaseToken,
        bool succeeded,
        string errorCode = "",
        CancellationToken cancellationToken = default)
    {
        var deployment = await GetObjectAsync(item =>
                item.Id == id && item.TenantId == tenantId && item.OwnerId == ownerId)
            .ConfigureAwait(false)
            ?? throw new InvalidOperationException("The Runtime deployment is not in the current owner scope.");
        if (!deployment.HasActiveLease(leaseToken, DateTime.UtcNow))
            throw new InvalidOperationException("The Runtime deployment lease is missing or expired.");
        deployment.RecordCanary(succeeded, errorCode);
        await SaveObjectAsync(deployment).ConfigureAwait(false);
        return deployment;
    }

    public async Task<AIFineTuningRuntimeDeployment> MarkPublishedAsync(
        int tenantId,
        int ownerId,
        int modelProposalId,
        string leaseToken,
        CancellationToken cancellationToken = default)
    {
        var deployment = await GetObjectAsync(item =>
                item.TenantId == tenantId
                && item.OwnerId == ownerId
                && item.ModelProposalId == modelProposalId)
            .ConfigureAwait(false)
            ?? throw new InvalidOperationException("The Runtime deployment does not exist.");
        if (!deployment.HasActiveLease(leaseToken, DateTime.UtcNow))
            throw new InvalidOperationException("The Runtime deployment lease is missing or expired.");
        deployment.MarkPublished();
        await SaveObjectAsync(deployment).ConfigureAwait(false);
        return deployment;
    }

    /// <summary>
    /// Atomically acquires a short-lived publish lease across NCF instances.
    /// </summary>
    public async Task<AIFineTuningRuntimeDeployment?> TryAcquireLeaseAsync(
        int tenantId,
        int ownerId,
        int id,
        string leaseToken,
        TimeSpan duration,
        CancellationToken cancellationToken = default)
    {
        if (tenantId <= 0 || ownerId <= 0 || id <= 0 || string.IsNullOrWhiteSpace(leaseToken)
            || leaseToken.Length > 128 || duration <= TimeSpan.Zero)
            throw new InvalidOperationException("Runtime deployment lease parameters are invalid.");

        var now = DateTime.UtcNow;
        var expires = now.Add(duration);
        var context = BaseData.BaseDB.BaseDataContext;
        var affected = await context.Set<AIFineTuningRuntimeDeployment>()
            .Where(item => item.Id == id
                && item.TenantId == tenantId
                && item.OwnerId == ownerId
                && item.State != "Published"
                && (item.LeaseExpiresUtc == null || item.LeaseExpiresUtc <= now))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(item => item.LeaseToken, leaseToken)
                .SetProperty(item => item.LeaseExpiresUtc, expires)
                .SetProperty(item => item.State, "Leased"), cancellationToken)
            .ConfigureAwait(false);
        if (affected != 1)
            return null;

        return await GetObjectAsync(item =>
                item.Id == id && item.TenantId == tenantId && item.OwnerId == ownerId
                && item.LeaseToken == leaseToken)
            .ConfigureAwait(false);
    }

    public async Task<AIFineTuningRuntimeDeployment> MarkRolledBackAsync(
        int tenantId,
        int ownerId,
        int modelProposalId,
        string errorCode = "",
        CancellationToken cancellationToken = default)
    {
        var deployment = await GetObjectAsync(item =>
                item.TenantId == tenantId
                && item.OwnerId == ownerId
                && item.ModelProposalId == modelProposalId)
            .ConfigureAwait(false)
            ?? throw new InvalidOperationException("The Runtime deployment does not exist.");
        deployment.MarkRolledBack(errorCode);
        await SaveObjectAsync(deployment).ConfigureAwait(false);
        return deployment;
    }
}

/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: FineTuningWorkerConfigurationProvider.cs
    File description: Related implementation.

    Created by: Senparc - 20261009

    Modified by: Senparc - 20261009
    Change description: v0.16.4 Updated module behavior and related support.

    Modified by: Senparc - 20261103
    Change description: v0.17.0 enhance Agent Studio, group configuration, and task management interactions

    Modified by: Senparc - 20261106
    Change description: Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.17.4 Localized AI fine-tuning and monitoring surfaces

    Modified by: Senparc - 20261127
    Change description: v0.17.4.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 fix: revert Senparc.AI version to 0.27.4 and enhance JSON action extraction

----------------------------------------------------------------*/

#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Senparc.Ncf.Core.Exceptions;
using Senparc.Xncf.AIKernel.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.AIKernel.Models;

namespace Senparc.Xncf.AIKernel.Domain.Services;

public sealed record FineTuningWorkerConfiguration(string Alias, Uri Endpoint, string ApiKey, int RequestTimeoutSeconds);

public interface IFineTuningWorkerConfigurationProvider
{
    Task<FineTuningWorkerConfiguration> GetAsync(string workerAlias, CancellationToken cancellationToken = default);
    Task<List<AIFineTuningWorkerDto>> GetWorkersAsync(CancellationToken cancellationToken = default);
}

public sealed class FineTuningWorkerConfigurationProvider : IFineTuningWorkerConfigurationProvider
{
    private readonly AIFineTuningWorkerService _workerService;
    private readonly FineTuningSecretStore _secrets;
    private readonly FineTuningWorkerOptions _options;

    /// <summary>
    /// Initializes Worker configuration resolution from persistence, secrets, and options.
    /// </summary>
    /// <param name="workerService">The Worker persistence service.</param>
    /// <param name="secrets">The secret store.</param>
    /// <param name="options">The Worker options.</param>
    public FineTuningWorkerConfigurationProvider(AIFineTuningWorkerService workerService,
        FineTuningSecretStore secrets, IOptions<FineTuningWorkerOptions> options)
    {
        _workerService = workerService;
        _secrets = secrets;
        _options = options.Value;
    }

    /// <summary>Resolves one enabled Worker endpoint, secret, and timeout configuration.</summary>
    /// <param name="workerAlias">The Worker alias.</param>
    /// <param name="cancellationToken">Token used to cancel lookup.</param>
    /// <returns>The validated Worker configuration.</returns>
    public async Task<FineTuningWorkerConfiguration> GetAsync(string workerAlias, CancellationToken cancellationToken = default)
    {
        var worker = await _workerService.GetEnabledAsync(workerAlias, cancellationToken).ConfigureAwait(false);
        var endpoint = _options.GetValidatedEndpoint(worker.Alias, worker.Endpoint, worker.RequestTimeoutSeconds);
        return new FineTuningWorkerConfiguration(worker.Alias, endpoint, _secrets.Resolve(_options, worker.Alias),
            worker.RequestTimeoutSeconds);
    }

    /// <summary>Lists persisted Workers and annotates configured-secret availability.</summary>
    /// <param name="cancellationToken">Token used to cancel lookup.</param>
    /// <returns>Worker DTOs with secret-path metadata.</returns>
    public async Task<List<AIFineTuningWorkerDto>> GetWorkersAsync(CancellationToken cancellationToken = default)
    {
        var aliases = _options.ConfiguredWorkerAliases.Concat(_secrets.ListConfiguredAliases());
        var workers = await _workerService.GetListAsync(aliases, cancellationToken).ConfigureAwait(false);
        foreach (var worker in workers)
        {
            try
            {
                worker.SecretPath = _secrets.PathFor(worker.Alias);
            }
            catch (NcfExceptionBase)
            {
                worker.SecretPath = "";
            }
        }

        return workers;
    }
}

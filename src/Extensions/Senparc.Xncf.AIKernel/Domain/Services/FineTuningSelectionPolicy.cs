/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: FineTuningSelectionPolicy.cs
    File description: Worker and base-model selection policy for fine-tuning jobs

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
using Senparc.Ncf.Core.Exceptions;
using Senparc.Xncf.AIKernel.Domain.Models.FineTuning;
using Senparc.Xncf.AIKernel.Domain.Models.DatabaseModel.Dto;

namespace Senparc.Xncf.AIKernel.Domain.Services;

/// <summary>
/// Captures the bounded health and catalog information used by the selection policy.
/// </summary>
public sealed record FineTuningWorkerSelectionCandidate(
    string Alias,
    bool Enabled,
    bool SecretConfigured,
    FineTuningHealth Health,
    IReadOnlyList<FineTuningModel> Models);

/// <summary>
/// Describes manual overrides and tenant policy constraints for one training submission.
/// </summary>
public sealed record FineTuningSelectionRequest(
    string? ManualWorkerAlias,
    string? ManualModelId,
    string Backend,
    string Method,
    int DatasetRows,
    long DatasetBytes,
    IReadOnlyList<string>? AllowedWorkerAliases = null,
    IReadOnlyList<string>? AllowedModelPrefixes = null,
    int MaxQueuedOrActiveJobs = 4);

/// <summary>
/// Returns the selected Worker/model pair and the deterministic policy decision.
/// </summary>
public sealed record FineTuningSelectionResult(
    string WorkerAlias,
    string ModelId,
    string Backend,
    string Method,
    bool ManualOverride,
    string DecisionCode,
    IReadOnlyList<string> RejectedCandidates);

/// <summary>
/// Selects a Worker and base model without allowing model output to bypass infrastructure policy.
/// </summary>
public sealed class FineTuningSelectionPolicy
{
    /// <summary>
    /// Resolves a manual or automatic Worker/model selection.
    /// </summary>
    /// <param name="request">The selection constraints.</param>
    /// <param name="candidates">The already-fetched Worker health and model candidates.</param>
    /// <returns>A deterministic selection result.</returns>
    /// <exception cref="NcfExceptionBase">Thrown when no permitted candidate exists.</exception>
    public FineTuningSelectionResult Resolve(
        FineTuningSelectionRequest request,
        IEnumerable<FineTuningWorkerSelectionCandidate> candidates)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(candidates);
        ValidateRequest(request);

        var allowedWorkers = ToSet(request.AllowedWorkerAliases);
        var allowedModels = request.AllowedModelPrefixes?
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Select(item => item.Trim())
            .ToArray() ?? Array.Empty<string>();
        var rejected = new List<string>();
        var eligible = new List<(FineTuningWorkerSelectionCandidate Worker, FineTuningModel Model, int Load)>();

        foreach (var worker in candidates.OrderBy(item => item.Alias, StringComparer.OrdinalIgnoreCase))
        {
            if (allowedWorkers.Count > 0 && !allowedWorkers.Contains(worker.Alias))
            {
                rejected.Add($"{worker.Alias}:not-allowlisted");
                continue;
            }
            if (!worker.Enabled || !worker.SecretConfigured)
            {
                rejected.Add($"{worker.Alias}:disabled-or-secret-missing");
                continue;
            }
            if (!string.Equals(worker.Health.Status, "ok", StringComparison.OrdinalIgnoreCase))
            {
                rejected.Add($"{worker.Alias}:unhealthy");
                continue;
            }
            if (worker.Health.ActiveJobs + worker.Health.QueuedJobs > request.MaxQueuedOrActiveJobs)
            {
                rejected.Add($"{worker.Alias}:load-limit");
                continue;
            }

            var capability = worker.Health.Capabilities.FirstOrDefault(item =>
                string.Equals(item.Backend, request.Backend, StringComparison.OrdinalIgnoreCase)
                && item.Available
                && item.Methods.Contains(request.Method, StringComparer.OrdinalIgnoreCase));
            if (capability == null)
            {
                rejected.Add($"{worker.Alias}:capability-mismatch");
                continue;
            }

            foreach (var model in worker.Models.OrderBy(item => item.Id, StringComparer.Ordinal))
            {
                if (allowedModels.Length > 0
                    && !allowedModels.Any(prefix =>
                        model.Id.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }
                if (!model.Backends.Any(item =>
                        string.Equals(item, request.Backend, StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }
                if (!string.IsNullOrWhiteSpace(request.ManualModelId)
                    && !string.Equals(model.Id, request.ManualModelId, StringComparison.Ordinal)
                    && !model.Id.EndsWith("/" + request.ManualModelId, StringComparison.Ordinal))
                {
                    continue;
                }
                eligible.Add((worker, model, worker.Health.ActiveJobs + worker.Health.QueuedJobs));
            }
        }

        if (!string.IsNullOrWhiteSpace(request.ManualWorkerAlias))
        {
            eligible = eligible
                .Where(item => string.Equals(item.Worker.Alias, request.ManualWorkerAlias, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        if (eligible.Count == 0)
        {
            throw new NcfExceptionBase(
                "No Worker/model candidate satisfies the current tenant policy and training requirements.");
        }

        var selected = eligible
            .OrderBy(item => item.Load)
            .ThenBy(item => item.Worker.Alias, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.Model.Id, StringComparer.Ordinal)
            .First();
        var manual = !string.IsNullOrWhiteSpace(request.ManualWorkerAlias)
            || !string.IsNullOrWhiteSpace(request.ManualModelId);
        return new FineTuningSelectionResult(
            selected.Worker.Alias,
            selected.Model.Id,
            request.Backend,
            request.Method,
            manual,
            manual ? "manual-override" : "capability-and-load-match",
            rejected);
    }

    private static void ValidateRequest(FineTuningSelectionRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Backend)
            || string.IsNullOrWhiteSpace(request.Method)
            || request.DatasetRows <= 0
            || request.DatasetBytes <= 0
            || request.MaxQueuedOrActiveJobs < 0)
        {
            throw new NcfExceptionBase("Fine-tuning selection constraints are invalid.");
        }
    }

    private static HashSet<string> ToSet(IReadOnlyList<string>? values) =>
        values is null
            ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            : values.Where(item => !string.IsNullOrWhiteSpace(item))
                .Select(item => item.Trim())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
}

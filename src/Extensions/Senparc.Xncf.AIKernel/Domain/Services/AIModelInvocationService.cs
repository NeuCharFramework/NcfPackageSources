/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: AIModelInvocationService.cs
    File description: Capability-aware AI model selection and invocation.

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
using Senparc.AI.AgentKernel;
using Senparc.AI.Entities;
using Senparc.Xncf.AIKernel.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.AIKernel.Models;

namespace Senparc.Xncf.AIKernel.Domain.Services;

/// <summary>
/// Defines the execution boundary used after a model has been selected.
/// Keeping this boundary separate makes routing testable without contacting a provider.
/// </summary>
public interface IAIModelInvocationExecutor
{
    Task<SenparcKernelAiResult<string>> ExecuteAsync(
        AIModelDto model,
        AIModelInvocationRequest request,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Adapts the existing monitored AIModel execution path to the routed invocation service.
/// </summary>
public sealed class AIModelInvocationExecutor : IAIModelInvocationExecutor
{
    private readonly AIModelService _modelService;
    private readonly AITokenMonitorService _tokenMonitor;

    public AIModelInvocationExecutor(
        AIModelService modelService,
        AITokenMonitorService tokenMonitor)
    {
        _modelService = modelService;
        _tokenMonitor = tokenMonitor;
    }

    /// <inheritdoc />
    public Task<SenparcKernelAiResult<string>> ExecuteAsync(
        AIModelDto model,
        AIModelInvocationRequest request,
        CancellationToken cancellationToken = default)
    {
        return _modelService.RunModelWithMonitorAsync(
            model,
            request.Prompt,
            request.SystemMessage,
            request.Parameters,
            _tokenMonitor,
            progress: null,
            request.Source,
            request.RunId,
            cancellationToken);
    }
}

/// <summary>
/// Defines a routed Chat request. A preferred model is only a selection hint;
/// tenant visibility and capability checks remain server-side.
/// </summary>
public sealed record AIModelRoutedChatRequest(
    string Prompt,
    string? SystemMessage = null,
    int? PreferredModelId = null,
    int MaxTokens = 2000,
    float Temperature = 0.7f,
    string Source = "RoutedChat",
    Guid? RunId = null);

/// <summary>
/// Carries the selected model and route metadata together with the provider result.
/// </summary>
public sealed record AIModelInvocationResult(
    SenparcKernelAiResult<string> Result,
    AIModelRoute Route,
    Guid RunId);

/// <summary>
/// Selects a tenant-visible model and invokes it through the existing monitored path.
/// </summary>
public interface IAIModelInvocationService
{
    Task<AIModelInvocationResult> RunChatAsync(
        AIModelRoutedChatRequest request,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Default capability-aware model invocation service.
/// </summary>
public sealed class AIModelInvocationService : IAIModelInvocationService
{
    private readonly IAIModelRouter _router;
    private readonly IAIModelInvocationExecutor _executor;

    public AIModelInvocationService(
        IAIModelRouter router,
        IAIModelInvocationExecutor executor)
    {
        _router = router;
        _executor = executor;
    }

    /// <inheritdoc />
    public async Task<AIModelInvocationResult> RunChatAsync(
        AIModelRoutedChatRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.Prompt))
            throw new ArgumentException("A prompt is required.", nameof(request));
        if (request.MaxTokens is < 1 or > 1_000_000)
            throw new ArgumentOutOfRangeException(nameof(request), "MaxTokens is outside the allowed range.");
        if (request.Temperature is < 0 or > 2)
            throw new ArgumentOutOfRangeException(nameof(request), "Temperature is outside the allowed range.");

        var route = await _router.ResolveAsync(
            new AIModelRouteRequest(
                AIModelRoutingCapability.Chat,
                request.PreferredModelId),
            cancellationToken).ConfigureAwait(false);

        var runId = request.RunId ?? Guid.NewGuid();
        var executionRequest = new AIModelInvocationRequest(
            request.Prompt,
            request.SystemMessage ?? string.Empty,
            new PromptConfigParameter
            {
                MaxTokens = request.MaxTokens,
                Temperature = request.Temperature,
                TopP = 0.5f
            },
            string.IsNullOrWhiteSpace(request.Source) ? "RoutedChat" : request.Source,
            runId);

        var result = await _executor.ExecuteAsync(
            new AIModelDto(route.Model),
            executionRequest,
            cancellationToken).ConfigureAwait(false);

        return new AIModelInvocationResult(result, route, runId);
    }
}

/// <summary>
/// Internal execution request passed from routing to the monitored model executor.
/// </summary>
public sealed record AIModelInvocationRequest(
    string Prompt,
    string SystemMessage,
    PromptConfigParameter Parameters,
    string Source,
    Guid RunId);

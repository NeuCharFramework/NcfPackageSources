/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: AIModelRouter.cs
    File description: Capability-aware AI model selection.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preivew.1 fix: revert Senparc.AI version to 0.27.4 and enhance JSON action extraction

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Senparc.AI;
using Senparc.Xncf.AIKernel.Domain.Models;
using Senparc.Xncf.AIKernel.Models;

namespace Senparc.Xncf.AIKernel.Domain.Services;

/// <summary>
/// Identifies the capability required by a single model invocation.
/// </summary>
public enum AIModelRoutingCapability
{
    Chat = 1,
    Vision = 2,
    AudioInput = 3,
    SpeechToText = 4,
    TextToSpeech = 5,
    Embedding = 6,
    ToolCalling = 7
}

/// <summary>
/// Describes one capability-aware model selection request.
/// </summary>
public sealed record AIModelRouteRequest(
    AIModelRoutingCapability Capability,
    int? PreferredModelId = null,
    AIInputModality? RequiredInput = null,
    AIOutputModality? RequiredOutput = null,
    AIModelFeature? RequiredFeature = null);

/// <summary>
/// Contains the selected model and the reason it was selected.
/// </summary>
public sealed record AIModelRoute(
    AIModel Model,
    AIModelCapabilityProfile CapabilityProfile,
    string RouteReason);

/// <summary>
/// Selects configured AI models for special capability requests. Ordinary Chat
/// resolution remains on the existing AdminChat path and does not need this service.
/// </summary>
public interface IAIModelRouter
{
    Task<AIModelRoute> ResolveAsync(
        AIModelRouteRequest request,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Database-backed implementation of the capability-aware AI model router.
/// </summary>
public sealed class AIModelRouter : IAIModelRouter
{
    private readonly AIModelService _modelService;
    private readonly ILogger<AIModelRouter> _logger;

    /// <summary>
    /// Initializes the model router.
    /// </summary>
    public AIModelRouter(AIModelService modelService, ILogger<AIModelRouter> logger)
    {
        _modelService = modelService;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<AIModelRoute> ResolveAsync(
        AIModelRouteRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        var models = await _modelService.GetFullListAsync(model => model.Show);
        var candidates = models
            .Select(model => new
            {
                Model = model,
                Profile = AIModelCapabilityProfileResolver.Resolve(model, _logger)
            })
            .Where(item => Matches(item.Profile, request))
            .ToList();

        if (request.PreferredModelId is { } preferredId)
        {
            var preferred = candidates.FirstOrDefault(item => item.Model.Id == preferredId);
            if (preferred != null)
            {
                return new AIModelRoute(
                    preferred.Model,
                    preferred.Profile,
                    "preferred-model");
            }
        }

        var selected = candidates
            .OrderByDescending(item => Score(item.Model, item.Profile, request))
            .ThenBy(item => item.Model.Id)
            .FirstOrDefault();

        if (selected == null)
        {
            throw new InvalidOperationException(
                $"没有找到满足 {request.Capability} 能力的可用 AI 模型。");
        }

        return new AIModelRoute(selected.Model, selected.Profile, "capability-match");
    }

    private static bool Matches(
        AIModelCapabilityProfile profile,
        AIModelRouteRequest request)
    {
        if (request.RequiredInput is { } input && !profile.SupportsInput(input))
            return false;
        if (request.RequiredOutput is { } output && !profile.SupportsOutput(output))
            return false;
        if (request.RequiredFeature is { } feature && !profile.SupportsFeature(feature))
            return false;

        return request.Capability switch
        {
            AIModelRoutingCapability.Chat => profile.SupportsInput(AIInputModality.Text)
                && profile.SupportsOutput(AIOutputModality.Text),
            AIModelRoutingCapability.Vision => profile.SupportsInput(AIInputModality.Image),
            AIModelRoutingCapability.AudioInput => profile.SupportsInput(AIInputModality.Audio),
            AIModelRoutingCapability.SpeechToText => profile.SupportsInput(AIInputModality.Audio)
                && profile.SupportsOutput(AIOutputModality.Text),
            AIModelRoutingCapability.TextToSpeech => profile.SupportsInput(AIInputModality.Text)
                && profile.SupportsOutput(AIOutputModality.Audio),
            AIModelRoutingCapability.Embedding => profile.SupportsOutput(AIOutputModality.Embedding),
            AIModelRoutingCapability.ToolCalling => profile.SupportsFeature(AIModelFeature.ToolCalling),
            _ => false
        };
    }

    private static int Score(
        AIModel model,
        AIModelCapabilityProfile profile,
        AIModelRouteRequest request)
    {
        var score = 0;
        if (request.PreferredModelId == model.Id) score += 1000;

        score += request.Capability switch
        {
            AIModelRoutingCapability.SpeechToText
                when model.ConfigModelType is ConfigModelType.SpeechToText or ConfigModelType.SpeechRecognition => 100,
            AIModelRoutingCapability.TextToSpeech
                when model.ConfigModelType == ConfigModelType.TextToSpeech => 100,
            AIModelRoutingCapability.Embedding
                when model.ConfigModelType == ConfigModelType.TextEmbedding => 100,
            AIModelRoutingCapability.Vision
                when model.ConfigModelType == ConfigModelType.ImageToText => 80,
            AIModelRoutingCapability.Chat
                when model.ConfigModelType == ConfigModelType.Chat => 80,
            _ => 0
        };

        if (request.RequiredFeature is { } feature && profile.SupportsFeature(feature))
            score += 20;
        return score;
    }
}

/// <summary>
/// Resolves explicit capability profiles and conservative defaults for legacy
/// AIModel rows that predate capability-aware routing.
/// </summary>
public static class AIModelCapabilityProfileResolver
{
    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }

    /// <summary>
    /// Returns the persisted profile or a default profile inferred from the legacy
    /// ConfigModelType. Invalid JSON falls back to the legacy inference path.
    /// </summary>
    public static AIModelCapabilityProfile Resolve(
        AIModel model,
        ILogger logger = null)
    {
        if (!string.IsNullOrWhiteSpace(model.CapabilityProfileJson))
        {
            try
            {
                var profile = JsonSerializer.Deserialize<AIModelCapabilityProfile>(
                    model.CapabilityProfileJson,
                    JsonOptions);
                if (profile != null)
                    return profile;
            }
            catch (JsonException exception)
            {
                logger?.LogWarning(
                    exception,
                    "AI model capability profile is invalid; using legacy inference. ModelId={ModelId}",
                    model.Id);
            }
        }

        return Infer(model.ConfigModelType);
    }

    /// <summary>
    /// Infers only capabilities that are safe to derive from the legacy primary type.
    /// Provider-specific multimodal and tool support must be declared explicitly.
    /// </summary>
    public static AIModelCapabilityProfile Infer(ConfigModelType type) =>
        type switch
        {
            ConfigModelType.Chat or ConfigModelType.TextCompletion =>
                Profile([AIInputModality.Text], [AIOutputModality.Text]),
            ConfigModelType.ImageToText =>
                Profile([AIInputModality.Image], [AIOutputModality.Text]),
            ConfigModelType.TextToImage =>
                Profile([AIInputModality.Text], [AIOutputModality.Image]),
            ConfigModelType.TextToSpeech =>
                Profile([AIInputModality.Text], [AIOutputModality.Audio]),
            ConfigModelType.SpeechToText or ConfigModelType.SpeechRecognition =>
                Profile([AIInputModality.Audio], [AIOutputModality.Text],
                    [AIModelFeature.AudioTranscription]),
            ConfigModelType.TextEmbedding =>
                Profile([AIInputModality.Text], [AIOutputModality.Embedding]),
            _ => new AIModelCapabilityProfile()
        };

    private static AIModelCapabilityProfile Profile(
        IReadOnlyList<AIInputModality> inputs,
        IReadOnlyList<AIOutputModality> outputs,
        IReadOnlyList<AIModelFeature> features = null) =>
        new()
        {
            InputModalities = inputs,
            OutputModalities = outputs,
            Features = features ?? Array.Empty<AIModelFeature>()
        };
}

/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: FineTuningInferenceRuntimeClient.cs
    File description: Authenticated inference runtime health probe

    Created by: Senparc - 20261202

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

#nullable enable
using System;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Senparc.Ncf.Core.Exceptions;

namespace Senparc.Xncf.AIKernel.Domain.Services;

/// <summary>
/// Probes an independent inference Runtime without loading model code in the NCF process.
/// </summary>
public sealed class FineTuningInferenceRuntimeClient
{
    private readonly HttpClient _http;

    public FineTuningInferenceRuntimeClient(HttpClient http)
    {
        _http = http;
    }

    /// <summary>
    /// Validates Runtime health, loaded model identity, and base fingerprint.
    /// </summary>
    public async Task<FineTuningInferenceRuntimeDescriptor> ProbeAsync(
        string endpoint,
        string apiKey,
        string expectedModelId,
        string expectedBaseModelFingerprint,
        CancellationToken cancellationToken = default)
    {
        var baseUri = ValidateEndpoint(endpoint);
        if (string.IsNullOrWhiteSpace(apiKey) || apiKey.Length < 32)
            throw new NcfExceptionBase("Inference runtime secret is not configured.");

        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(baseUri, "health"));
        request.Headers.Authorization = new("Bearer", apiKey);
        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        var health = await response.Content.ReadFromJsonAsync<RuntimeHealth>(
            cancellationToken: cancellationToken).ConfigureAwait(false)
            ?? throw new NcfExceptionBase("Inference runtime health response is empty.");

        if (!string.Equals(health.Status, "ok", StringComparison.OrdinalIgnoreCase)
            || !health.Loaded
            || !string.Equals(health.ModelId, expectedModelId, StringComparison.Ordinal)
            || !string.Equals(health.BaseModelFingerprint, expectedBaseModelFingerprint, StringComparison.Ordinal))
        {
            throw new NcfExceptionBase("Inference runtime health does not match the approved Model Proposal.");
        }

        using var modelsRequest = new HttpRequestMessage(HttpMethod.Get, new Uri(baseUri, "v1/models"));
        modelsRequest.Headers.Authorization = new("Bearer", apiKey);
        using var modelsResponse = await _http.SendAsync(
            modelsRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
        modelsResponse.EnsureSuccessStatusCode();
        using var modelsDocument = JsonDocument.Parse(
            await modelsResponse.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false));
        var modelIds = modelsDocument.RootElement.TryGetProperty("data", out var data)
            && data.ValueKind == JsonValueKind.Array
            ? data.EnumerateArray()
                .Where(item => item.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.String)
                .Select(item => item.GetProperty("id").GetString())
                .Where(item => !string.IsNullOrWhiteSpace(item))
                .ToArray()
            : Array.Empty<string?>();
        if (!modelIds.Contains(expectedModelId, StringComparer.Ordinal))
            throw new NcfExceptionBase("Inference runtime does not expose the approved model.");

        return new FineTuningInferenceRuntimeDescriptor(
            health.RuntimeId,
            baseUri.ToString(),
            health.ModelId,
            health.BaseModelFingerprint,
            Ready: true,
            TrainingOnly: false,
            SecretConfigured: true,
            TenantAllowed: true);
    }

    /// <summary>
    /// Sends a bounded, non-user-data Canary window to a verified Runtime model.
    /// </summary>
    public async Task<FineTuningCanaryResult> CanaryAsync(
        string endpoint,
        string apiKey,
        string modelId,
        int requestCount,
        int maxFailures,
        int maxResponseMilliseconds,
        CancellationToken cancellationToken = default)
    {
        if (requestCount is < 1 or > 100)
            throw new NcfExceptionBase("Inference runtime Canary request count must be between 1 and 100.");
        if (maxFailures < 0 || maxFailures > requestCount)
            throw new NcfExceptionBase("Inference runtime Canary failure threshold is invalid.");
        if (maxResponseMilliseconds < 0)
            throw new NcfExceptionBase("Inference runtime Canary latency threshold is invalid.");

        var baseUri = ValidateEndpoint(endpoint);
        var successCount = 0;
        var failureCount = 0;
        var maxObservedMilliseconds = 0;
        var errorCode = "";

        for (var index = 0; index < requestCount; index++)
        {
            var clock = Stopwatch.StartNew();
            var requestSucceeded = false;
            var requestErrorCode = "";
            try
            {
                using var request = new HttpRequestMessage(
                    HttpMethod.Post, new Uri(baseUri, "v1/chat/completions"));
                request.Headers.Authorization = new("Bearer", apiKey);
                request.Content = JsonContent.Create(new
                {
                    model = modelId,
                    messages = new[] { new { role = "user", content = "Return a short health acknowledgement." } },
                    max_tokens = 8,
                    stream = false
                });
                using var response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
                if (!response.IsSuccessStatusCode)
                {
                    requestErrorCode = "http-status";
                }
                else
                {
                    using var document = JsonDocument.Parse(
                        await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false));
                    requestSucceeded = document.RootElement.TryGetProperty("choices", out var choices)
                        && choices.ValueKind == JsonValueKind.Array
                        && choices.GetArrayLength() > 0;
                    requestErrorCode = requestSucceeded ? "" : "invalid-response";
                }
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                requestErrorCode = "timeout";
            }
            catch (HttpRequestException)
            {
                requestErrorCode = "transport-error";
            }
            catch (JsonException)
            {
                requestErrorCode = "invalid-json";
            }
            finally
            {
                clock.Stop();
                maxObservedMilliseconds = Math.Max(
                    maxObservedMilliseconds,
                    (int)Math.Min(int.MaxValue, clock.ElapsedMilliseconds));
            }

            if (maxResponseMilliseconds > 0 && clock.ElapsedMilliseconds > maxResponseMilliseconds)
            {
                requestSucceeded = false;
                requestErrorCode = "latency-threshold";
            }

            if (requestSucceeded)
            {
                successCount++;
            }
            else
            {
                failureCount++;
                if (string.IsNullOrWhiteSpace(errorCode))
                    errorCode = requestErrorCode;
            }
        }

        var passed = failureCount <= maxFailures
            && (maxResponseMilliseconds <= 0 || maxObservedMilliseconds <= maxResponseMilliseconds);
        return new FineTuningCanaryResult(
            passed,
            requestCount,
            successCount,
            failureCount,
            maxObservedMilliseconds,
            passed ? "" : string.IsNullOrWhiteSpace(errorCode) ? "threshold-exceeded" : errorCode);
    }

    private static Uri ValidateEndpoint(string endpoint)
    {
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || !string.IsNullOrEmpty(uri.UserInfo)
            || !string.IsNullOrEmpty(uri.Query)
            || !string.IsNullOrEmpty(uri.Fragment))
        {
            throw new NcfExceptionBase("Inference runtime endpoint must be an absolute credential-free HTTP(S) URL.");
        }

        return new Uri(uri.ToString().TrimEnd('/') + "/", UriKind.Absolute);
    }

    private sealed class RuntimeHealth
    {
        public string Status { get; set; } = "";
        public string RuntimeId { get; set; } = "";
        public string ModelId { get; set; } = "";
        public string BaseModelFingerprint { get; set; } = "";
        public bool Loaded { get; set; }
    }
}

/// <summary>
/// Contains bounded Canary-window evidence without retaining request or response content.
/// </summary>
public sealed record FineTuningCanaryResult(
    bool Passed,
    int RequestCount,
    int SuccessCount,
    int FailureCount,
    int MaxResponseMilliseconds,
    string ErrorCode);

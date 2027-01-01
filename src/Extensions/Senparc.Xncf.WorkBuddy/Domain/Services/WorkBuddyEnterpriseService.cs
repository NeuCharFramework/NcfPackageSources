/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WorkBuddyEnterpriseService.cs
    File description: Senparc.Xncf.WorkBuddy.Domain.Services related implementation

    Created by: Senparc - 20261222

    Modified by: Senparc - 20261227
    Change description: v0.1.1-preview.11 Extend WorkBuddy integration and administration capabilities.

----------------------------------------------------------------*/

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Senparc.Xncf.WorkBuddy.Domain.Services;

public sealed class WorkBuddyEnterpriseConnectionOptions
{
    public string Endpoint { get; init; } = "https://www.workbuddy.cn";
    public string EnterpriseId { get; init; } = string.Empty;
    public string AgentId { get; init; } = string.Empty;
    public string? VersionId { get; init; }
    public string? AgentUrl { get; init; }
    public string ApiKey { get; init; } = string.Empty;
    public int TimeoutSeconds { get; init; } = 180;

    public static WorkBuddyEnterpriseConnectionOptions From(IReadOnlyDictionary<string, string> values)
    {
        var timeout = values.TryGetValue("timeoutSeconds", out var timeoutValue)
                      && int.TryParse(timeoutValue, out var parsed)
            ? parsed
            : 180;
        return new WorkBuddyEnterpriseConnectionOptions
        {
            Endpoint = Get(values, "endpoint", "https://www.workbuddy.cn"),
            EnterpriseId = Get(values, "enterpriseId", string.Empty),
            AgentId = Get(values, "agentId", string.Empty),
            VersionId = GetOptional(values, "versionId"),
            AgentUrl = GetOptional(values, "agentUrl"),
            ApiKey = Get(values, "apiKey", string.Empty),
            TimeoutSeconds = timeout
        };
    }

    private static string Get(IReadOnlyDictionary<string, string> values, string key, string fallback) =>
        values.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : fallback;

    private static string? GetOptional(IReadOnlyDictionary<string, string> values, string key) =>
        values.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : null;
}

public sealed record WorkBuddyEnterpriseSessionInfo(
    string Id,
    string? Status,
    DateTimeOffset? CreatedAt,
    DateTimeOffset? UpdatedAt);

public sealed record WorkBuddyEnterpriseSession(
    string Id,
    string AgentUrl,
    bool Created);

public sealed record WorkBuddyEnterpriseRunResult(
    string SessionId,
    string Output,
    string StopReason,
    bool CreatedSession);

public sealed class WorkBuddyEnterpriseService(IHttpClientFactory httpClientFactory)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;

    public async Task<IReadOnlyList<WorkBuddyEnterpriseSessionInfo>> ListSessionsAsync(
        WorkBuddyEnterpriseConnectionOptions options,
        CancellationToken cancellationToken = default)
    {
        ValidateControlPlaneOptions(options);
        var path = $"{ManagedAgentPath(options)}/sessions?AgentId={Uri.EscapeDataString(options.AgentId)}&pageSize=100";
        using var document = await SendOpenApiAsync(
            options,
            HttpMethod.Get,
            path,
            content: null,
            cancellationToken).ConfigureAwait(false);
        var data = GetData(document.RootElement);
        var sessions = data.ValueKind == JsonValueKind.Array
            ? data
            : GetProperty(data, "sessions", "items", "list");
        if (sessions.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        return sessions.EnumerateArray()
            .Select(MapSession)
            .Where(item => !string.IsNullOrWhiteSpace(item.Id))
            .ToArray();
    }

    public async Task<WorkBuddyEnterpriseSession> CreateSessionAsync(
        WorkBuddyEnterpriseConnectionOptions options,
        CancellationToken cancellationToken = default)
    {
        ValidateControlPlaneOptions(options);
        var body = new
        {
            AgentId = options.AgentId,
            VersionId = options.VersionId
        };
        using var document = await SendOpenApiAsync(
            options,
            HttpMethod.Post,
            $"{ManagedAgentPath(options)}/agents/{Uri.EscapeDataString(options.AgentId)}/sessions",
            JsonContent.Create(body, options: JsonOptions),
            cancellationToken).ConfigureAwait(false);
        var data = GetData(document.RootElement);
        var sessionId = GetString(data, "sessionId", "id");
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            throw new InvalidOperationException("WorkBuddy did not return a session ID.");
        }

        var endpointSet = GetProperty(data, "endpointSet", "endpoints");
        var agentUrl = endpointSet.ValueKind == JsonValueKind.Array
            ? endpointSet.EnumerateArray()
                .Select(item => GetString(item, "url"))
                .FirstOrDefault(item => !string.IsNullOrWhiteSpace(item))
            : null;
        return new WorkBuddyEnterpriseSession(
            sessionId,
            agentUrl ?? GetAgentUrl(options),
            Created: true);
    }

    public async Task<WorkBuddyEnterpriseRunResult> RunAsync(
        WorkBuddyEnterpriseConnectionOptions options,
        string prompt,
        string? sessionId = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(prompt))
        {
            throw new ArgumentException("WorkBuddy prompt is required.", nameof(prompt));
        }

        var session = await ResolveSessionAsync(options, sessionId, cancellationToken).ConfigureAwait(false);
        var accessToken = await GetUserAccessTokenAsync(options, cancellationToken).ConfigureAwait(false);
        var (output, stopReason) = await PromptAsync(
            options,
            session,
            accessToken,
            prompt.Trim(),
            cancellationToken).ConfigureAwait(false);
        return new WorkBuddyEnterpriseRunResult(
            session.Id,
            output,
            stopReason,
            session.Created);
    }

    private async Task<WorkBuddyEnterpriseSession> ResolveSessionAsync(
        WorkBuddyEnterpriseConnectionOptions options,
        string? sessionId,
        CancellationToken cancellationToken)
    {
        ValidateControlPlaneOptions(options);
        if (!string.IsNullOrWhiteSpace(sessionId))
        {
            return new WorkBuddyEnterpriseSession(
                sessionId.Trim(),
                GetAgentUrl(options),
                Created: false);
        }

        var sessions = await ListSessionsAsync(options, cancellationToken).ConfigureAwait(false);
        var existing = sessions
            .OrderByDescending(item => item.CreatedAt ?? item.UpdatedAt ?? DateTimeOffset.MinValue)
            .FirstOrDefault();
        return existing == null
            ? await CreateSessionAsync(options, cancellationToken).ConfigureAwait(false)
            : new WorkBuddyEnterpriseSession(existing.Id, GetAgentUrl(options), Created: false);
    }

    private async Task<string> GetUserAccessTokenAsync(
        WorkBuddyEnterpriseConnectionOptions options,
        CancellationToken cancellationToken)
    {
        using var document = await SendOpenApiAsync(
            options,
            HttpMethod.Post,
            $"{ManagedAgentPath(options)}/user-access-token",
            JsonContent.Create(new { }, options: JsonOptions),
            cancellationToken).ConfigureAwait(false);
        var data = GetData(document.RootElement);
        var accessToken = GetString(data, "accessToken", "token");
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            throw new InvalidOperationException("WorkBuddy did not return a user access token.");
        }

        return accessToken;
    }

    private async Task<(string Output, string StopReason)> PromptAsync(
        WorkBuddyEnterpriseConnectionOptions options,
        WorkBuddyEnterpriseSession session,
        string accessToken,
        string prompt,
        CancellationToken cancellationToken)
    {
        var client = CreateClient(options.TimeoutSeconds);
        var acpUrl = $"{session.AgentUrl.TrimEnd('/')}/v1/agents/acp";
        using var streamRequest = new HttpRequestMessage(HttpMethod.Get, acpUrl);
        streamRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        streamRequest.Headers.Add("X-Agent-Session-Id", session.Id);
        streamRequest.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
        using var streamResponse = await client.SendAsync(
            streamRequest,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken).ConfigureAwait(false);
        await EnsureHttpSuccessAsync(streamResponse, "WorkBuddy ACP connection").ConfigureAwait(false);
        if (!streamResponse.Headers.TryGetValues("Acp-Connection-Id", out var connectionIds))
        {
            throw new InvalidOperationException("WorkBuddy ACP did not return Acp-Connection-Id.");
        }

        var connectionId = connectionIds.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(connectionId))
        {
            throw new InvalidOperationException("WorkBuddy ACP returned an empty connection ID.");
        }

        await using var stream = await streamResponse.Content
            .ReadAsStreamAsync(cancellationToken)
            .ConfigureAwait(false);
        using var reader = new StreamReader(stream);
        try
        {
            await SendRpcAsync(
                client,
                acpUrl,
                accessToken,
                session.Id,
                connectionId,
                1,
                "initialize",
                new
                {
                    protocolVersion = 1,
                    clientCapabilities = new
                    {
                        fs = new
                        {
                            readTextFile = false,
                            writeTextFile = false
                        }
                    },
                    clientInfo = new
                    {
                        name = "NCF WorkBuddy Connector",
                        version = "1.0"
                    }
                },
                cancellationToken).ConfigureAwait(false);
            await WaitForResponseAsync(reader, 1, collectText: false, cancellationToken)
                .ConfigureAwait(false);

            await SendRpcAsync(
                client,
                acpUrl,
                accessToken,
                session.Id,
                connectionId,
                2,
                "session/load",
                new
                {
                    sessionId = session.Id,
                    cwd = "/workspace",
                    mcpServers = Array.Empty<object>()
                },
                cancellationToken).ConfigureAwait(false);
            await WaitForResponseAsync(reader, 2, collectText: false, cancellationToken)
                .ConfigureAwait(false);

            await SendRpcAsync(
                client,
                acpUrl,
                accessToken,
                session.Id,
                connectionId,
                3,
                "session/prompt",
                new
                {
                    sessionId = session.Id,
                    prompt = new[]
                    {
                        new
                        {
                            type = "text",
                            text = prompt
                        }
                    }
                },
                cancellationToken).ConfigureAwait(false);
            return await WaitForResponseAsync(reader, 3, collectText: true, cancellationToken)
                .ConfigureAwait(false);
        }
        finally
        {
            using var closeRequest = CreateAcpRequest(
                HttpMethod.Delete,
                acpUrl,
                accessToken,
                session.Id,
                connectionId);
            try
            {
                using var closeResponse = await client.SendAsync(closeRequest, cancellationToken).ConfigureAwait(false);
                await EnsureHttpSuccessAsync(closeResponse, "WorkBuddy ACP close").ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
        }
    }

    private async Task SendRpcAsync(
        HttpClient client,
        string acpUrl,
        string accessToken,
        string sessionId,
        string connectionId,
        int id,
        string method,
        object parameters,
        CancellationToken cancellationToken)
    {
        using var request = CreateAcpRequest(HttpMethod.Post, acpUrl, accessToken, sessionId, connectionId);
        request.Content = JsonContent.Create(
            new
            {
                jsonrpc = "2.0",
                id,
                method,
                @params = parameters
            },
            options: JsonOptions);
        using var response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
        await EnsureHttpSuccessAsync(response, $"WorkBuddy ACP {method}").ConfigureAwait(false);
    }

    private static async Task<(string Output, string StopReason)> WaitForResponseAsync(
        StreamReader reader,
        int requestId,
        bool collectText,
        CancellationToken cancellationToken)
    {
        var output = new StringBuilder();
        while (true)
        {
            var data = await ReadSseDataAsync(reader, cancellationToken).ConfigureAwait(false);
            if (data == null)
            {
                throw new InvalidOperationException("WorkBuddy ACP stream ended before the response was received.");
            }

            if (string.Equals(data, "[DONE]", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("WorkBuddy ACP stream ended before the response was received.");
            }

            using var document = JsonDocument.Parse(data);
            var root = document.RootElement;
            if (root.TryGetProperty("error", out var error)
                && HasRequestId(root, requestId))
            {
                throw new InvalidOperationException(
                    GetString(error, "message") ?? "WorkBuddy ACP request failed.");
            }

            if (collectText
                && root.TryGetProperty("method", out var method)
                && string.Equals(method.GetString(), "session/update", StringComparison.OrdinalIgnoreCase))
            {
                AppendMessageChunk(root, output);
            }

            if (HasRequestId(root, requestId))
            {
                var result = root.TryGetProperty("result", out var resultElement)
                    ? resultElement
                    : default;
                var stopReason = result.ValueKind == JsonValueKind.Object
                    ? GetString(result, "stopReason") ?? "unknown"
                    : "unknown";
                return (output.ToString(), stopReason);
            }
        }
    }

    private static async Task<string?> ReadSseDataAsync(
        StreamReader reader,
        CancellationToken cancellationToken)
    {
        var data = new StringBuilder();
        while (true)
        {
            var line = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false);
            if (line == null)
            {
                return data.Length == 0 ? null : data.ToString();
            }

            if (line.Length == 0)
            {
                if (data.Length > 0)
                {
                    return data.ToString();
                }

                continue;
            }

            if (line.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                if (data.Length > 0)
                {
                    data.Append('\n');
                }

                data.Append(line[5..].TrimStart());
            }
        }
    }

    private static void AppendMessageChunk(JsonElement root, StringBuilder output)
    {
        if (!root.TryGetProperty("params", out var parameters)
            || !parameters.TryGetProperty("update", out var update)
            || !string.Equals(
                GetString(update, "sessionUpdate"),
                "agent_message_chunk",
                StringComparison.OrdinalIgnoreCase)
            || !update.TryGetProperty("content", out var content))
        {
            return;
        }

        var text = GetString(content, "text");
        if (!string.IsNullOrEmpty(text))
        {
            output.Append(text);
        }
    }

    private static bool HasRequestId(JsonElement root, int requestId) =>
        root.TryGetProperty("id", out var id)
        && id.ValueKind == JsonValueKind.Number
        && id.TryGetInt32(out var value)
        && value == requestId;

    private async Task<JsonDocument> SendOpenApiAsync(
        WorkBuddyEnterpriseConnectionOptions options,
        HttpMethod method,
        string path,
        HttpContent? content,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, $"{NormalizeEndpoint(options.Endpoint)}{path}")
        {
            Content = content
        };
        ApplyApiKey(request, options.ApiKey);
        using var response = await CreateClient(options.TimeoutSeconds)
            .SendAsync(request, cancellationToken)
            .ConfigureAwait(false);
        var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"WorkBuddy API returned {(int)response.StatusCode} {response.ReasonPhrase}: {GetErrorMessage(body)}");
        }

        var document = JsonDocument.Parse(body);
        if (document.RootElement.TryGetProperty("code", out var code)
            && code.ValueKind == JsonValueKind.Number
            && code.GetInt32() != 0)
        {
            var message = GetString(document.RootElement, "msg") ?? "WorkBuddy API request failed.";
            document.Dispose();
            throw new InvalidOperationException($"WorkBuddy API request failed: {message}");
        }

        return document;
    }

    private static async Task EnsureHttpSuccessAsync(
        HttpResponseMessage response,
        string operation)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        throw new InvalidOperationException(
            $"{operation} returned {(int)response.StatusCode} {response.ReasonPhrase}: {GetErrorMessage(body)}");
    }

    private static HttpRequestMessage CreateAcpRequest(
        HttpMethod method,
        string url,
        string accessToken,
        string sessionId,
        string connectionId)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Headers.Add("X-Agent-Session-Id", sessionId);
        request.Headers.Add("Acp-Connection-Id", connectionId);
        return request;
    }

    private static void ApplyApiKey(HttpRequestMessage request, string apiKey)
    {
        if (apiKey.StartsWith("ck_", StringComparison.OrdinalIgnoreCase))
        {
            request.Headers.Add("X-Api-Key", apiKey);
            return;
        }

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
    }

    private HttpClient CreateClient(int timeoutSeconds)
    {
        var client = _httpClientFactory.CreateClient("WorkBuddyEnterprise");
        client.Timeout = TimeSpan.FromSeconds(Math.Clamp(timeoutSeconds, 10, 600));
        return client;
    }

    private static void ValidateControlPlaneOptions(WorkBuddyEnterpriseConnectionOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.Endpoint)
            || !Uri.TryCreate(options.Endpoint, UriKind.Absolute, out var endpoint)
            || endpoint.Scheme is not ("http" or "https"))
        {
            throw new ArgumentException("WorkBuddy endpoint must be an absolute HTTP or HTTPS URL.");
        }

        if (string.IsNullOrWhiteSpace(options.EnterpriseId))
        {
            throw new ArgumentException("WorkBuddy enterprise ID is required.");
        }

        if (string.IsNullOrWhiteSpace(options.AgentId))
        {
            throw new ArgumentException("WorkBuddy agent ID is required.");
        }

        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            throw new ArgumentException("WorkBuddy API key is required.");
        }
    }

    private static string NormalizeEndpoint(string endpoint) => endpoint.TrimEnd('/');

    private static string ManagedAgentPath(WorkBuddyEnterpriseConnectionOptions options) =>
        $"{NormalizeEndpoint(options.Endpoint)}/v2/enterprises/{Uri.EscapeDataString(options.EnterpriseId)}/managedagent";

    private static string GetAgentUrl(WorkBuddyEnterpriseConnectionOptions options) =>
        string.IsNullOrWhiteSpace(options.AgentUrl)
            ? $"https://{options.AgentId}.ma.workbuddy.cn"
            : options.AgentUrl.TrimEnd('/');

    private static WorkBuddyEnterpriseSessionInfo MapSession(JsonElement item) =>
        new(
            GetString(item, "sessionId", "id") ?? string.Empty,
            GetString(item, "status", "state"),
            GetDateTimeOffset(item, "createdTime", "createdAt"),
            GetDateTimeOffset(item, "updatedTime", "updatedAt"));

    private static JsonElement GetData(JsonElement root) =>
        root.TryGetProperty("data", out var data) ? data : root;

    private static JsonElement GetProperty(JsonElement element, params string[] names)
    {
        foreach (var name in names)
        {
            if (element.ValueKind == JsonValueKind.Object
                && element.TryGetProperty(name, out var property))
            {
                return property;
            }
        }

        return default;
    }

    private static string? GetString(JsonElement element, params string[] names)
    {
        var property = GetProperty(element, names);
        return property.ValueKind == JsonValueKind.String ? property.GetString() : null;
    }

    private static DateTimeOffset? GetDateTimeOffset(JsonElement element, params string[] names)
    {
        var value = GetString(element, names);
        return DateTimeOffset.TryParse(value, out var parsed) ? parsed : null;
    }

    private static string GetErrorMessage(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return "The response body was empty.";
        }

        try
        {
            using var document = JsonDocument.Parse(body);
            return GetString(document.RootElement, "msg", "message", "error")
                   ?? body[..Math.Min(body.Length, 500)];
        }
        catch (JsonException)
        {
            return body[..Math.Min(body.Length, 500)];
        }
    }
}

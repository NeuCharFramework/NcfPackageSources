/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: McpConnectionTestService.cs
    File description: Related implementation.


    Created by: Senparc - 20260924

    Modified by: Senparc - 20260924
    Change description: v0.5.6 Updated module behavior and related support.

    Modified by: Senparc - 20261003
    Change description: v0.5.7 Updated module behavior and related support.

    Modified by: Senparc - 20261103
    Change description: v0.5.10 add comprehensive tests for MCP endpoint management and background tenant scope

    Modified by: Senparc - 20261119
    Change description: v0.5.14 Updated module behavior, localization metadata, and English source comments

    Modified by: Senparc - 20261127
    Change description: v0.5.14.2 Expand MCP endpoint gateway, credentials, and tool invocation support.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Expand MCP endpoint gateway, credentials, and tool invocation support.

    Modified by: Senparc - 20261218
    Change description: Require the request-aware MCP endpoint URL policy.

    Modified by: Senparc - 20261218
    Change description: v1.1.0-preview.5 Restrict loopback MCP endpoints to direct local requests.

    Modified by: Senparc - 20261227
    Change description: v1.1.0-preview.5 Align shared AI package integration for compatible module builds.

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ModelContextProtocol.Client;

namespace Senparc.Xncf.MCP.Domain.Services
{
    /// <summary>
    /// Represents the structured result of an MCP endpoint connection test.
    /// </summary>
    public class McpConnectionTestResult
    {
        /// Gets or sets whether endpoint connection and tool discovery succeeded.
        public bool Success { get; set; }

        /// Gets or sets the HTTP or protocol status code observed during testing.
        public int Status { get; set; } = 200;

        /// Gets or sets the diagnostic status message.
        public string StatusMessage { get; set; } = string.Empty;

        /// Gets the number of tools discovered from the endpoint.
        public int ToolCount => Tools?.Count ?? 0;

        /// Gets or sets the discovered tool metadata.
        public List<McpToolInfo> Tools { get; set; } = new List<McpToolInfo>();
    }

    /// <summary>
    /// Describes one tool discovered from an MCP endpoint.
    /// </summary>
    public class McpToolInfo
    {
        /// Gets or sets the tool name.
        public string Name { get; set; } = string.Empty;

        /// Gets or sets the optional display title.
        public string? Title { get; set; }

        /// Gets or sets the optional tool description.
        public string? Description { get; set; }

        /// Gets or sets the discovered input parameters.
        public List<McpToolParameterInfo> Parameters { get; set; } = new List<McpToolParameterInfo>();

        /// Gets or sets the serialized JSON input schema.
        public string? InputSchemaJson { get; set; }
    }

    /// <summary>
    /// Describes one input parameter exposed by an MCP tool.
    /// </summary>
    public class McpToolParameterInfo
    {
        /// Gets or sets the parameter name.
        public string Name { get; set; } = string.Empty;

        /// Gets or sets the JSON-schema type name.
        public string? Type { get; set; }

        /// <summary>parametersdescription。</summary>
        public string? Description { get; set; }

        /// Gets or sets whether the parameter is required.
        public bool Required { get; set; }
    }

    /// <summary>
    /// Tests an HTTP/SSE or streamable-HTTP MCP endpoint and discovers its tools and input schemas.
    /// </summary>
    public class McpConnectionTestService
    {
        private readonly McpEndpointUrlPolicy _urlPolicy;

        /// <summary>
        /// Initializes the MCP connection tester with the outbound URL policy.
        /// </summary>
        /// <param name="urlPolicy">The policy used before creating a transport.</param>
        public McpConnectionTestService(McpEndpointUrlPolicy urlPolicy)
        {
            _urlPolicy = urlPolicy ?? throw new ArgumentNullException(nameof(urlPolicy));
        }

        /// <summary>
        /// Connects to an MCP endpoint, lists its tools, and converts transport or protocol failures
        /// into a structured result rather than propagating them.
        /// </summary>
        /// <param name="name">The display name used by the MCP transport.</param>
        /// <param name="endpointUrl">The absolute HTTP or HTTPS endpoint URL.</param>
        /// <param name="bearerToken">Optional bearer token sent in the Authorization header.</param>
        /// <param name="timeoutSeconds">Connection timeout, clamped to the range 3 through 120 seconds.</param>
        /// <param name="endpointType">Optional transport type: <c>sse</c>, <c>http</c>, or automatic detection.</param>
        /// <param name="cancellationToken">Token used to cancel the test.</param>
        /// <returns>A result containing status, diagnostic message, and discovered tool metadata.</returns>
        public async Task<McpConnectionTestResult> TestAsync(
            string name,
            string endpointUrl,
            string? authConfig = null,
            int timeoutSeconds = 15,
            string? endpointType = null,
            CancellationToken cancellationToken = default)
        {
            timeoutSeconds = Math.Max(3, Math.Min(120, timeoutSeconds));
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

            try
            {
                var validation = await _urlPolicy.ValidateAsync(endpointUrl, timeout.Token)
                    .ConfigureAwait(false);
                if (!validation.Allowed || validation.Uri == null)
                {
                    return Fail(400, validation.ErrorMessage ?? "MCP endpoint address is not allowed.");
                }
                var uri = validation.Uri;

                var mode = endpointType?.Trim().ToLowerInvariant() switch
                {
                    null or "" => HttpTransportMode.AutoDetect,
                    "sse" => HttpTransportMode.Sse,
                    "http" => HttpTransportMode.StreamableHttp,
                    _ => (HttpTransportMode?)null
                };
                if (mode == null)
                {
                    return Fail(400, $"连接测试不支持端点类型：{endpointType}，请选择 sse 或 http");
                }

                var options = new HttpClientTransportOptions
                {
                    Name = string.IsNullOrWhiteSpace(name) ? "MCP-Test" : name,
                    Endpoint = uri,
                    TransportMode = mode.Value,
                    ConnectionTimeout = TimeSpan.FromSeconds(timeoutSeconds),
                    AdditionalHeaders = BuildAdditionalHeaders(authConfig)
                };

                await using var transport = new HttpClientTransport(options);
                await using var client = await McpClient.CreateAsync(transport, cancellationToken: timeout.Token);
                var discoveredTools = await client.ListToolsAsync(cancellationToken: timeout.Token);
                var tools = discoveredTools
                    .Select(MapTool)
                    .ToList();

                return new McpConnectionTestResult
                {
                    Success = true,
                    Status = 200,
                    StatusMessage = $"连接成功，发现 {tools.Count} 个工具（Function）",
                    Tools = tools
                };
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return Fail(408, $"连接超时（超过 {timeoutSeconds} 秒），请检查端点地址是否可访问");
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return Fail(500, $"连接失败：{ex.Message}");
            }
        }

        public async Task<(bool Success, string Output, string? Error)> CallToolAsync(
                string name,
                string endpointUrl,
                string? authConfig,
                string toolName,
                IReadOnlyDictionary<string, string?> arguments,
                string? inputSchemaJson = null,
                string? endpointType = null,
                int timeoutSeconds = 60,
                CancellationToken cancellationToken = default)
            {
                timeoutSeconds = Math.Max(3, Math.Min(300, timeoutSeconds));
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeout.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

                var validation = await _urlPolicy.ValidateAsync(endpointUrl, timeout.Token)
                    .ConfigureAwait(false);
                if (!validation.Allowed || validation.Uri == null)
                {
                    return (false, string.Empty, validation.ErrorMessage ?? "MCP endpoint address is not allowed.");
                }
                var uri = validation.Uri;

                var mode = ResolveTransportMode(endpointType);
                if (mode == null)
                {
                    return (false, string.Empty, $"Unsupported MCP transport: {endpointType}");
                }

                var options = new HttpClientTransportOptions
                {
                    Name = string.IsNullOrWhiteSpace(name) ? "NCF-Connector" : name,
                    Endpoint = uri,
                    TransportMode = mode.Value,
                    ConnectionTimeout = TimeSpan.FromSeconds(timeoutSeconds),
                    AdditionalHeaders = BuildAdditionalHeaders(authConfig)
                };

                try
                {
                    await using var transport = new HttpClientTransport(options);
                    await using var client = await McpClient.CreateAsync(transport, cancellationToken: timeout.Token);
                    var normalized = arguments
                        .Where(pair => !string.IsNullOrWhiteSpace(pair.Key))
                        .ToDictionary(
                            pair => pair.Key,
                            pair => ConvertArgumentValue(inputSchemaJson, pair.Key, pair.Value),
                            StringComparer.OrdinalIgnoreCase);
                    var response = await client.CallToolAsync(toolName, normalized, cancellationToken: timeout.Token);
                    var output = JsonSerializer.Serialize(response);
                    return (response.IsError != true, output, response.IsError == true ? output : null);
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    return (false, string.Empty, $"MCP tool call timed out after {timeoutSeconds} seconds.");
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    return (false, string.Empty, $"MCP tool call failed: {exception.Message}");
                }
            }

        private static HttpTransportMode? ResolveTransportMode(string? endpointType)
                => endpointType?.Trim().ToLowerInvariant() switch
                {
                    null or "" => HttpTransportMode.AutoDetect,
                    "sse" => HttpTransportMode.Sse,
                    "http" => HttpTransportMode.StreamableHttp,
                    _ => null
                };

        private static object? ConvertArgumentValue(string? schemaJson, string parameterName, string? value)
        {
            if (value == null)
            {
                return string.Empty;
            }
            if (string.IsNullOrWhiteSpace(schemaJson))
            {
                return value;
            }

            try
            {
                using var document = JsonDocument.Parse(schemaJson);
                if (!document.RootElement.TryGetProperty("properties", out var properties)
                    || !properties.TryGetProperty(parameterName, out var property)
                    || !property.TryGetProperty("type", out var typeElement))
                {
                    return value;
                }

                var type = typeElement.GetString();
                if (type is "integer" or "number" or "boolean" or "array" or "object")
                {
                    return JsonSerializer.Deserialize<JsonElement>(value);
                }
            }
            catch (JsonException)
            {
                return value;
            }

            return value;
        }

        private static Dictionary<string, string>? BuildAdditionalHeaders(string? authConfig)
            {
                if (string.IsNullOrWhiteSpace(authConfig))
                {
                    return null;
                }

                try
                {
                    using var document = JsonDocument.Parse(authConfig);
                    var root = document.RootElement;
                    if (root.ValueKind != JsonValueKind.Object)
                    {
                        return BearerHeaders(authConfig);
                    }

                    if (TryRead(root, "token", out var token)
                        || TryRead(root, "accessToken", out token)
                        || TryRead(root, "bearerToken", out token)
                        || TryRead(root, "apiKey", out token))
                    {
                        return BearerHeaders(token);
                    }

                    var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    if (TryRead(root, "headerName", out var headerName)
                        && TryRead(root, "value", out var headerValue))
                    {
                        headers[headerName] = headerValue;
                    }
                    if (root.TryGetProperty("headers", out var headerElement)
                        && headerElement.ValueKind == JsonValueKind.Object)
                    {
                        foreach (var header in headerElement.EnumerateObject())
                        {
                            if (header.Value.ValueKind == JsonValueKind.String
                                && !string.IsNullOrWhiteSpace(header.Name)
                                && !string.IsNullOrWhiteSpace(header.Value.GetString()))
                            {
                                headers[header.Name] = header.Value.GetString()!;
                            }
                        }
                    }
                    if (TryRead(root, "username", out var username)
                        && TryRead(root, "password", out var password))
                    {
                        headers["Authorization"] = "Basic "
                            + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($"{username}:{password}"));
                    }
                    return headers.Count == 0 ? null : headers;
                }
                catch (JsonException)
                {
                    return BearerHeaders(authConfig);
                }
            }

        private static bool TryRead(JsonElement root, string name, out string? value)
            {
                if (root.TryGetProperty(name, out var element)
                    && element.ValueKind == JsonValueKind.String
                    && !string.IsNullOrWhiteSpace(element.GetString()))
                {
                    value = element.GetString();
                    return true;
                }

                value = null;
                return false;
            }

        private static Dictionary<string, string>? BearerHeaders(string? token)
                => string.IsNullOrWhiteSpace(token)
                    ? null
                    : new Dictionary<string, string> { ["Authorization"] = $"Bearer {token}" };

        /// <summary>
        /// Maps an MCP client tool to the module's serializable tool-information contract.
        /// </summary>
        /// <param name="tool">The discovered MCP client tool.</param>
        /// <returns>The mapped tool metadata.</returns>
        private static McpToolInfo MapTool(McpClientTool tool)
        {
            var schema = tool.ProtocolTool?.InputSchema.ValueKind == JsonValueKind.Object
                ? tool.ProtocolTool.InputSchema
                : tool.JsonSchema;
            return new McpToolInfo
            {
                Name = tool.Name,
                Description = tool.ProtocolTool?.Description ?? tool.Description,
                Title = tool.Title,
                InputSchemaJson = schema.ValueKind == JsonValueKind.Undefined ? null : schema.GetRawText(),
                Parameters = ParseParameters(schema)
            };
        }

        /// <summary>
        /// Reads JSON Schema properties and required names into parameter metadata.
        /// </summary>
        /// <param name="schema">The tool input JSON Schema.</param>
        /// <returns>Parameter metadata, or an empty list when the schema has no object properties.</returns>
        private static List<McpToolParameterInfo> ParseParameters(JsonElement schema)
        {
            var parameters = new List<McpToolParameterInfo>();
            if (schema.ValueKind != JsonValueKind.Object)
            {
                return parameters;
            }

            var requiredSet = new HashSet<string>();
            if (schema.TryGetProperty("required", out var requiredEl) && requiredEl.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in requiredEl.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String)
                    {
                        requiredSet.Add(item.GetString() ?? string.Empty);
                    }
                }
            }

            if (schema.TryGetProperty("properties", out var propsEl) && propsEl.ValueKind == JsonValueKind.Object)
            {
                foreach (var prop in propsEl.EnumerateObject())
                {
                    parameters.Add(new McpToolParameterInfo
                    {
                        Name = prop.Name,
                        Type = prop.Value.ValueKind == JsonValueKind.Object
                            && prop.Value.TryGetProperty("type", out var typeEl)
                            ? typeEl.ToString()
                            : null,
                        Description = prop.Value.ValueKind == JsonValueKind.Object
                            && prop.Value.TryGetProperty("description", out var descEl)
                            ? descEl.GetString()
                            : null,
                        Required = requiredSet.Contains(prop.Name)
                    });
                }
            }

            return parameters;
        }

        /// <summary>
        /// Creates a failed connection-test result without exposing an exception
        /// object to the endpoint caller.
        /// </summary>
        /// <param name="status">The HTTP-style diagnostic status code.</param>
        /// <param name="message">The user-facing failure message.</param>
        /// <returns>A failed <see cref="McpConnectionTestResult"/>.</returns>
        private static McpConnectionTestResult Fail(int status, string message)
        {
            return new McpConnectionTestResult
            {
                Success = false,
                Status = status,
                StatusMessage = message,
                Tools = new List<McpToolInfo>()
            };
        }
    }
}

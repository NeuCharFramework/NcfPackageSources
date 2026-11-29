/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: ConnectorAIFunction.cs
    File description: Related implementation.

    Created by: Senparc - 20261110

    Modified by: Senparc - 20261111
    Change description: v0.19.3 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.19.4 Localized agent management and task surfaces

    Modified by: Senparc - 20261127
    Change description: v0.20.0.0 Add admin chat-tool task orchestration and MCP-aware chat improvements.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preivew.1 Add admin chat-tool task orchestration and MCP-aware chat improvements.

----------------------------------------------------------------*/



using System;

using System.Collections.Generic;

using System.Globalization;

using System.Linq;

using System.Text.Json;

using System.Threading;

using System.Threading.Tasks;

using Microsoft.Extensions.AI;

using Senparc.Xncf.Connectors.Abstractions;



namespace Senparc.Xncf.AgentsManager.Domain.Services;



internal sealed class ConnectorAIFunction : AIFunction

{

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly IConnectorGateway _gateway;

    private readonly ConfiguredConnector _connector;

    private readonly ConnectorActionDescriptor _action;

    private readonly JsonElement _jsonSchema;



    /// <summary>
    /// Initializes an AI function wrapper for one configured connector action.
    /// </summary>
    /// <param name="gateway">The gateway used to invoke connector actions.</param>
    /// <param name="connector">The configured connector instance.</param>
    /// <param name="action">The action descriptor exposed to the model.</param>
    public ConnectorAIFunction(

        IConnectorGateway gateway,

        ConfiguredConnector connector,

        ConnectorActionDescriptor action)

    {

        _gateway = gateway;

        _connector = connector;

        _action = action;

        _jsonSchema = BuildSchema(action);

    }



    public override string Name => Sanitize($"connector_{_connector.InstanceId}_{_action.Key}");



    public override string Description =>

        $"使用连接器“{_connector.Name}”（{_connector.ConnectorName}）执行“{_action.Name}”。{_action.Description}";



    public override JsonElement JsonSchema => _jsonSchema;



    public override JsonElement? ReturnJsonSchema =>

        JsonDocument.Parse("{\"type\":\"string\"}").RootElement.Clone();



    /// <inheritdoc/>
    /// <remarks>
    /// Converts model arguments to strings, invokes the connector gateway,
    /// and returns either action output or the gateway error.
    /// </remarks>
    protected override async ValueTask<object?> InvokeCoreAsync(

        AIFunctionArguments arguments,

        CancellationToken cancellationToken)

    {

        var values = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        foreach (var pair in arguments)

        {

            values[pair.Key] = ConvertToString(pair.Value);

        }



        Console.WriteLine($"[Connector] agent tool {Name} instance={_connector.InstanceId}");

        var result = await _gateway.InvokeAsync(

            _connector.InstanceId,

            _action.Key,

            values,

            cancellationToken).ConfigureAwait(false);

        return result.Success ? result.Output : result.Error ?? "连接器调用失败。";

    }



    /// <summary>
    /// Builds a JSON Schema from connector action parameters and required flags.
    /// </summary>
    /// <param name="action">The connector action descriptor.</param>
    /// <returns>A cloned JSON Schema element.</returns>
    private static JsonElement BuildSchema(ConnectorActionDescriptor action)

    {

        var properties = new Dictionary<string, object?>();

        var requiredKeys = new List<string>();

        foreach (var parameter in action.Parameters)

        {

            properties[parameter.Key] = new

            {

                type = "string",

                description = string.IsNullOrWhiteSpace(parameter.Description)

                    ? parameter.Label

                    : $"{parameter.Label}。{parameter.Description}"

            };

            if (parameter.Required)

            {

                requiredKeys.Add(parameter.Key);

            }

        }



        using var document = JsonDocument.Parse(JsonSerializer.Serialize(new Dictionary<string, object?>

        {

            ["type"] = "object",

            ["properties"] = properties,

            ["required"] = requiredKeys,

            ["additionalProperties"] = false

        }, SerializerOptions));

        return document.RootElement.Clone();

    }



    /// <summary>
    /// Converts a function name into an identifier-safe representation.
    /// </summary>
    /// <param name="value">The original function name.</param>
    /// <returns>The name with non-alphanumeric characters replaced by underscores.</returns>
    private static string Sanitize(string value)

    {

        var chars = value.Select(item => char.IsLetterOrDigit(item) ? item : '_').ToArray();

        return new string(chars);

    }



    /// <summary>
    /// Converts supported model argument values to invariant text for connector transport.
    /// </summary>
    /// <param name="value">The model argument value.</param>
    /// <returns>The transport string representation.</returns>
    private static string ConvertToString(object value)

        => value switch

        {

            null => string.Empty,

            string text => text,

            JsonElement element when element.ValueKind == JsonValueKind.String => element.GetString() ?? string.Empty,

            JsonElement element when element.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined => string.Empty,

            JsonElement element => element.ToString(),

            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),

            _ => value.ToString() ?? string.Empty

        };

}


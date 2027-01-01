/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WorkBuddyConnector.cs
    File description: Senparc.Xncf.WorkBuddy.Domain.Services related implementation

    Created by: Senparc - 20261209

    Modified by: Senparc - 20261227
    Change description: v0.1.1-preview.11 Extend WorkBuddy integration and administration capabilities.

----------------------------------------------------------------*/

using System.Text.Json;
using Senparc.Xncf.Connectors.Abstractions;

namespace Senparc.Xncf.WorkBuddy.Domain.Services;

public sealed class WorkBuddyConnector(WorkBuddyEnterpriseService service) : IConnectorProvider
{
    public const string ProviderKey = "workbuddy";

    public ConnectorDescriptor Describe() => new()
    {
        Key = ProviderKey,
        Name = WorkBuddyResource.Get("Connector.WorkBuddy.Name", "WorkBuddy"),
        Description = WorkBuddyResource.Get(
            "Connector.WorkBuddy.Description",
            "Connect to WorkBuddy Managed Agents through its OpenAPI and ACP conversation API."),
        Icon = "fa fa-briefcase",
        Fields =
        [
            Field(
                "endpoint",
                "Connector.WorkBuddy.Endpoint",
                "WorkBuddy OpenAPI endpoint.",
                "https://www.workbuddy.cn"),
            Field(
                "enterpriseId",
                "Connector.WorkBuddy.EnterpriseId",
                "The WorkBuddy enterprise ID.",
                "enterprise-id"),
            Field(
                "agentId",
                "Connector.WorkBuddy.AgentId",
                "The WorkBuddy Managed Agent ID.",
                "agent-id"),
            Field(
                "versionId",
                "Connector.WorkBuddy.VersionId",
                "Optional enabled Agent version ID.",
                "version-id"),
            Field(
                "agentUrl",
                "Connector.WorkBuddy.AgentUrl",
                "Optional public Agent access address. When empty, the standard Agent address is derived from Agent ID.",
                "https://agent-id.ma.workbuddy.cn"),
            new()
            {
                Key = "apiKey",
                Label = WorkBuddyResource.Get("Connector.WorkBuddy.ApiKey", "API key"),
                Description = WorkBuddyResource.Get(
                    "Connector.WorkBuddy.ApiKey.Description",
                    "Use a WorkBuddy open platform key (ck_) or phantom token (pt_). It is protected before persistence."),
                Kind = ConnectorFieldKind.Secret,
                Required = true
            },
            Field(
                "timeoutSeconds",
                "Connector.WorkBuddy.TimeoutSeconds",
                "Bound the control-plane and ACP request timeout.",
                "180")
        ],
        Actions =
        [
            Action(
                "run-task",
                "Connector.WorkBuddy.Action.RunTask",
                "Reuse or create a WorkBuddy Agent session and send one prompt.",
                Parameter("prompt", "Prompt", true),
                Parameter("sessionId", "Session ID", false)),
            Action(
                "list-sessions",
                "Connector.WorkBuddy.Action.ListSessions",
                "List WorkBuddy Agent sessions for the configured Agent."),
            Action(
                "create-session",
                "Connector.WorkBuddy.Action.CreateSession",
                "Create a WorkBuddy Agent session. Creating a session may start a billable runtime.")
        ]
    };

    public async Task<ConnectorTestResult> TestAsync(
        IReadOnlyDictionary<string, string> configuration,
        CancellationToken cancellationToken)
    {
        try
        {
            var sessions = await service.ListSessionsAsync(
                    WorkBuddyEnterpriseConnectionOptions.From(configuration),
                    cancellationToken)
                .ConfigureAwait(false);
            return new ConnectorTestResult(true, $"Connected. sessions={sessions.Count}.");
        }
        catch (Exception exception)
        {
            return new ConnectorTestResult(false, exception.Message);
        }
    }

    public async Task<ConnectorInvocationResult> InvokeAsync(
        ConnectorInvocationContext context,
        CancellationToken cancellationToken)
    {
        var options = WorkBuddyEnterpriseConnectionOptions.From(context.Configuration);
        try
        {
            return context.ActionKey switch
            {
                "run-task" => await RunAsync(context, options, cancellationToken).ConfigureAwait(false),
                "list-sessions" => ConnectorInvocationResult.Ok(JsonSerializer.Serialize(
                    await service.ListSessionsAsync(options, cancellationToken).ConfigureAwait(false))),
                "create-session" => ConnectorInvocationResult.Ok(JsonSerializer.Serialize(
                    await service.CreateSessionAsync(options, cancellationToken).ConfigureAwait(false))),
                _ => ConnectorInvocationResult.Fail($"Unsupported WorkBuddy action: {context.ActionKey}")
            };
        }
        catch (Exception exception)
        {
            return ConnectorInvocationResult.Fail(exception.Message);
        }
    }

    private async Task<ConnectorInvocationResult> RunAsync(
        ConnectorInvocationContext context,
        WorkBuddyEnterpriseConnectionOptions options,
        CancellationToken cancellationToken)
    {
        var prompt = GetRequired(context.Arguments, "prompt");
        var sessionId = GetOptional(context.Arguments, "sessionId");
        var result = await service.RunAsync(options, prompt, sessionId, cancellationToken).ConfigureAwait(false);
        return ConnectorInvocationResult.Ok(JsonSerializer.Serialize(result));
    }

    private static ConnectorFieldDescriptor Field(
        string key,
        string labelKey,
        string description,
        string placeholder) => new()
    {
        Key = key,
        Label = WorkBuddyResource.Get(labelKey, key),
        Description = WorkBuddyResource.Get(labelKey + ".Description", description),
        Placeholder = placeholder,
        Required = key is "enterpriseId" or "agentId"
    };

    private static ConnectorActionDescriptor Action(
        string key,
        string nameKey,
        string description,
        params ConnectorParameterDescriptor[] parameters) => new()
    {
        Key = key,
        Name = WorkBuddyResource.Get(nameKey, description),
        Description = WorkBuddyResource.Get(nameKey + ".Description", description),
        Parameters = parameters
    };

    private static ConnectorParameterDescriptor Parameter(string key, string label, bool required) => new()
    {
        Key = key,
        Label = label,
        Required = required
    };

    private static string GetRequired(IReadOnlyDictionary<string, string> values, string key) =>
        GetOptional(values, key) ?? throw new ArgumentException($"{key} is required.");

    private static string? GetOptional(IReadOnlyDictionary<string, string> values, string key) =>
        values.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : null;
}

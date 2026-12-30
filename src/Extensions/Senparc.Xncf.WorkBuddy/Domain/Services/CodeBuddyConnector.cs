/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: CodeBuddyConnector.cs
    File description: Senparc.Xncf.WorkBuddy.Domain.Services related implementation

    Created by: Senparc - 20261209

    Modified by: Senparc - 20261227
    Change description: v0.1.1-preview.11 Extend WorkBuddy integration and administration capabilities.

----------------------------------------------------------------*/

using System.Text.Json;
using Senparc.AI.WorkBuddy;
using Senparc.Xncf.Connectors.Abstractions;
using Senparc.Xncf.WorkBuddy;

namespace Senparc.Xncf.WorkBuddy.Domain.Services;

public sealed class CodeBuddyConnector(WorkBuddyRunService runs) : IConnectorProvider
{
    public const string ProviderKey = "codebuddy";
    public const string LegacyProviderKey = "workbuddy";

    public static bool IsLegacyConfiguration(IReadOnlyDictionary<string, string> values) =>
        values.ContainsKey("baseAddress") || values.ContainsKey("apiPrefix");

    public ConnectorDescriptor Describe() => new()
    {
        Key = ProviderKey,
        Name = WorkBuddyResource.Get("Connector.CodeBuddy.Name", "CodeBuddy Code"),
        Description = WorkBuddyResource.Get(
            "Connector.CodeBuddy.Description",
            "Run bounded tasks through the CodeBuddy Code local HTTP API and inspect the run lifecycle."),
        Icon = "fa fa-terminal",
        Fields =
        [
            new()
            {
                Key = "baseAddress",
                Label = WorkBuddyResource.Get("Connector.CodeBuddy.BaseAddress", "CodeBuddy Code API address"),
                Description = WorkBuddyResource.Get(
                    "Connector.CodeBuddy.BaseAddress.Description",
                    "Use the CodeBuddy Code server address. The default is the local beta HTTP API."),
                Required = true,
                Placeholder = "http://127.0.0.1:8080"
            },
            new()
            {
                Key = "apiPrefix",
                Label = WorkBuddyResource.Get("Connector.CodeBuddy.ApiPrefix", "API prefix"),
                Description = WorkBuddyResource.Get(
                    "Connector.CodeBuddy.ApiPrefix.Description",
                    "The REST prefix used by CodeBuddy Code."),
                Placeholder = "/api/v1"
            },
            new()
            {
                Key = "bearerToken",
                Label = WorkBuddyResource.Get("Connector.CodeBuddy.BearerToken", "Bearer token"),
                Description = WorkBuddyResource.Get(
                    "Connector.CodeBuddy.BearerToken.Description",
                    "Optional token. It is protected by the Connector module before persistence."),
                Kind = ConnectorFieldKind.Secret
            },
            new()
            {
                Key = "timeoutSeconds",
                Label = WorkBuddyResource.Get("Connector.CodeBuddy.TimeoutSeconds", "Timeout seconds"),
                Description = WorkBuddyResource.Get(
                    "Connector.CodeBuddy.TimeoutSeconds.Description",
                    "Bound the HTTP connection and command startup timeout."),
                Placeholder = "60"
            }
        ],
        Actions =
        [
            Action("run-task", "Connector.CodeBuddy.Action.RunTask",
                "Start a bounded CodeBuddy Code task.",
                Parameter("prompt", "Prompt", true),
                Parameter("sessionId", "Session ID", false),
                Parameter("workingDirectory", "Working directory", false)),
            Action("list-sessions", "Connector.CodeBuddy.Action.ListSessions",
                "List sessions available to the CodeBuddy Code account."),
            Action("get-status", "Connector.CodeBuddy.Action.GetStatus",
                "Read a locally tracked CodeBuddy Code run.",
                Parameter("runId", "Run ID", true)),
            Action("cancel-run", "Connector.CodeBuddy.Action.CancelRun",
                "Cancel a running CodeBuddy Code task.",
                Parameter("runId", "Run ID", true))
        ]
    };

    public async Task<ConnectorTestResult> TestAsync(
        IReadOnlyDictionary<string, string> configuration,
        CancellationToken cancellationToken)
    {
        try
        {
            var capabilities = await runs.TestAsync(
                WorkBuddyConnectionOptions.From(configuration),
                cancellationToken).ConfigureAwait(false);
            return new ConnectorTestResult(
                true,
                $"Connected. runs={capabilities.SupportsRuns}; stream={capabilities.SupportsRunStream}; " +
                $"cancel={capabilities.SupportsCancellation}; sessions={capabilities.SupportsSessions}.");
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
        var options = WorkBuddyConnectionOptions.From(context.Configuration);
        try
        {
            switch (context.ActionKey)
            {
                case "run-task":
                    var run = await runs.StartAsync(
                        options,
                        new WorkBuddyRunRequest
                        {
                            Prompt = GetRequired(context.Arguments, "prompt"),
                            SessionId = GetOptional(context.Arguments, "sessionId"),
                            WorkingDirectory = GetOptional(context.Arguments, "workingDirectory")
                        },
                        cancellationToken: cancellationToken).ConfigureAwait(false);
                    return ConnectorInvocationResult.Ok(JsonSerializer.Serialize(new
                    {
                        kind = "admin-chat-action",
                        actions = new[]
                        {
                            new
                            {
                                type = "codebuddy-run",
                                task = new
                                {
                                    RunId = run.Id,
                                    RemoteRunId = run.RemoteRunId,
                                    Prompt = run.Prompt,
                                    Status = run.Status.ToString()
                                }
                            }
                        }
                    }));
                case "list-sessions":
                    return ConnectorInvocationResult.Ok(JsonSerializer.Serialize(
                        await runs.ListSessionsAsync(options, cancellationToken).ConfigureAwait(false)));
                case "get-status":
                    var snapshot = await runs.GetAsync(
                        GetRequired(context.Arguments, "runId"),
                        cancellationToken: cancellationToken).ConfigureAwait(false);
                    return snapshot == null
                        ? ConnectorInvocationResult.Fail("CodeBuddy Code run was not found.")
                        : ConnectorInvocationResult.Ok(JsonSerializer.Serialize(snapshot));
                case "cancel-run":
                    var cancelled = await runs.CancelAsync(
                        GetRequired(context.Arguments, "runId"),
                        cancellationToken: cancellationToken).ConfigureAwait(false);
                    return ConnectorInvocationResult.Ok(JsonSerializer.Serialize(new { cancelled }));
                default:
                    return ConnectorInvocationResult.Fail($"Unsupported CodeBuddy Code action: {context.ActionKey}");
            }
        }
        catch (Exception exception)
        {
            return ConnectorInvocationResult.Fail(exception.Message);
        }
    }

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

    private static string GetRequired(IReadOnlyDictionary<string, string> values, string key)
        => GetOptional(values, key)
           ?? throw new ArgumentException($"{key} is required.");

    private static string? GetOptional(IReadOnlyDictionary<string, string> values, string key)
        => values.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : null;
}

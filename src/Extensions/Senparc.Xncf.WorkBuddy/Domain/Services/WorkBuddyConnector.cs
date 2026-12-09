using System.Text.Json;
using Senparc.AI.WorkBuddy;
using Senparc.Xncf.Connectors.Abstractions;

namespace Senparc.Xncf.WorkBuddy.Domain.Services;

public sealed class WorkBuddyConnector(WorkBuddyRunService runs) : IConnectorProvider
{
    public const string ProviderKey = "workbuddy";

    public ConnectorDescriptor Describe() => new()
    {
        Key = ProviderKey,
        Name = "WorkBuddy",
        Description = "Run bounded tasks through a configured WorkBuddy HTTP API and inspect the run lifecycle.",
        Icon = "fa fa-terminal",
        Fields =
        [
            new()
            {
                Key = "baseAddress",
                Label = "WorkBuddy API address",
                Description = "Use the WorkBuddy server address. The default is the local beta HTTP API.",
                Required = true,
                Placeholder = "http://127.0.0.1:8080"
            },
            new()
            {
                Key = "apiPrefix",
                Label = "API prefix",
                Description = "The REST prefix used by WorkBuddy.",
                Placeholder = "/api/v1"
            },
            new()
            {
                Key = "bearerToken",
                Label = "Bearer token",
                Description = "Optional token. It is protected by the Connector module before persistence.",
                Kind = ConnectorFieldKind.Secret
            },
            new()
            {
                Key = "timeoutSeconds",
                Label = "Timeout seconds",
                Description = "Bound the HTTP connection and command startup timeout.",
                Placeholder = "60"
            }
        ],
        Actions =
        [
            Action("run-task", "Run task", "Start a bounded WorkBuddy task.",
                Parameter("prompt", "Prompt", true),
                Parameter("sessionId", "Session ID", false),
                Parameter("workingDirectory", "Working directory", false)),
            Action("list-sessions", "List sessions", "List sessions available to the WorkBuddy account."),
            Action("get-status", "Get run status", "Read a locally tracked WorkBuddy run.",
                Parameter("runId", "Run ID", true)),
            Action("cancel-run", "Cancel run", "Cancel a running WorkBuddy task.",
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
                                type = "workbuddy-run",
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
                        ? ConnectorInvocationResult.Fail("WorkBuddy run was not found.")
                        : ConnectorInvocationResult.Ok(JsonSerializer.Serialize(snapshot));
                case "cancel-run":
                    var cancelled = await runs.CancelAsync(
                        GetRequired(context.Arguments, "runId"),
                        cancellationToken: cancellationToken).ConfigureAwait(false);
                    return ConnectorInvocationResult.Ok(JsonSerializer.Serialize(new { cancelled }));
                default:
                    return ConnectorInvocationResult.Fail($"Unsupported WorkBuddy action: {context.ActionKey}");
            }
        }
        catch (Exception exception)
        {
            return ConnectorInvocationResult.Fail(exception.Message);
        }
    }

    private static ConnectorActionDescriptor Action(
        string key,
        string name,
        string description,
        params ConnectorParameterDescriptor[] parameters) => new()
    {
        Key = key,
        Name = name,
        Description = description,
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

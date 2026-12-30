/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: Microsoft365Connector.cs
    File description: Microsoft 365 Web OAuth connector for per-user Microsoft Graph access

    Created by: Senparc - 20261203

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261218
    Change description: v1.1.0-preview.5 Improve connector action selection and OAuth result handling.

    Modified by: Senparc - 20261218
    Change description: Add mail-folder and Mail.ReadWrite actions with delegated-scope metadata.

    Modified by: Senparc - 20261227
    Change description: v1.1.0-preview.5 Extend Senparc.Xncf.Connectors capabilities and integration behavior.

----------------------------------------------------------------*/

using System.Text.Json;
using Senparc.Xncf.Connectors.Abstractions;

namespace Senparc.Xncf.Connectors.Domain.Services;

public sealed class Microsoft365Connector(Microsoft365ConnectorService service) : IConnectorProvider
{
    public const string ProviderKey = "microsoft-365";
    public const string ReadDailyBriefAction = "read-daily-brief";
    public const string ReadMailAction = "read-mail";
    public const string ReadCalendarAction = "read-calendar";
    public const string ReadPlannerAction = "read-planner-tasks";
    public const string ReadTodoAction = "read-todo-tasks";
    public const string ListMailFoldersAction = "list-mail-folders";
    public const string CreateMailDraftAction = "create-mail-draft";
    public const string UpdateMailAction = "update-mail";
    public const string DeleteMailAction = "delete-mail";
    public const string SendMailAction = "send-mail-to-self";

    public ConnectorDescriptor Describe() => new()
    {
        Key = ProviderKey,
        Name = ConnectorsResource.Get("Connector.M365.Name", "Microsoft 365"),
        Description = ConnectorsResource.Get(
            "Connector.M365.Description",
            "Read the signed-in user's Outlook, Planner, and To Do data through delegated Microsoft Graph authorization."),
        Icon = "fa fa-windows",
        Fields =
        [
            new()
            {
                Key = "clientId",
                Label = ConnectorsResource.Get("Connector.M365.ClientId", "Application (client) ID"),
                Description = ConnectorsResource.Get(
                    "Connector.M365.ClientId.Description",
                    "The Entra application (client) ID for the Entra Web platform. Do not enter the Object ID or secret ID."),
                Required = true,
                Placeholder = "00000000-0000-0000-0000-000000000000"
            },
            new()
            {
                Key = "clientSecret",
                Label = ConnectorsResource.Get("Connector.M365.ClientSecret", "Client secret"),
                Description = ConnectorsResource.Get(
                    "Connector.M365.ClientSecret.Description",
                    "Create this secret under Certificates & secrets in the Entra app registration. It is encrypted and stored only on this server."),
                Kind = ConnectorFieldKind.Secret,
                Required = true,
                Placeholder = "Paste the client secret value, not its secret ID"
            },
            new()
            {
                Key = "tenantId",
                Label = ConnectorsResource.Get("Connector.M365.TenantId", "Tenant ID"),
                Description = ConnectorsResource.Get(
                    "Connector.M365.TenantId.Description",
                    "Use the organization's directory tenant ID, or organizations for a multi-tenant organizational app."),
                Required = true,
                Placeholder = "organizations"
            }
        ],
        Actions =
        [
            Action(ReadDailyBriefAction, "Connector.M365.Action.DailyBrief",
                "Read a normalized daily brief from Outlook, Planner, and To Do.",
                Parameter("startTime", "Start time", false),
                Parameter("endTime", "End time", false)),
            Action(ReadMailAction, "Connector.M365.Action.Mail",
                "Read the signed-in user's recent Outlook mail metadata.",
                Parameter("startTime", "Start time", false),
                Parameter("endTime", "End time", false),
                Parameter("folderId", "Mail folder ID", false)),
            Action(ReadCalendarAction, "Connector.M365.Action.Calendar",
                "Read the signed-in user's Outlook calendar events.",
                Parameter("startTime", "Start time", false),
                Parameter("endTime", "End time", false)),
            Action(ReadPlannerAction, "Connector.M365.Action.Planner",
                "Read Planner tasks assigned to the signed-in user."),
            Action(ReadTodoAction, "Connector.M365.Action.Todo",
                "Read the signed-in user's Microsoft To Do task lists and tasks."),
            Action(ListMailFoldersAction, "Connector.M365.Action.MailFolders",
                "List the signed-in user's Outlook mail folders."),
            Action(CreateMailDraftAction, "Connector.M365.Action.CreateMailDraft",
                "Create an Outlook mail draft.",
                Parameter("subject", "Subject", true),
                Parameter("body", "Body", true)),
            Action(UpdateMailAction, "Connector.M365.Action.UpdateMail",
                "Update an Outlook message.",
                Parameter("messageId", "Message ID", true),
                Parameter("subject", "Subject", false),
                Parameter("body", "Body", false),
                Parameter("isRead", "Read state", false)),
            Action(DeleteMailAction, "Connector.M365.Action.DeleteMail",
                "Delete an Outlook message.",
                Parameter("messageId", "Message ID", true)),
            Action(SendMailAction, "Connector.M365.Action.SendMail",
                "Send a summary to the signed-in user's own mailbox. This action requires separate Mail.Send authorization.",
                Parameter("subject", "Subject", true),
                Parameter("body", "Body", true))
        ]
    };

    public Task<ConnectorTestResult> TestAsync(
        IReadOnlyDictionary<string, string> configuration,
        CancellationToken cancellationToken) =>
        Task.FromResult(new ConnectorTestResult(
            false,
            ConnectorsResource.Get(
                "Connector.M365.ConnectFirst",
                "Save the connector, then choose Connect Microsoft 365 and test again.")));

    public async Task<ConnectorInvocationResult> InvokeAsync(
        ConnectorInvocationContext context,
        CancellationToken cancellationToken)
    {
        try
        {
            var output = await service.InvokeAsync(
                    context.InstanceId,
                    context.ActionKey,
                    context.Arguments,
                    cancellationToken)
                .ConfigureAwait(false);
            return ConnectorInvocationResult.Ok(output);
        }
        catch (Microsoft365ConnectorException ex)
        {
            return ConnectorInvocationResult.Fail(ex.Message);
        }
    }

    public static bool IsSafeReadAction(string actionKey) =>
        actionKey is ReadDailyBriefAction or ReadMailAction or ReadCalendarAction
            or ReadPlannerAction or ReadTodoAction or ListMailFoldersAction;

    private static ConnectorActionDescriptor Action(
        string key,
        string nameKey,
        string description,
        params ConnectorParameterDescriptor[] parameters) => new()
    {
        Key = key,
        Name = ConnectorsResource.Get(nameKey, description),
        Description = ConnectorsResource.Get(nameKey + ".Description", description),
        Parameters = parameters
    };

    private static ConnectorParameterDescriptor Parameter(string key, string label, bool required) => new()
    {
        Key = key,
        Label = label,
        Required = required
    };
}

public sealed class Microsoft365ConnectorException : InvalidOperationException
{
    public Microsoft365ConnectorException(string message) : base(message)
    {
    }

    public Microsoft365ConnectorException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: NeuCharWorkflowManagementToolFactory.cs
    File description: Approval-gated AI Workflow creation tools

    Created by: Senparc - 20261119

    Modified by: Senparc - 20261119
    Change description: v0.12.29 Localized administration, chat, and workflow surfaces

    Modified by: Senparc - 20261127
    Change description: v0.12.30 Added StartChatToolTask for admin-driven chat-tool runs with async task monitoring

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 enhance workspace runtime capabilities in NeuCharChat

    Modified by: Senparc - 20261203
    Change description: v1.0.1-preview.3 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.2-preview.4 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20270102
    Change description: v1.2.1-preview.11 Refine responsive chat layout and align user messages.

----------------------------------------------------------------*/

using Microsoft.Extensions.AI;
using Microsoft.Extensions.Localization;
using Senparc.Xncf.NeuCharChat;
using Senparc.Xncf.NeuCharWorkflow.Abstractions.Workflow;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.NeuCharChat.Domain.Services;

/// <summary>
/// Exposes Workflow design metadata and creation only to the native NeuCharChat
/// Harness. Saving is wrapped in ApprovalRequiredAIFunction so the model cannot
/// create or enable a Workflow without an explicit administrator decision.
/// </summary>
public static class NeuCharWorkflowManagementToolFactory
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Creates workflow capability/validation tools and an approval-required
    /// workflow creation tool for an administrator.
    /// </summary>
    /// <param name="provider">The workflow creation provider.</param>
    /// <param name="adminUserId">The administrator owner.</param>
    /// <param name="localizer">Optional resource localizer.</param>
    /// <returns>The AI function collection.</returns>
    public static IReadOnlyList<AIFunction> Create(
        IWorkflowCreationProvider provider,
        int adminUserId,
        IStringLocalizer<NeuCharChatResource>? localizer = null)
    {
        ArgumentNullException.ThrowIfNull(provider);
        if (adminUserId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(adminUserId));
        }

        var tools = new List<AIFunction>
        {
            new CapabilitiesTool(provider, adminUserId, localizer),
            new DefinitionTool(provider, adminUserId, localizer, validateOnly: true)
        };

        var createTool = new DefinitionTool(provider, adminUserId, localizer, validateOnly: false);
        tools.Add(new ApprovalRequiredAIFunction(createTool));
        return tools;
    }

    private abstract class WorkflowToolBase : AIFunction
    {
        protected readonly IWorkflowCreationProvider Provider;
        protected readonly int AdminUserId;
        protected readonly IStringLocalizer<NeuCharChatResource>? Localizer;

        protected WorkflowToolBase(
            IWorkflowCreationProvider provider,
            int adminUserId,
            IStringLocalizer<NeuCharChatResource>? localizer)
        {
            Provider = provider;
            AdminUserId = adminUserId;
            Localizer = localizer;
        }

        /// <summary>
        /// Resolves a localized resource value or returns its fallback text.
        /// </summary>
        /// <param name="key">The resource key.</param>
        /// <param name="fallback">The fallback text.</param>
        /// <returns>The localized or fallback value.</returns>
        protected string Text(string key, string fallback) =>
            Localizer?[key].ResourceNotFound == false
                ? Localizer[key].Value
                : fallback;

        /// <summary>
        /// Converts one AI argument to invariant string input.
        /// </summary>
        /// <param name="arguments">The AI argument collection.</param>
        /// <param name="name">The argument name.</param>
        /// <returns>The string value, or an empty string.</returns>
        protected static string StringArgument(AIFunctionArguments arguments, string name) =>
            arguments != null && arguments.TryGetValue(name, out var value)
                ? value switch
                {
                    null => string.Empty,
                    string text => text,
                    JsonElement element when element.ValueKind == JsonValueKind.String => element.GetString() ?? string.Empty,
                    JsonElement element => element.GetRawText(),
                    _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty
                }
                : string.Empty;

        /// <summary>
        /// Converts one AI argument to a boolean, returning the supplied fallback
        /// for missing or unparseable values.
        /// </summary>
        /// <param name="arguments">The AI argument collection.</param>
        /// <param name="name">The argument name.</param>
        /// <param name="fallback">The fallback value.</param>
        /// <returns>The parsed boolean or fallback.</returns>
        protected static bool BoolArgument(AIFunctionArguments arguments, string name, bool fallback) =>
            arguments != null && arguments.TryGetValue(name, out var value)
                ? value switch
                {
                    bool boolean => boolean,
                    JsonElement element when element.ValueKind is JsonValueKind.True or JsonValueKind.False =>
                        element.GetBoolean(),
                    _ when bool.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), out var parsed) => parsed,
                    _ => fallback
                }
                : fallback;

        /// <summary>
        /// Serializes an anonymous schema object into a detached JSON element.
        /// </summary>
        /// <param name="value">The schema object.</param>
        /// <returns>The serialized JSON schema element.</returns>
        protected static JsonElement Schema(object value)
        {
            using var document = JsonDocument.Parse(JsonSerializer.Serialize(value, SerializerOptions));
            return document.RootElement.Clone();
        }
    }

    private sealed class CapabilitiesTool : WorkflowToolBase
    {
        public CapabilitiesTool(
            IWorkflowCreationProvider provider,
            int adminUserId,
            IStringLocalizer<NeuCharChatResource>? localizer)
            : base(provider, adminUserId, localizer)
        {
        }

        public override string Name => "workflow_get_creation_capabilities";

        public override string Description =>
            Text(
                "NeuCharChat.WorkflowCreation.Capabilities.Description",
                "List the safe trigger, node, and FunctionRender choices available for AI Workflow creation. Call this before designing a graph.");

        public override JsonElement JsonSchema => Schema(new
        {
            type = "object",
            properties = new { },
            additionalProperties = false
        });

        protected override async ValueTask<object?> InvokeCoreAsync(
            AIFunctionArguments arguments,
            CancellationToken cancellationToken)
        {
            var capabilities = await Provider
                .GetCapabilitiesAsync(AdminUserId, cancellationToken)
                .ConfigureAwait(false);
            return JsonSerializer.Serialize(capabilities, SerializerOptions);
        }
    }

    private sealed class DefinitionTool : WorkflowToolBase
    {
        private readonly bool _validateOnly;

        public DefinitionTool(
            IWorkflowCreationProvider provider,
            int adminUserId,
            IStringLocalizer<NeuCharChatResource>? localizer,
            bool validateOnly)
            : base(provider, adminUserId, localizer)
        {
            _validateOnly = validateOnly;
        }

        public override string Name =>
            _validateOnly ? "workflow_validate_creation" : "workflow_create";

        public override string Description =>
            _validateOnly
                ? Text(
                    "NeuCharChat.WorkflowCreation.Validate.Description",
                    "Validate a proposed safe Workflow graph without saving it. The graph must contain one matching trigger and one end node.")
                : Text(
                    "NeuCharChat.WorkflowCreation.Create.Description",
                    "Create and optionally enable a validated Workflow. This operation always requires explicit administrator approval.");

        public override JsonElement JsonSchema => Schema(new
        {
            type = "object",
            properties = new
            {
                name = new
                {
                    type = "string",
                    description = Text(
                        "NeuCharChat.WorkflowCreation.Name",
                        "Workflow name, at most 200 characters.")
                },
                description = new
                {
                    type = "string",
                    description = Text(
                        "NeuCharChat.WorkflowCreation.DescriptionField",
                        "Optional Workflow description.")
                },
                triggerType = new
                {
                    type = "string",
                    @enum = new[] { "manual", "interval" },
                    description = Text(
                        "NeuCharChat.WorkflowCreation.Trigger",
                        "Use manual for operator-triggered Workflows, or interval with a daily fixed-time schedule.")
                },
                triggerConfigJson = new
                {
                    type = "string",
                    description = Text(
                        "NeuCharChat.WorkflowCreation.TriggerConfig",
                        "Required for interval triggers. Use {\"scheduleMode\":\"daily\",\"dailyHour\":9,\"dailyMinute\":0,\"timeZone\":\"Asia/Shanghai\"}.")
                },
                graphJson = new
                {
                    type = "string",
                    description = Text(
                        "NeuCharChat.WorkflowCreation.Graph",
                        "JSON graph with nodes and edges. Use node types and FunctionRender references returned by workflow_get_creation_capabilities.")
                },
                enabled = new
                {
                    type = "boolean",
                    description = Text(
                        "NeuCharChat.WorkflowCreation.Enabled",
                        "Enable after creation. Daily scheduled Workflows start automatically at the configured time.")
                }
            },
            required = new[] { "name", "graphJson" },
            additionalProperties = false
        });

        public override JsonElement? ReturnJsonSchema =>
            Schema(new { type = "object" });

        protected override async ValueTask<object?> InvokeCoreAsync(
            AIFunctionArguments arguments,
            CancellationToken cancellationToken)
        {
            var request = new WorkflowCreationRequest(
                StringArgument(arguments, "name"),
                StringArgument(arguments, "description"),
                string.IsNullOrWhiteSpace(StringArgument(arguments, "triggerType"))
                    ? "manual"
                    : StringArgument(arguments, "triggerType"),
                StringArgument(arguments, "graphJson"),
                BoolArgument(arguments, "enabled", true),
                StringArgument(arguments, "triggerConfigJson"));

            if (_validateOnly)
            {
                var validation = await Provider
                    .ValidateAsync(AdminUserId, request, cancellationToken)
                    .ConfigureAwait(false);
                return JsonSerializer.Serialize(validation, SerializerOptions);
            }

            var result = await Provider
                .CreateAsync(AdminUserId, request, cancellationToken)
                .ConfigureAwait(false);
            return JsonSerializer.Serialize(result, SerializerOptions);
        }
    }
}

/*----------------------------------------------------------------
    Copyright (C) 2026 Senparc

    File name: Register.ChatTool.cs
    File description: AdminChat command registration and chat tool services

    Created by: Senparc - 20261125

    Modified by: Senparc - 20261127
    Change description: v0.5.0.0 Added StartChatToolTask for admin-driven chat-tool runs with async task monitoring

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 fix: revert Senparc.AI version to 0.27.4 and enhance JSON action extraction

----------------------------------------------------------------*/

using Microsoft.Extensions.DependencyInjection;
using Senparc.Ncf.XncfBase.ChatTools;
using Senparc.Xncf.NeuCharWorkflow.Application.ChatTools;
using Senparc.Xncf.NeuCharWorkflow.OHS.Local.AppService;
using System.Collections.Generic;

namespace Senparc.Xncf.NeuCharWorkflow;

public partial class Register : IChatTool
{
    /// <summary>
    /// Returns the AdminChat workflow run/edit command definitions and their callable functions.
    /// </summary>
    /// <returns>The workflow-related chat tools.</returns>
    public IReadOnlyCollection<ChatToolDefinition> GetChatTools()
    {
        return new[]
        {
            new ChatToolDefinition
            {
                Command = "/run-workflow",
                Label = NeuCharWorkflowResource.Get(
                    "AdminChat.Command.RunWorkflow",
                    "Run a Workflow"),
                Hint = NeuCharWorkflowResource.Get(
                    "AdminChat.Command.RunWorkflowHint",
                    "Describe the task or provide --id=<workflowId>"),
                ModuleName = MenuName,
                ModuleUid = Uid,
                Parameters = new[]
                {
                    new ChatToolParameterDefinition
                    {
                        Name = "id",
                        Label = NeuCharWorkflowResource.Get(
                            "AdminChat.Command.Workflow.Parameter.Id",
                            "Workflow"),
                        Hint = NeuCharWorkflowResource.Get(
                            "AdminChat.Command.Workflow.Parameter.IdHint",
                            "Choose a workflow owned by the current administrator"),
                        Placeholder = "workflowId",
                        Prefix = "--id=",
                        OptionsProviderType = typeof(WorkflowChatToolParameterOptionsProvider)
                    },
                    new ChatToolParameterDefinition
                    {
                        Name = "input",
                        Label = NeuCharWorkflowResource.Get(
                            "AdminChat.Command.RunWorkflow.Parameter.Input",
                            "Workflow input"),
                        Hint = NeuCharWorkflowResource.Get(
                            "AdminChat.Command.RunWorkflow.Parameter.InputHint",
                            "Enter optional input for this run"),
                        Placeholder = NeuCharWorkflowResource.Get(
                            "AdminChat.Command.RunWorkflow.Parameter.InputPlaceholder",
                            "Describe the input or task"),
                        IsPositional = true,
                        Order = 2
                    }
                },
                Functions = new[]
                {
                    new ChatToolFunctionDefinition
                    {
                        DeclaringType = typeof(NeuCharWorkflowChatToolAppService),
                        MethodName = nameof(NeuCharWorkflowChatToolAppService.SearchWorkflows)
                    },
                    new ChatToolFunctionDefinition
                    {
                        DeclaringType = typeof(NeuCharWorkflowChatToolAppService),
                        MethodName = nameof(NeuCharWorkflowChatToolAppService.StartWorkflow)
                    }
                },
                Instructions = """

[Workflow Run Command]
The user asked to start an existing NeuChar Workflow owned by the current administrator.
1. Parse an explicit --id value or use SearchWorkflows to find a semantic match by name and description.
2. If more than one candidate is plausible, show the candidates and ask which one to use.
3. Pass the user's remaining text as workflow input and call StartWorkflow exactly once.
4. StartWorkflow returns admin-chat action metadata. The user will see a live preview with Workflow status and native HIL interaction. Report it as running and do not claim completion.
5. Do not create, edit, delete, or import a workflow in this command.
6. Use the exact StartWorkflow argument keys `id` and `input`. For `/run-workflow --id=123 text`, pass `id=123` and pass the exact text after the `--id=123` option as `input`; do not pass the slash command itself as input.
"""
            },
            new ChatToolDefinition
            {
                Command = "/edit-workflow",
                Label = NeuCharWorkflowResource.Get(
                    "AdminChat.Command.EditWorkflow",
                    "Assist with Workflow editing"),
                Hint = NeuCharWorkflowResource.Get(
                    "AdminChat.Command.EditWorkflowHint",
                    "Provide --id=<workflowId> and describe the change"),
                ModuleName = MenuName,
                ModuleUid = Uid,
                Parameters = new[]
                {
                    new ChatToolParameterDefinition
                    {
                        Name = "id",
                        Label = NeuCharWorkflowResource.Get(
                            "AdminChat.Command.Workflow.Parameter.Id",
                            "Workflow"),
                        Hint = NeuCharWorkflowResource.Get(
                            "AdminChat.Command.Workflow.Parameter.IdHint",
                            "Choose a workflow owned by the current administrator"),
                        Placeholder = "workflowId",
                        Prefix = "--id=",
                        Required = true,
                        OptionsProviderType = typeof(WorkflowChatToolParameterOptionsProvider)
                    },
                    new ChatToolParameterDefinition
                    {
                        Name = "revision",
                        Label = NeuCharWorkflowResource.Get(
                            "AdminChat.Command.EditWorkflow.Parameter.Revision",
                            "Revision"),
                        Hint = NeuCharWorkflowResource.Get(
                            "AdminChat.Command.EditWorkflow.Parameter.RevisionHint",
                            "Optional expected revision for optimistic concurrency"),
                        Placeholder = "1",
                        Prefix = "--revision=",
                        Order = 2
                    },
                    new ChatToolParameterDefinition
                    {
                        Name = "change",
                        Label = NeuCharWorkflowResource.Get(
                            "AdminChat.Command.EditWorkflow.Parameter.Change",
                            "Requested change"),
                        Hint = NeuCharWorkflowResource.Get(
                            "AdminChat.Command.EditWorkflow.Parameter.ChangeHint",
                            "Describe the smallest workflow change to apply"),
                        Placeholder = NeuCharWorkflowResource.Get(
                            "AdminChat.Command.EditWorkflow.Parameter.ChangePlaceholder",
                            "Describe the requested change"),
                        IsPositional = true,
                        Required = true,
                        Order = 3
                    }
                },
                Functions = new[]
                {
                    new ChatToolFunctionDefinition
                    {
                        DeclaringType = typeof(NeuCharWorkflowChatToolAppService),
                        MethodName = nameof(NeuCharWorkflowChatToolAppService.SearchWorkflows)
                    },
                    new ChatToolFunctionDefinition
                    {
                        DeclaringType = typeof(NeuCharWorkflowChatToolAppService),
                        MethodName = nameof(NeuCharWorkflowChatToolAppService.InspectWorkflow)
                    },
                    new ChatToolFunctionDefinition
                    {
                        DeclaringType = typeof(NeuCharWorkflowChatToolAppService),
                        MethodName = nameof(NeuCharWorkflowChatToolAppService.ApplyWorkflowEdit)
                    }
                },
                Instructions = """

[Workflow Editing Assistant]
Help the user edit an existing NeuChar Workflow. Only this command's explicit tools are available.
1. Resolve the workflow by explicit --id and optional --revision, or SearchWorkflows, then call InspectWorkflow.
2. Review the masked graph and the current revision. Never reconstruct protected parameter values.
3. For a clear, concrete request, produce the smallest valid graph change and call ApplyWorkflowEdit with the inspected revision exactly once; this creates a ChangeSet proposal and does not publish the Workflow.
4. If the requested change is ambiguous, or if a revision conflict occurs, stop and ask; do not create another workflow.
5. Preserve masked secret placeholders and existing workflow identity, trigger, enabled state, variables and unrelated nodes.
6. Never call StartWorkflow from this command. After proposing, report the ChangeSet id and tell the user that approval and promotion are still required.
7. Never ask for or synthesize credentials or external-resume secrets.
8. Use the exact editing argument keys `id`, `revision`, and `change`. `change` must contain the replacement graph JSON returned or constructed from the inspected graph.
"""
            }
        };
    }

    /// <summary>
    /// Registers dynamic workflow chat-tool option providers.
    /// </summary>
    /// <param name="services">The dependency injection service collection.</param>
    private static void AddChatToolServices(IServiceCollection services)
    {
        services.AddScoped<WorkflowChatToolParameterOptionsProvider>();
        services.AddScoped<IChatToolAsyncActionMonitor, WorkflowRunChatToolAsyncActionMonitor>();
    }
}

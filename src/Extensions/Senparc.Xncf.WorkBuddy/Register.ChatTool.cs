/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Register.ChatTool.cs
    File description: Senparc.Xncf.WorkBuddy related implementation

    Created by: Senparc - 20261209

    Modified by: Senparc - 20261227
    Change description: v0.1.1-preview.11 Extend WorkBuddy integration and administration capabilities.

----------------------------------------------------------------*/

using Microsoft.Extensions.DependencyInjection;
using Senparc.Ncf.XncfBase.ChatTools;
using Senparc.Xncf.WorkBuddy.Application.ChatTools;

namespace Senparc.Xncf.WorkBuddy;

public partial class Register : IChatTool
{
    public IReadOnlyCollection<ChatToolDefinition> GetChatTools()
    {
        return
        [
            new ChatToolDefinition
            {
                Command = "/run-codebuddy",
                Label = "Run CodeBuddy Code",
                Hint = "Start a bounded CodeBuddy Code task and open its live status preview.",
                ModuleName = MenuName,
                ModuleUid = Uid,
                Parameters =
                [
                    new ChatToolParameterDefinition
                    {
                        Name = "prompt",
                        Label = "Prompt",
                        Hint = "Describe the task for CodeBuddy Code.",
                        IsPositional = true,
                        Required = true,
                        Order = 1
                    }
                ],
                Functions =
                [
                    new ChatToolFunctionDefinition
                    {
                        DeclaringType = typeof(WorkBuddyChatToolAppService),
                        MethodName = nameof(WorkBuddyChatToolAppService.StartWorkBuddy)
                    }
                ],
                Instructions = """
[CodeBuddy Code Run Command]
Start exactly one bounded CodeBuddy Code task.
1. Pass the user's remaining text as Prompt.
2. Do not claim completion; the function returns a running action preview.
3. Do not use PTY, shell, worker, daemon, or permission-bypass operations.
"""
            },
            new ChatToolDefinition
            {
                Command = "/codebuddy-status",
                Label = "CodeBuddy Code status",
                Hint = "Read a CodeBuddy Code run status by run ID.",
                ModuleName = MenuName,
                ModuleUid = Uid,
                Parameters =
                [
                    new ChatToolParameterDefinition
                    {
                        Name = "runId",
                        Label = "Run ID",
                        Required = true,
                        Prefix = "--runId="
                    }
                ],
                Functions =
                [
                    new ChatToolFunctionDefinition
                    {
                        DeclaringType = typeof(WorkBuddyChatToolAppService),
                        MethodName = nameof(WorkBuddyChatToolAppService.GetWorkBuddyStatus)
                    }
                ]
            },
            new ChatToolDefinition
            {
                Command = "/codebuddy-cancel",
                Label = "Cancel CodeBuddy Code run",
                Hint = "Cancel a running CodeBuddy Code task.",
                ModuleName = MenuName,
                ModuleUid = Uid,
                Parameters =
                [
                    new ChatToolParameterDefinition
                    {
                        Name = "runId",
                        Label = "Run ID",
                        Required = true,
                        Prefix = "--runId="
                    }
                ],
                Functions =
                [
                    new ChatToolFunctionDefinition
                    {
                        DeclaringType = typeof(WorkBuddyChatToolAppService),
                        MethodName = nameof(WorkBuddyChatToolAppService.CancelWorkBuddy)
                    }
                ]
            },
            new ChatToolDefinition
            {
                Command = "/codebuddy-sessions",
                Label = "List CodeBuddy Code sessions",
                Hint = "List sessions from the configured CodeBuddy Code account.",
                ModuleName = MenuName,
                ModuleUid = Uid,
                Functions =
                [
                    new ChatToolFunctionDefinition
                    {
                        DeclaringType = typeof(WorkBuddyChatToolAppService),
                        MethodName = nameof(WorkBuddyChatToolAppService.ListWorkBuddySessions)
                    }
                ]
            }
        ];
    }

    private static void AddChatToolServices(IServiceCollection services)
    {
        services.AddScoped<IChatToolAsyncActionMonitor, WorkBuddyRunChatToolAsyncActionMonitor>();
    }
}

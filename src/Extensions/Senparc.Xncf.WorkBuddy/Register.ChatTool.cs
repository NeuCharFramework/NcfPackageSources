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
                Command = "/run-workbuddy",
                Label = "Run WorkBuddy",
                Hint = "Start a bounded WorkBuddy task and open its live status preview.",
                ModuleName = MenuName,
                ModuleUid = Uid,
                Parameters =
                [
                    new ChatToolParameterDefinition
                    {
                        Name = "prompt",
                        Label = "Prompt",
                        Hint = "Describe the task for WorkBuddy.",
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
[WorkBuddy Run Command]
Start exactly one bounded WorkBuddy task.
1. Pass the user's remaining text as Prompt.
2. Do not claim completion; the function returns a running action preview.
3. Do not use PTY, shell, worker, daemon, or permission-bypass operations.
"""
            },
            new ChatToolDefinition
            {
                Command = "/workbuddy-status",
                Label = "WorkBuddy status",
                Hint = "Read a WorkBuddy run status by run ID.",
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
                Command = "/workbuddy-cancel",
                Label = "Cancel WorkBuddy run",
                Hint = "Cancel a running WorkBuddy task.",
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
                Command = "/workbuddy-sessions",
                Label = "List WorkBuddy sessions",
                Hint = "List sessions from the configured WorkBuddy account.",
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

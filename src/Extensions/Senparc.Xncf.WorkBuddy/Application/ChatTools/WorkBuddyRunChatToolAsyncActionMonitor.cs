/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WorkBuddyRunChatToolAsyncActionMonitor.cs
    File description: Senparc.Xncf.WorkBuddy.Application.ChatTools related implementation

    Created by: Senparc - 20261209

    Modified by: Senparc - 20261227
    Change description: v0.1.1-preview.11 Extend WorkBuddy integration and administration capabilities.

----------------------------------------------------------------*/

using Senparc.Ncf.XncfBase.ChatTools;
using Senparc.Xncf.WorkBuddy.Domain.Services;

namespace Senparc.Xncf.WorkBuddy.Application.ChatTools;

public sealed class WorkBuddyRunChatToolAsyncActionMonitor(
    WorkBuddyRunService runs) : IChatToolAsyncActionMonitor
{
    public bool Supports(ChatToolAsyncAction action)
        => action != null
           && (string.Equals(action.ActionType, "codebuddy-run", StringComparison.OrdinalIgnoreCase)
               || string.Equals(action.ActionType, "workbuddy-run", StringComparison.OrdinalIgnoreCase));

    public async Task<ChatToolAsyncActionState> GetStateAsync(
        ChatToolAsyncAction action,
        CancellationToken cancellationToken = default)
    {
        var snapshot = await runs.GetAsync(action.Target, action.OwnerId, cancellationToken).ConfigureAwait(false);
        if (snapshot == null)
        {
            return new ChatToolAsyncActionState(
                action.ActionType,
                action.Target,
                "failed",
                true,
                "CodeBuddy Code run was not found or is not accessible.",
                null);
        }

        var terminal = snapshot.Status is Senparc.AI.WorkBuddy.WorkBuddyRunStatus.Completed
            or Senparc.AI.WorkBuddy.WorkBuddyRunStatus.Failed
            or Senparc.AI.WorkBuddy.WorkBuddyRunStatus.Cancelled;
        var status = snapshot.Status switch
        {
            Senparc.AI.WorkBuddy.WorkBuddyRunStatus.Completed => "completed",
            Senparc.AI.WorkBuddy.WorkBuddyRunStatus.Failed => "failed",
            Senparc.AI.WorkBuddy.WorkBuddyRunStatus.Cancelled => "cancelled",
            Senparc.AI.WorkBuddy.WorkBuddyRunStatus.Waiting => "waiting-human",
            _ => "running"
        };
        return new ChatToolAsyncActionState(
            action.ActionType,
            action.Target,
            status,
            terminal,
            snapshot.Error ?? snapshot.Output ?? $"CodeBuddy Code {snapshot.Status}.",
            snapshot.Output);
    }
}

/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: RemoteA2AChatAgent.cs
    File description: Adapt A2A task completion to a MAF ChatGroup turn.

    Created by: Senparc - 20261231

    Modified by: Senparc - 20261231
    Change description: v1.1.1-preview.5 Adapt A2A task completion to a MAF ChatGroup turn.

    Modified by: Senparc - 20270102
    Change description: v1.1.1-preview.6 Align the module-reported version with the package version.

----------------------------------------------------------------*/

using A2A;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Senparc.Ncf.Core.Exceptions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.AgentsManager.Domain.Services;

internal sealed class RemoteA2AChatAgent(AIAgent agent, bool streaming, TimeSpan timeout)
    : DelegatingAIAgent(agent)
{
    protected override async Task<AgentResponse> RunCoreAsync(
        IEnumerable<ChatMessage> messages, AgentSession? session, AgentRunOptions? options,
        CancellationToken cancellationToken)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout);
        try
        {
            return await RunToCompletionAsync(messages, session, options, deadline.Token);
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested && deadline.IsCancellationRequested)
        {
            throw new TimeoutException($"A2A turn timed out after {timeout.TotalSeconds} seconds.", ex);
        }
    }

    private async Task<AgentResponse> RunToCompletionAsync(
        IEnumerable<ChatMessage> messages, AgentSession? session, AgentRunOptions? options,
        CancellationToken token)
    {
        session ??= await InnerAgent.CreateSessionAsync(token);
        var response = await InnerAgent.RunAsync(messages, session, options, token);
        var taskId = (response.RawRepresentation as AgentTask)?.Id;
#pragma warning disable MEAI001 // The pinned MAF A2A adapter exposes GetTask via continuation tokens.
        while (response.RawRepresentation is AgentTask task && IsPending(task.Status.State))
        {
            if (string.IsNullOrWhiteSpace(taskId) || response.ContinuationToken == null)
            {
                throw new NcfExceptionBase("A2A 任务缺少续查标识。");
            }

            // A continuation with no messages issues GetTask, never a second SendMessage.
            var continuation = options?.Clone() ?? new AgentRunOptions();
            continuation.ContinuationToken = response.ContinuationToken;
#pragma warning restore MEAI001
            await Task.Delay(TimeSpan.FromMilliseconds(500), token);
            response = await InnerAgent.RunAsync(Array.Empty<ChatMessage>(), session, continuation, token);
            if (response.RawRepresentation is not AgentTask next || next.Id != taskId)
            {
                throw new NcfExceptionBase("A2A 续查返回的任务不匹配。");
            }
        }

        token.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(response.Text)
            && response.RawRepresentation is AgentTask completed
            && CompletedStatusText(completed.Status) is { } reply)
        {
            response.Messages.Add(new ChatMessage(ChatRole.Assistant, reply));
        }
        if (string.IsNullOrWhiteSpace(response.Text))
        {
            throw new NcfExceptionBase("A2A 未返回可展示文本。");
        }
        return response;
    }

    protected override async IAsyncEnumerable<AgentResponseUpdate> RunCoreStreamingAsync(
        IEnumerable<ChatMessage> messages, AgentSession? session, AgentRunOptions? options,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (!streaming)
        {
            var response = await RunCoreAsync(messages, session, options, cancellationToken);
            foreach (var update in response.ToAgentResponseUpdates())
            {
                cancellationToken.ThrowIfCancellationRequested();
                yield return update;
            }
            yield break;
        }

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout);
        var completed = false;
        var hasText = false;
        await foreach (var update in InnerAgent.RunStreamingAsync(messages, session, options, deadline.Token))
        {
            deadline.Token.ThrowIfCancellationRequested();
            var status = update.RawRepresentation switch
            {
                AgentTask task => task.Status,
                TaskStatusUpdateEvent statusUpdate => statusUpdate.Status,
                _ => null
            };
            if (status != null)
            {
                completed = !IsPending(status.State);
                if (!completed) continue;
                if (!hasText && string.IsNullOrWhiteSpace(update.Text)
                    && CompletedStatusText(status) is { } reply)
                {
                    update.Contents.Add(new TextContent(reply));
                }
            }
            else if (update.RawRepresentation is Message)
            {
                completed = true;
            }
            hasText |= !string.IsNullOrWhiteSpace(update.Text);
            yield return update;
        }
        deadline.Token.ThrowIfCancellationRequested();
        if (!completed || !hasText)
        {
            throw new NcfExceptionBase("A2A 流未正常完成或未返回可展示文本。");
        }
    }

    // MAF omits Completed status messages. Use only agent text, never user history or progress.
    private static string? CompletedStatusText(A2A.TaskStatus status)
    {
        if (status.Message is not { Role: Role.Agent, Parts: { } parts }) return null;
        var text = string.Join(Environment.NewLine, parts.Select(part => part.Text));
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }

    private static bool IsPending(TaskState state) => state switch
    {
        TaskState.Submitted or TaskState.Working => true,
        TaskState.Completed => false,
        _ => throw new NcfExceptionBase($"A2A 任务未成功完成：{state}。")
    };
}

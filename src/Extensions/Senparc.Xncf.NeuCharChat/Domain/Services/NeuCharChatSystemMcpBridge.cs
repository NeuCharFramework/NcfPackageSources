/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: NeuCharChatSystemMcpBridge.cs
    File description: Chat and Workflow bridge used by the inbound NCF MCP gateway

    Created by: Senparc - 20261231

    Modified by: Senparc - 20270102
    Change description: v1.2.1-preview.11 Refine responsive chat layout and align user messages.

----------------------------------------------------------------*/

using Senparc.Xncf.MCP.Abstractions;
using Senparc.Xncf.NeuCharChat.Domain.Models.DatabaseModel;
using Senparc.Xncf.NeuCharWorkflow.Abstractions.Workflow;
using ChatMessageRoleType = Senparc.Xncf.NeuCharChat.Domain.Models.DatabaseModel.ChatMessageRoleType;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.NeuCharChat.Domain.Services;

public sealed class NeuCharChatSystemMcpBridge : INcfSystemMcpBridge
{
    private readonly NeuCharChatSessionService _sessionService;
    private readonly NeuCharChatMessageService _messageService;
    private readonly NeuCharChatAiService _chatAiService;
    private readonly NeuCharChatTrajectoryService _trajectoryService;
    private readonly IWorkflowFunctionCallingProvider? _workflowProvider;

    public NeuCharChatSystemMcpBridge(
        NeuCharChatSessionService sessionService,
        NeuCharChatMessageService messageService,
        NeuCharChatAiService chatAiService,
        NeuCharChatTrajectoryService trajectoryService,
        IWorkflowFunctionCallingProvider? workflowProvider = null)
    {
        _sessionService = sessionService;
        _messageService = messageService;
        _chatAiService = chatAiService;
        _trajectoryService = trajectoryService;
        _workflowProvider = workflowProvider;
    }

    public async Task<NcfSystemChatTurnResult> SendChatAsync(
        int adminUserId,
        int? sessionId,
        string message,
        CancellationToken cancellationToken = default)
    {
        if (adminUserId <= 0)
        {
            return Fail(0, "The inbound MCP gateway is not bound to an administrator.");
        }

        if (string.IsNullOrWhiteSpace(message))
        {
            return Fail(sessionId ?? 0, "A chat message is required.");
        }

        NeuCharChatSession session;
        if (sessionId is > 0)
        {
            session = await _sessionService.GetSessionByIdAsync(sessionId.Value, adminUserId).ConfigureAwait(false);
            if (session == null)
            {
                return Fail(sessionId.Value, "The chat session was not found or is not owned by the bound administrator.");
            }
        }
        else
        {
            var title = message.Trim();
            if (title.Length > 50)
            {
                title = title[..50] + "...";
            }

            session = await _sessionService.CreateSessionAsync(title, adminUserId).ConfigureAwait(false);
        }

        var content = message.Trim();
        await _messageService.AddMessageAsync(session.Id, ChatMessageRoleType.User, content).ConfigureAwait(false);
        await _sessionService.UpdateLastMessageTimeAsync(session.Id).ConfigureAwait(false);

        try
        {
            var (reply, modelIdentifier, harness) = await _chatAiService
                .GenerateNativeHarnessResponseAsync(
                    session.Id,
                    adminUserId,
                    content,
                    cancellationToken: cancellationToken,
                    requestedMode: "execute")
                .ConfigureAwait(false);

            await _messageService.AddMessageAsync(
                session.Id,
                ChatMessageRoleType.Assistant,
                reply,
                modelIdentifier,
                harness?.TrajectoryId,
                harness?.TrajectorySequence).ConfigureAwait(false);

            return ToTurnResult(session.Id, reply, harness);
        }
        catch (Exception ex)
        {
            return Fail(session.Id, ex.Message);
        }
    }

    public async Task<NcfSystemChatTurnResult> RespondChatApprovalAsync(
        int adminUserId,
        int trajectoryId,
        string requestId,
        string toolCallId,
        string toolName,
        string? argumentsJson,
        bool approved,
        string? reason = null,
        CancellationToken cancellationToken = default)
    {
        if (adminUserId <= 0)
        {
            return Fail(0, "The inbound MCP gateway is not bound to an administrator.");
        }

        if (trajectoryId <= 0 || string.IsNullOrWhiteSpace(requestId) || string.IsNullOrWhiteSpace(toolName))
        {
            return Fail(0, "A pending Chat approval requires trajectoryId, requestId, and toolName.");
        }

        var trajectory = await _trajectoryService.GetAsync(trajectoryId, adminUserId).ConfigureAwait(false);
        if (trajectory == null)
        {
            return Fail(0, "The Chat trajectory was not found or is not owned by the bound administrator.");
        }

        try
        {
            var (reply, modelIdentifier, harness) = await _chatAiService
                .RespondNativeHarnessApprovalAsync(
                    trajectory.Id,
                    adminUserId,
                    requestId,
                    toolCallId,
                    toolName,
                    argumentsJson,
                    approved,
                    reason,
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            await _messageService.AddMessageAsync(
                trajectory.SessionId,
                ChatMessageRoleType.Assistant,
                reply,
                modelIdentifier,
                harness?.TrajectoryId,
                harness?.TrajectorySequence).ConfigureAwait(false);
            await _sessionService.UpdateLastMessageTimeAsync(trajectory.SessionId).ConfigureAwait(false);

            return ToTurnResult(trajectory.SessionId, reply, harness);
        }
        catch (Exception ex)
        {
            return Fail(trajectory.SessionId, ex.Message);
        }
    }

    public async Task<IReadOnlyList<NcfSystemChatSessionSummary>> ListChatSessionsAsync(
        int adminUserId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (adminUserId <= 0)
        {
            return Array.Empty<NcfSystemChatSessionSummary>();
        }

        var (sessions, _) = await _sessionService.GetUserActiveSessionsAsync(adminUserId, 1, 20).ConfigureAwait(false);
        return sessions
            .Select(session => new NcfSystemChatSessionSummary(
                session.Id,
                session.Title,
                session.LastMessageTime.ToString("O")))
            .ToList();
    }

    public async Task<IReadOnlyList<NcfSystemWorkflowSummary>> ListWorkflowsAsync(
        int adminUserId,
        CancellationToken cancellationToken = default)
    {
        if (_workflowProvider == null || adminUserId <= 0)
        {
            return Array.Empty<NcfSystemWorkflowSummary>();
        }

        var workflows = await _workflowProvider.GetAvailableAsync(adminUserId, cancellationToken).ConfigureAwait(false);
        return workflows
            .Select(workflow => new NcfSystemWorkflowSummary(workflow.Id, workflow.Name, workflow.Description))
            .ToList();
    }

    private static NcfSystemChatTurnResult ToTurnResult(
        int sessionId,
        string? reply,
        NeuCharChatHarnessResult? harness)
    {
        var trajectoryId = harness?.TrajectoryId ?? 0;
        var pending = (harness?.PendingApprovals ?? Array.Empty<NeuCharChatApprovalRequestDto>())
            .Select(item => new NcfSystemPendingApproval(
                item.RequestId,
                item.ToolCallId,
                item.ToolName,
                item.ArgumentsJson,
                trajectoryId))
            .ToList();
        return new NcfSystemChatTurnResult(true, sessionId, reply, null, pending, trajectoryId);
    }

    private static NcfSystemChatTurnResult Fail(int sessionId, string error) =>
        new(false, sessionId, null, error, Array.Empty<NcfSystemPendingApproval>());
}

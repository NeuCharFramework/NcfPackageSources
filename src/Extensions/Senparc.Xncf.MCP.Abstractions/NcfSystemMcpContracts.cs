/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: NcfSystemMcpContracts.cs
    File description: inbound MCP bridge contracts for Chat and Workflow

    Created by: Senparc - 20261231

    Modified by: Senparc - 20270102
    Change description: v1.1.0-preview.4 Add public contracts for the inbound NCF MCP gateway.

----------------------------------------------------------------*/

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.MCP.Abstractions;

/// <summary>
/// Lets the inbound NCF MCP gateway talk to Chat and Workflow without
/// referencing those modules' implementations.
/// </summary>
public interface INcfSystemMcpBridge
{
    Task<NcfSystemChatTurnResult> SendChatAsync(
        int adminUserId,
        int? sessionId,
        string message,
        CancellationToken cancellationToken = default);

    Task<NcfSystemChatTurnResult> RespondChatApprovalAsync(
        int adminUserId,
        int trajectoryId,
        string requestId,
        string toolCallId,
        string toolName,
        string? argumentsJson,
        bool approved,
        string? reason = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<NcfSystemChatSessionSummary>> ListChatSessionsAsync(
        int adminUserId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<NcfSystemWorkflowSummary>> ListWorkflowsAsync(
        int adminUserId,
        CancellationToken cancellationToken = default);
}

public sealed record NcfSystemChatTurnResult(
    bool Success,
    int SessionId,
    string? Reply,
    string? ErrorMessage,
    IReadOnlyList<NcfSystemPendingApproval> PendingApprovals,
    int TrajectoryId = 0);

public sealed record NcfSystemPendingApproval(
    string RequestId,
    string ToolCallId,
    string ToolName,
    string? ArgumentsJson,
    int TrajectoryId);

public sealed record NcfSystemChatSessionSummary(
    int Id,
    string Title,
    string LastMessageTime);

public sealed record NcfSystemWorkflowSummary(
    int Id,
    string Name,
    string? Description);

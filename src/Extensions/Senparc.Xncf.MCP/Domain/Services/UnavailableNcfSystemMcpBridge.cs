/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: UnavailableNcfSystemMcpBridge.cs
    File description: fallback bridge when NeuChar Chat is not installed

    Created by: Senparc - 20261231

    Modified by: Senparc - 20270102
    Change description: v1.1.1-preview.6 Align the module-reported version with the package version.

----------------------------------------------------------------*/

using Senparc.Xncf.MCP.Abstractions;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.MCP.Domain.Services;

public sealed class UnavailableNcfSystemMcpBridge : INcfSystemMcpBridge
{
    public Task<NcfSystemChatTurnResult> SendChatAsync(
        int adminUserId,
        int? sessionId,
        string message,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(new NcfSystemChatTurnResult(
            false,
            sessionId ?? 0,
            null,
            "NeuChar Chat is not available.",
            Array.Empty<NcfSystemPendingApproval>()));

    public Task<NcfSystemChatTurnResult> RespondChatApprovalAsync(
        int adminUserId,
        int trajectoryId,
        string requestId,
        string toolCallId,
        string toolName,
        string? argumentsJson,
        bool approved,
        string? reason = null,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(new NcfSystemChatTurnResult(
            false,
            0,
            null,
            "NeuChar Chat is not available.",
            Array.Empty<NcfSystemPendingApproval>(),
            trajectoryId));

    public Task<IReadOnlyList<NcfSystemChatSessionSummary>> ListChatSessionsAsync(
        int adminUserId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<NcfSystemChatSessionSummary>>(Array.Empty<NcfSystemChatSessionSummary>());

    public Task<IReadOnlyList<NcfSystemWorkflowSummary>> ListWorkflowsAsync(
        int adminUserId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<NcfSystemWorkflowSummary>>(Array.Empty<NcfSystemWorkflowSummary>());
}

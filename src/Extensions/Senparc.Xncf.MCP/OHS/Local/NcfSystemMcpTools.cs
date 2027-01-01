/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: NcfSystemMcpTools.cs
    File description: inbound MCP tools that converse with NeuChar Chat

    Created by: Senparc - 20261231

    Modified by: Senparc - 20270102
    Change description: v1.1.1-preview.6 Align the module-reported version with the package version.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;
using Senparc.Xncf.MCP.Abstractions;
using Senparc.Xncf.MCP.Domain.Services;
using System;
using System.ComponentModel;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.MCP.OHS.Local;

public sealed class NcfSystemMcpTools
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [McpServerTool(Name = "ncf_chat"), Description("Send a message to NeuChar Chat and return the assistant reply. Creates a session when sessionId is omitted.")]
    public static async Task<string> Chat(
        IServiceProvider services,
        IHttpContextAccessor accessor,
        [Description("The user message to send to NeuChar Chat.")] string message,
        [Description("Optional existing Chat session id.")] int sessionId = 0,
        CancellationToken cancellationToken = default)
    {
        var bridge = ResolveBridge(services);
        var result = await bridge.SendChatAsync(
            ReadAdminUserId(accessor),
            sessionId > 0 ? sessionId : null,
            message,
            cancellationToken).ConfigureAwait(false);
        return JsonSerializer.Serialize(result, JsonOptions);
    }

    [McpServerTool(Name = "ncf_chat_sessions"), Description("List recent NeuChar Chat sessions owned by the administrator bound to this MCP gateway.")]
    public static async Task<string> ListSessions(
        IServiceProvider services,
        IHttpContextAccessor accessor,
        CancellationToken cancellationToken = default)
    {
        var sessions = await ResolveBridge(services).ListChatSessionsAsync(ReadAdminUserId(accessor), cancellationToken).ConfigureAwait(false);
        return JsonSerializer.Serialize(sessions, JsonOptions);
    }

    [McpServerTool(Name = "ncf_workflows"), Description("List enabled Workflows that the bound administrator can run.")]
    public static async Task<string> ListWorkflows(
        IServiceProvider services,
        IHttpContextAccessor accessor,
        CancellationToken cancellationToken = default)
    {
        var workflows = await ResolveBridge(services).ListWorkflowsAsync(ReadAdminUserId(accessor), cancellationToken).ConfigureAwait(false);
        return JsonSerializer.Serialize(workflows, JsonOptions);
    }

    [McpServerTool(Name = "ncf_chat_approve"), Description("Approve or reject a pending NeuChar Chat tool call, then continue the same Chat session. Use the trajectoryId, requestId, and toolCallId returned by ncf_chat.")]
    public static async Task<string> Approve(
        IServiceProvider services,
        IHttpContextAccessor accessor,
        [Description("Trajectory id returned by ncf_chat.")] int trajectoryId,
        [Description("Pending approval request id.")] string requestId,
        [Description("Pending tool call id.")] string toolCallId,
        [Description("Pending tool name.")] string toolName,
        [Description("True to approve the tool call; false to reject it.")] bool approved,
        [Description("Optional tool arguments JSON from the pending approval.")] string argumentsJson = "",
        [Description("Optional approval or rejection reason.")] string reason = "",
        CancellationToken cancellationToken = default)
    {
        var result = await ResolveBridge(services).RespondChatApprovalAsync(
            ReadAdminUserId(accessor),
            trajectoryId,
            requestId,
            toolCallId,
            toolName,
            argumentsJson,
            approved,
            reason,
            cancellationToken).ConfigureAwait(false);
        return JsonSerializer.Serialize(result, JsonOptions);
    }

    private static INcfSystemMcpBridge ResolveBridge(IServiceProvider services) =>
        services.GetService<INcfSystemMcpBridge>() ?? new UnavailableNcfSystemMcpBridge();

    private static int ReadAdminUserId(IHttpContextAccessor accessor)
    {
        var value = accessor.HttpContext?.Items[McpInboundGatewayAccess.AdminUserItemKey];
        return value is int adminUserId ? adminUserId : 0;
    }
}

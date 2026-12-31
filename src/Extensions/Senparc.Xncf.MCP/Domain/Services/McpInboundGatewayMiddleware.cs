/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: McpInboundGatewayMiddleware.cs
    File description: hides or authenticates the inbound NCF MCP address

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;

namespace Senparc.Xncf.MCP.Domain.Services;

public sealed class McpInboundGatewayMiddleware
{
    private readonly RequestDelegate _next;

    public McpInboundGatewayMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, McpInboundGatewayService gatewayService)
    {
        if (!McpInboundGatewayAccess.IsInboundPath(context.Request.Path.Value))
        {
            await _next(context).ConfigureAwait(false);
            return;
        }

        var (decision, adminUserId) = await gatewayService
            .AuthenticateAsync(context.Request, context.RequestAborted)
            .ConfigureAwait(false);
        if (decision == McpInboundGatewayDecision.NotFound)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        if (decision != McpInboundGatewayDecision.Allow || adminUserId <= 0)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.Headers.WWWAuthenticate = "Bearer";
            return;
        }

        context.Items[McpInboundGatewayAccess.AdminUserItemKey] = adminUserId;
        await _next(context).ConfigureAwait(false);
    }
}

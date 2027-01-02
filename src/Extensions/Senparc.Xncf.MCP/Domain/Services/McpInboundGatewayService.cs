/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: McpInboundGatewayService.cs
    File description: enable, disable, and authenticate the inbound NCF MCP gateway

    Created by: Senparc - 20261231

    Modified by: Senparc - 20270102
    Change description: v1.1.1-preview.6 Align the module-reported version with the package version.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Http;
using Senparc.Ncf.Repository;
using Senparc.Ncf.Service;
using Senparc.Xncf.MCP.Models.DatabaseModel;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.MCP.Domain.Services;

public sealed class McpInboundGatewayStatus
{
    public bool Enabled { get; set; }
    public bool TokenConfigured { get; set; }
    public string? TokenHint { get; set; }
    public int AdminUserId { get; set; }
    public string Route { get; set; } = "/" + McpInboundGatewayAccess.Route;
}

public sealed class McpInboundGatewayEnableResult
{
    public bool Enabled { get; set; }
    public string Token { get; set; } = string.Empty;
    public string TokenHint { get; set; } = string.Empty;
    public string Route { get; set; } = "/" + McpInboundGatewayAccess.Route;
}

public sealed class McpInboundGatewayService : ServiceBase<McpInboundGateway>
{
    public McpInboundGatewayService(IRepositoryBase<McpInboundGateway> repo, IServiceProvider serviceProvider)
        : base(repo, serviceProvider)
    {
    }

    public async Task<McpInboundGatewayStatus> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        var gateway = await GetOrCreateAsync().ConfigureAwait(false);
        return new McpInboundGatewayStatus
        {
            Enabled = gateway.Enabled,
            TokenConfigured = !string.IsNullOrWhiteSpace(gateway.TokenHash),
            TokenHint = gateway.TokenHint,
            AdminUserId = gateway.AdminUserId,
            Route = "/" + McpInboundGatewayAccess.Route
        };
    }

    public async Task<McpInboundGatewayEnableResult> EnableAsync(int adminUserId, CancellationToken cancellationToken = default)
    {
        if (adminUserId <= 0)
        {
            throw new InvalidOperationException("An administrator is required to enable the inbound MCP gateway.");
        }

        var gateway = await GetOrCreateAsync().ConfigureAwait(false);
        var token = McpInboundGatewayAccess.CreateToken();
        gateway.Enabled = true;
        gateway.AdminUserId = adminUserId;
        gateway.TokenHash = McpInboundGatewayAccess.HashToken(token);
        gateway.TokenHint = token[^4..];
        await SaveObjectAsync(gateway).ConfigureAwait(false);
        return new McpInboundGatewayEnableResult
        {
            Enabled = true,
            Token = token,
            TokenHint = gateway.TokenHint,
            Route = "/" + McpInboundGatewayAccess.Route
        };
    }

    public async Task<McpInboundGatewayStatus> DisableAsync(CancellationToken cancellationToken = default)
    {
        var gateway = await GetOrCreateAsync().ConfigureAwait(false);
        gateway.Enabled = false;
        gateway.TokenHash = null;
        gateway.TokenHint = null;
        await SaveObjectAsync(gateway).ConfigureAwait(false);
        return await GetStatusAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<(McpInboundGatewayDecision Decision, int AdminUserId)> AuthenticateAsync(
        HttpRequest request,
        CancellationToken cancellationToken = default)
    {
        var gateway = await GetOrCreateAsync().ConfigureAwait(false);
        var token = McpInboundGatewayAccess.ReadBearerToken(request.Headers.Authorization.ToString());
        var decision = McpInboundGatewayAccess.Evaluate(gateway.Enabled, gateway.TokenHash, token);
        return (decision, decision == McpInboundGatewayDecision.Allow ? gateway.AdminUserId : 0);
    }

    private async Task<McpInboundGateway> GetOrCreateAsync()
    {
        var existing = (await GetFullListAsync(_ => true).ConfigureAwait(false))?.FirstOrDefault();
        if (existing != null)
        {
            return existing;
        }

        var created = new McpInboundGateway
        {
            Enabled = false
        };
        await SaveObjectAsync(created).ConfigureAwait(false);
        return created;
    }
}

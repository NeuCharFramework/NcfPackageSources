/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: McpInboundGatewayAccess.cs
    File description: default-closed access rules for the NCF system MCP address

    Created by: Senparc - 20261231

    Modified by: Senparc - 20270102
    Change description: v1.1.1-preview.6 Align the module-reported version with the package version.

----------------------------------------------------------------*/

using System;
using System.Security.Cryptography;
using System.Text;

namespace Senparc.Xncf.MCP.Domain.Services;

public enum McpInboundGatewayDecision
{
    NotFound,
    Unauthorized,
    Allow
}

/// <summary>
/// Pure access rules for the inbound NCF MCP address. The gateway stays hidden
/// until an administrator enables it, and every allowed request must present
/// the current bearer token.
/// </summary>
public static class McpInboundGatewayAccess
{
    public const string Route = "mcp-ncf";
    public const string PathPrefix = "/mcp-ncf";
    public const string AdminUserItemKey = "NcfMcpAdminUserId";

    public static bool IsInboundPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        var normalized = path.Trim();
        return normalized.Equals(PathPrefix, StringComparison.OrdinalIgnoreCase)
            || normalized.StartsWith(PathPrefix + "/", StringComparison.OrdinalIgnoreCase);
    }

    public static string CreateToken()
    {
        Span<byte> bytes = stackalloc byte[32];
        RandomNumberGenerator.Fill(bytes);
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    public static string HashToken(string token)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(token ?? string.Empty));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public static string? ReadBearerToken(string? authorizationHeader)
    {
        if (string.IsNullOrWhiteSpace(authorizationHeader))
        {
            return null;
        }

        const string prefix = "Bearer ";
        return authorizationHeader.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? authorizationHeader[prefix.Length..].Trim()
            : null;
    }

    public static McpInboundGatewayDecision Evaluate(bool enabled, string? storedTokenHash, string? presentedToken)
    {
        if (!enabled || string.IsNullOrWhiteSpace(storedTokenHash))
        {
            return McpInboundGatewayDecision.NotFound;
        }

        if (string.IsNullOrWhiteSpace(presentedToken))
        {
            return McpInboundGatewayDecision.Unauthorized;
        }

        var presentedHash = HashToken(presentedToken);
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(presentedHash),
            Encoding.UTF8.GetBytes(storedTokenHash.Trim().ToLowerInvariant()))
            ? McpInboundGatewayDecision.Allow
            : McpInboundGatewayDecision.Unauthorized;
    }
}

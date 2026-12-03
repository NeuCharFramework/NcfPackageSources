/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: McpEndpointSecretProtector.cs
    File description: protects MCP authentication configuration

    Created by: Senparc - 20261126
    Change description: v0.5.15 protect MCP credentials with ASP.NET Core Data Protection

    Modified by: Senparc - 20261127
    Change description: v0.5.14.2 Expand MCP endpoint gateway, credentials, and tool invocation support.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Expand MCP endpoint gateway, credentials, and tool invocation support.

    Modified by: Senparc - 20261204
    Change description: v1.0.1-preview.2 Merge branch 'Developer' of https://github.com/NeuCharFramework/NcfPackageSources into Developer

----------------------------------------------------------------*/

using System;
using Microsoft.AspNetCore.DataProtection;
using Senparc.Ncf.Core.Security;

namespace Senparc.Xncf.MCP.Domain.Services;

public sealed class McpEndpointSecretProtector
{
    private const string Prefix = "mcp-dp:";
    private const string ProtectionPurpose = "Senparc.Xncf.MCP.EndpointAuth.v1";
    private readonly IDataProtector _protector;
    private readonly PostQuantumSecretProtector _postQuantumProtector;

    public McpEndpointSecretProtector(
        IDataProtectionProvider provider,
        IPostQuantumKeyProvider postQuantumKeys = null)
    {
        _protector = provider.CreateProtector(ProtectionPurpose);
        _postQuantumProtector = postQuantumKeys == null
            ? null
            : new PostQuantumSecretProtector(postQuantumKeys);
    }

    public string? Protect(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? value
            : _postQuantumProtector?.Protect(value.Trim(), ProtectionPurpose)
              ?? Prefix + _protector.Protect(value.Trim());
    }

    public string? Unprotect(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return value;
        }

        if (value.StartsWith(PostQuantumSecretProtector.Prefix, StringComparison.Ordinal))
        {
            return _postQuantumProtector?.Unprotect(value, ProtectionPurpose)
                   ?? throw new InvalidOperationException("缺少后量子密钥提供程序，无法解密 pqc:v2: 数据。");
        }

        return value.StartsWith(Prefix, StringComparison.Ordinal)
            ? _protector.Unprotect(value[Prefix.Length..])
            : value;
    }
}

/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: McpCapabilityPolicyEvaluator.cs
    File description: MCP capability policy evaluation

    Created by: Senparc - 20261201

----------------------------------------------------------------*/

using System;
using System.Threading;
using System.Threading.Tasks;
using Senparc.Ncf.Shared.Abstractions.Security;

namespace Senparc.Xncf.MCP.Domain.Services;

/// <summary>
/// Evaluates the capability contract for configured MCP tool invocation.
/// </summary>
public sealed class McpCapabilityPolicyEvaluator : ICapabilityPolicyEvaluator
{
    public const string InvokeCapability = "ncf.external.mcp.invoke";

    public Task<PolicyDecision> EvaluateAsync(
        CapabilityContext context,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (!string.Equals(context.CapabilityKey, InvokeCapability, StringComparison.Ordinal))
        {
            return Task.FromResult(PolicyDecision.Deny(
                context,
                "mcp.policy.denied.capability",
                "The MCP capability is not recognized.",
                capabilityMatched: false,
                policyVersion: "mcp.v1"));
        }

        if (context.Action != CapabilityAction.Execute
            || context.Channel != CapabilityChannel.Mcp
            || string.IsNullOrWhiteSpace(context.ObjectId))
        {
            return Task.FromResult(PolicyDecision.Deny(
                context,
                "mcp.policy.denied.scope",
                "The MCP invocation context is incomplete or uses an unsupported action.",
                capabilityMatched: true,
                policyVersion: "mcp.v1"));
        }

        return Task.FromResult(PolicyDecision.Allow(
            context,
            "mcp.policy.allowed",
            requiredGates: new[] { "mcp.endpoint.enabled", "mcp.endpoint.tenant-scope" },
            policyVersion: "mcp.v1"));
    }
}

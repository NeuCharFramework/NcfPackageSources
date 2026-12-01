/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: ChatTaskCapabilityPolicyEvaluator.cs
    File description: ChatTask capability policy evaluation

    Created by: Senparc - 20261201

----------------------------------------------------------------*/

using System;
using System.Threading;
using System.Threading.Tasks;
using Senparc.Ncf.Shared.Abstractions.Security;

namespace Senparc.Xncf.AgentsManager.Domain.Services;

/// <summary>
/// Evaluates the owner-scoped capability required to subscribe to a ChatTask stream.
/// </summary>
public sealed class ChatTaskCapabilityPolicyEvaluator : ICapabilityPolicyEvaluator
{
    public const string StreamReadCapability = "ncf.agent.task.stream.read";

    public Task<PolicyDecision> EvaluateAsync(
        CapabilityContext context,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (!string.Equals(context.CapabilityKey, StreamReadCapability, StringComparison.Ordinal)
            || context.Action != CapabilityAction.Read
            || context.Channel != CapabilityChannel.Api
            || string.IsNullOrWhiteSpace(context.ObjectId))
        {
            return Task.FromResult(PolicyDecision.Deny(
                context,
                "agent.task.stream.denied.scope",
                "The ChatTask stream scope is invalid.",
                capabilityMatched: string.Equals(
                    context.CapabilityKey,
                    StreamReadCapability,
                    StringComparison.Ordinal),
                policyVersion: "agent.task-stream.v1"));
        }

        if (!int.TryParse(context.ActorId, out var actorId)
            || actorId <= 0
            || actorId != context.OwnerId)
        {
            return Task.FromResult(PolicyDecision.Deny(
                context,
                "agent.task.stream.denied.owner",
                "The ChatTask stream is not owned by the current administrator.",
                capabilityMatched: true,
                policyVersion: "agent.task-stream.v1"));
        }

        return Task.FromResult(PolicyDecision.Allow(
            context,
            "agent.task.stream.allowed",
            requiredGates: new[] { "tenant-aware-query", "owner-aware-query" },
            policyVersion: "agent.task-stream.v1"));
    }
}

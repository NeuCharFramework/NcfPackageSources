/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: CapabilityPolicyContracts.cs
    File description: Shared policy decision contracts

    Created by: Senparc - 20261201

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Ncf.Shared.Abstractions.Security;

/// <summary>Represents the result of evaluating one capability request.</summary>
public sealed record PolicyDecision
{
    private PolicyDecision(
        bool allowed,
        string decisionCode,
        bool tenantMatched,
        bool ownerMatched,
        bool capabilityMatched,
        bool objectScopeMatched,
        CapabilityRiskClass riskClass,
        bool requiredApproval,
        IReadOnlyList<string> requiredGates,
        string? denyReason,
        string policyVersion)
    {
        Allowed = allowed;
        DecisionCode = decisionCode;
        TenantMatched = tenantMatched;
        OwnerMatched = ownerMatched;
        CapabilityMatched = capabilityMatched;
        ObjectScopeMatched = objectScopeMatched;
        RiskClass = riskClass;
        RequiredApproval = requiredApproval;
        RequiredGates = requiredGates;
        DenyReason = denyReason;
        PolicyVersion = policyVersion;
    }

    public bool Allowed { get; }
    public string DecisionCode { get; }
    public bool TenantMatched { get; }
    public bool OwnerMatched { get; }
    public bool CapabilityMatched { get; }
    public bool ObjectScopeMatched { get; }
    public CapabilityRiskClass RiskClass { get; }
    public bool RequiredApproval { get; }
    public IReadOnlyList<string> RequiredGates { get; }
    public string? DenyReason { get; }
    public string PolicyVersion { get; }

    public static PolicyDecision Allow(
        CapabilityContext context,
        string decisionCode,
        bool requiredApproval = false,
        IReadOnlyList<string>? requiredGates = null,
        string policyVersion = "default")
    {
        return new PolicyDecision(
            true,
            decisionCode,
            true,
            true,
            true,
            true,
            context.RiskClass,
            requiredApproval,
            requiredGates ?? Array.Empty<string>(),
            null,
            policyVersion);
    }

    public static PolicyDecision Deny(
        CapabilityContext context,
        string decisionCode,
        string denyReason,
        bool tenantMatched = false,
        bool ownerMatched = false,
        bool capabilityMatched = false,
        bool objectScopeMatched = false,
        IReadOnlyList<string>? requiredGates = null,
        string policyVersion = "default")
    {
        return new PolicyDecision(
            false,
            decisionCode,
            tenantMatched,
            ownerMatched,
            capabilityMatched,
            objectScopeMatched,
            context.RiskClass,
            false,
            requiredGates ?? Array.Empty<string>(),
            denyReason,
            policyVersion);
    }
}

/// <summary>Evaluates a server-derived capability context against policy.</summary>
public interface ICapabilityPolicyEvaluator
{
    Task<PolicyDecision> EvaluateAsync(
        CapabilityContext context,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Explicitly denies every capability until a real policy provider is configured.
/// </summary>
public sealed class DenyByDefaultCapabilityPolicyEvaluator : ICapabilityPolicyEvaluator
{
    public Task<PolicyDecision> EvaluateAsync(
        CapabilityContext context,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        return Task.FromResult(PolicyDecision.Deny(
            context,
            "policy.denied.no-provider",
            "No capability policy provider has granted this operation.",
            policyVersion: "deny-by-default.v1"));
    }
}

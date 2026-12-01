/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: CapabilityContracts.cs
    File description: Shared capability and policy contracts

    Created by: Senparc - 20261201

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Linq;

namespace Senparc.Ncf.Shared.Abstractions.Security;

/// <summary>Identifies the trusted actor category used for a capability decision.</summary>
public enum CapabilityActorType
{
    User,
    Agent,
    Workflow,
    Webhook,
    System
}

/// <summary>Identifies the requested operation on a protected capability.</summary>
public enum CapabilityAction
{
    Read,
    Create,
    Update,
    Delete,
    Execute,
    Publish,
    Rollback
}

/// <summary>Identifies the channel through which a capability was requested.</summary>
public enum CapabilityChannel
{
    Admin,
    Api,
    Ai,
    Workflow,
    Mcp,
    A2A,
    Background
}

/// <summary>Classifies the risk of a capability operation.</summary>
public enum CapabilityRiskClass
{
    R0,
    R1,
    R2,
    R3,
    R4
}

/// <summary>
/// Carries server-derived identity, scope, capability, and risk data for one decision.
/// </summary>
/// <remarks>
/// This type has no public constructor that accepts an arbitrary payload. Callers must
/// build it from trusted server-side context and must not copy tenant, owner, or actor
/// values from user-provided fields.
/// </remarks>
public sealed record CapabilityContext
{
    private CapabilityContext(
        int tenantId,
        string? tenantKey,
        CapabilityActorType actorType,
        string? actorId,
        int ownerId,
        string? sessionId,
        string? workspaceId,
        string? moduleUid,
        string? pivotUid,
        string capabilityKey,
        CapabilityAction action,
        CapabilityChannel channel,
        string? objectId,
        IReadOnlySet<string> fieldScope,
        CapabilityRiskClass riskClass,
        string? correlationId)
    {
        TenantId = tenantId;
        TenantKey = Normalize(tenantKey);
        ActorType = actorType;
        ActorId = Normalize(actorId);
        OwnerId = ownerId;
        SessionId = Normalize(sessionId);
        WorkspaceId = Normalize(workspaceId);
        ModuleUid = Normalize(moduleUid);
        PivotUid = Normalize(pivotUid);
        CapabilityKey = NormalizeRequired(capabilityKey, nameof(capabilityKey));
        Action = action;
        Channel = channel;
        ObjectId = Normalize(objectId);
        FieldScope = fieldScope;
        RiskClass = riskClass;
        CorrelationId = Normalize(correlationId);
    }

    public int TenantId { get; }
    public string? TenantKey { get; }
    public CapabilityActorType ActorType { get; }
    public string? ActorId { get; }
    public int OwnerId { get; }
    public string? SessionId { get; }
    public string? WorkspaceId { get; }
    public string? ModuleUid { get; }
    public string? PivotUid { get; }
    public string CapabilityKey { get; }
    public CapabilityAction Action { get; }
    public CapabilityChannel Channel { get; }
    public string? ObjectId { get; }
    public IReadOnlySet<string> FieldScope { get; }
    public CapabilityRiskClass RiskClass { get; }
    public string? CorrelationId { get; }

    /// <summary>
    /// Creates a capability context from trusted server-side values.
    /// </summary>
    public static CapabilityContext Create(
        int tenantId,
        string? tenantKey,
        CapabilityActorType actorType,
        string? actorId,
        int ownerId,
        string? sessionId,
        string? workspaceId,
        string? moduleUid,
        string? pivotUid,
        string capabilityKey,
        CapabilityAction action,
        CapabilityChannel channel,
        string? objectId = null,
        IEnumerable<string>? fieldScope = null,
        CapabilityRiskClass riskClass = CapabilityRiskClass.R0,
        string? correlationId = null)
    {
        var fields = new HashSet<string>(
            (fieldScope ?? Array.Empty<string>())
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Select(value => value.Trim()),
            StringComparer.Ordinal);

        return new CapabilityContext(
            tenantId,
            tenantKey,
            actorType,
            actorId,
            ownerId,
            sessionId,
            workspaceId,
            moduleUid,
            pivotUid,
            capabilityKey,
            action,
            channel,
            objectId,
            fields,
            riskClass,
            correlationId);
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string NormalizeRequired(string value, string parameterName) =>
        Normalize(value) ?? throw new ArgumentException("A capability key is required.", parameterName);
}

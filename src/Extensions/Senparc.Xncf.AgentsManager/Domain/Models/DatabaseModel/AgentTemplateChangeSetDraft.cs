/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: AgentTemplateChangeSetDraft.cs
    File description: Bounded AgentTemplate ChangeSet proposal draft

    Created by: Senparc - 20261201

    Modified by: Senparc - 20261218
    Change description: Store protected Agent proposal payloads.

    Modified by: Senparc - 20261218
    Change description: v1.1.0-preview.5 Protect Agent proposal parameters and preserve selected task metadata.

    Modified by: Senparc - 20261227
    Change description: v1.1.0-preview.5 Extend Senparc.Xncf.AgentsManager capabilities and integration behavior.

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Senparc.Xncf.AgentsManager.Models.DatabaseModel;

/// <summary>
/// Stores a protected AgentTemplate proposal until its ChangeSet is promoted.
/// </summary>
[Table(Register.DATABASE_PREFIX + nameof(AgentTemplateChangeSetDraft))]
public sealed class AgentTemplateChangeSetDraft : EntityBase<int>
{
    [Required, MaxLength(64)]
    public string ChangeSetId { get; private set; } = string.Empty;

    [Required]
    public int AgentTemplateId { get; private set; }

    [Required]
    public int OwnerId { get; private set; }

    [Required, MaxLength(128)]
    public string BaseFingerprint { get; private set; } = string.Empty;

    [Required, MaxLength(100_000)]
    public string PayloadJson { get; private set; } = "{}";

    [Required, MaxLength(100_000)]
    public string PreviousPayloadJson { get; private set; } = "{}";

    [Required]
    public DateTime CreatedAt { get; private set; }

    private AgentTemplateChangeSetDraft() { }

    public AgentTemplateChangeSetDraft(
        string changeSetId,
        int agentTemplateId,
        int ownerId,
        string baseFingerprint,
        string payloadJson,
        string previousPayloadJson)
    {
        ChangeSetId = Require(changeSetId, nameof(changeSetId));
        AgentTemplateId = agentTemplateId > 0
            ? agentTemplateId
            : throw new ArgumentOutOfRangeException(nameof(agentTemplateId));
        OwnerId = ownerId > 0
            ? ownerId
            : throw new ArgumentOutOfRangeException(nameof(ownerId));
        BaseFingerprint = Require(baseFingerprint, nameof(baseFingerprint));
        PayloadJson = Require(payloadJson, nameof(payloadJson));
        PreviousPayloadJson = Require(previousPayloadJson, nameof(previousPayloadJson));
        CreatedAt = DateTime.UtcNow;
    }

    private static string Require(string value, string name) =>
        string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("A bounded proposal value is required.", name)
            : value.Trim();
}

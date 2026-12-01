/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: LoopingChangeSetEvidence.cs
    File description: Persistent ChangeSet validation evidence

    Created by: Senparc - 20261201

----------------------------------------------------------------*/

using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Senparc.Ncf.Core.Models;

namespace Senparc.Xncf.SystemManager.Domain.DatabaseModel;

/// <summary>
/// Stores a bounded, non-secret evidence summary linked to one ChangeSet.
/// </summary>
[Table(Register.DATABASE_PREFIX + nameof(LoopingChangeSetEvidence))]
public sealed class LoopingChangeSetEvidence : EntityBase<int>
{
    [Required, MaxLength(64)]
    public string ChangeSetId { get; private set; } = string.Empty;

    [Required, MaxLength(80)]
    public string EvidenceType { get; private set; } = string.Empty;

    [Required, MaxLength(30)]
    public string Status { get; private set; } = string.Empty;

    [Required, MaxLength(4000)]
    public string Summary { get; private set; } = string.Empty;

    [MaxLength(128)]
    public string? Fingerprint { get; private set; }

    [MaxLength(150)]
    public string? ActorId { get; private set; }

    [MaxLength(200)]
    public string? TestName { get; private set; }

    [MaxLength(200)]
    public string? WorkspaceRevision { get; private set; }

    [Required]
    public DateTime CreatedAt { get; private set; }

    private LoopingChangeSetEvidence() { }

    public LoopingChangeSetEvidence(
        string changeSetId,
        string evidenceType,
        string status,
        string summary,
        string? fingerprint,
        string? actorId,
        string? testName,
        string? workspaceRevision)
    {
        if (string.IsNullOrWhiteSpace(changeSetId))
        {
            throw new ArgumentException("A ChangeSet id is required.", nameof(changeSetId));
        }
        if (string.IsNullOrWhiteSpace(evidenceType))
        {
            throw new ArgumentException("An evidence type is required.", nameof(evidenceType));
        }
        if (string.IsNullOrWhiteSpace(status))
        {
            throw new ArgumentException("An evidence status is required.", nameof(status));
        }
        if (string.IsNullOrWhiteSpace(summary))
        {
            throw new ArgumentException("An evidence summary is required.", nameof(summary));
        }

        ChangeSetId = changeSetId.Trim();
        EvidenceType = evidenceType.Trim();
        Status = status.Trim();
        Summary = summary.Trim();
        Fingerprint = Normalize(fingerprint);
        ActorId = Normalize(actorId);
        TestName = Normalize(testName);
        WorkspaceRevision = Normalize(workspaceRevision);
        CreatedAt = DateTime.UtcNow;
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

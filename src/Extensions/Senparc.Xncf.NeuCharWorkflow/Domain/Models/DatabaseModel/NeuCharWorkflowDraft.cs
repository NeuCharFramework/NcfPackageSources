/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharWorkflowDraft.cs
    File description: Persisted tenant/owner-scoped Workflow Designer draft

    Created by: Senparc - 20261202

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.2 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Senparc.Xncf.NeuCharWorkflow.Domain.Models.DatabaseModel;

/// <summary>
/// Stores an unpromoted Workflow Designer draft without changing the live Workflow.
/// </summary>
[Table(Register.DATABASE_PREFIX + nameof(NeuCharWorkflowDraft))]
[Serializable]
public sealed class NeuCharWorkflowDraft : EntityBase<int>
{
    public int? WorkflowId { get; private set; }
    public int AdminUserId { get; private set; }
    public int DraftRevision { get; private set; }
    public int BaseWorkflowRevision { get; private set; }

    [Required, MaxLength(200)]
    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }
    public string GraphJson { get; private set; } = "{\"nodes\":[],\"edges\":[]}";

    [MaxLength(40)]
    public string TriggerType { get; private set; } = "manual";

    public string TriggerConfigJson { get; private set; } = "{}";
    public int AutoSaveMinutes { get; private set; }

    [Required, MaxLength(32)]
    public string Source { get; private set; } = "designer";

    public DateTime LastSavedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public bool IsDeleted { get; private set; }

    private NeuCharWorkflowDraft()
    {
    }

    public NeuCharWorkflowDraft(
        int tenantId,
        int adminUserId,
        int? workflowId,
        int baseWorkflowRevision,
        string name,
        string? description,
        string graphJson,
        string? triggerType,
        string? triggerConfigJson,
        int autoSaveMinutes,
        string? source,
        DateTime lastSavedAt,
        DateTime expiresAt)
    {
        if (tenantId < 0)
            throw new ArgumentOutOfRangeException(nameof(tenantId));
        if (adminUserId <= 0)
            throw new ArgumentOutOfRangeException(nameof(adminUserId));
        if (workflowId is <= 0)
            throw new ArgumentOutOfRangeException(nameof(workflowId));

        TenantId = tenantId;
        AdminUserId = adminUserId;
        WorkflowId = workflowId;
        BaseWorkflowRevision = Math.Max(0, baseWorkflowRevision);
        DraftRevision = 0;
        Update(
            name,
            description,
            graphJson,
            triggerType,
            triggerConfigJson,
            autoSaveMinutes,
            source,
            lastSavedAt,
            expiresAt);
    }

    /// <summary>
    /// Updates the draft while preserving its server-owned tenant and owner scope.
    /// </summary>
    public void Update(
        string name,
        string? description,
        string graphJson,
        string? triggerType,
        string? triggerConfigJson,
        int autoSaveMinutes,
        string? source,
        DateTime lastSavedAt,
        DateTime expiresAt)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("A Workflow draft name is required.", nameof(name));
        if (string.IsNullOrWhiteSpace(graphJson))
            throw new ArgumentException("A Workflow draft graph is required.", nameof(graphJson));
        if (expiresAt <= lastSavedAt)
            throw new ArgumentException("A Workflow draft expiration must be after its save time.", nameof(expiresAt));

        Name = name.Trim();
        Description = description?.Trim();
        GraphJson = graphJson;
        TriggerType = string.IsNullOrWhiteSpace(triggerType) ? "manual" : triggerType.Trim();
        TriggerConfigJson = string.IsNullOrWhiteSpace(triggerConfigJson) ? "{}" : triggerConfigJson;
        AutoSaveMinutes = Math.Clamp(autoSaveMinutes, 0, 1440);
        Source = string.IsNullOrWhiteSpace(source) ? "designer" : source.Trim().ToLowerInvariant();
        LastSavedAt = lastSavedAt;
        ExpiresAt = expiresAt;
        IsDeleted = false;
        DraftRevision = Math.Max(1, DraftRevision + 1);
        SetUpdateTime();
    }

    /// <summary>
    /// Marks the draft unavailable without deleting its audit record.
    /// </summary>
    public void MarkDeleted()
    {
        IsDeleted = true;
        SetUpdateTime();
    }

    /// <summary>
    /// Binds a promoted creation draft to the newly created live Workflow.
    /// </summary>
    public void AttachToWorkflow(int workflowId)
    {
        if (workflowId <= 0)
            throw new ArgumentOutOfRangeException(nameof(workflowId));

        WorkflowId = workflowId;
        SetUpdateTime();
    }
}

/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharWorkflowChangeSetTargetHandler.cs
    File description: Workflow target adapter for ChangeSet revision and rollback

    Created by: Senparc - 20261201

----------------------------------------------------------------*/

using System;
using System.Threading;
using System.Threading.Tasks;
using Senparc.Ncf.Shared.Abstractions.Looping;
using Senparc.Xncf.NeuCharWorkflow.Domain.Models.DatabaseModel;

namespace Senparc.Xncf.NeuCharWorkflow.Domain.Services;

/// <summary>
/// Bridges persisted Workflow revisions and version snapshots into the ChangeSet control plane.
/// </summary>
public sealed class NeuCharWorkflowChangeSetTargetHandler
    : IChangeSetTargetHandler, IChangeSetTargetPromoter
{
    private readonly NeuCharWorkflowService _workflows;
    private readonly NeuCharWorkflowVersionService _versions;

    public NeuCharWorkflowChangeSetTargetHandler(
        NeuCharWorkflowService workflows,
        NeuCharWorkflowVersionService versions)
    {
        _workflows = workflows;
        _versions = versions;
    }

    public ChangeSetTargetType TargetType => ChangeSetTargetType.Workflow;

    public async Task<ChangeSetTargetOperationResult> PromoteAsync(
        int tenantId,
        int ownerId,
        string targetId,
        string proposedRevision,
        string changeSetId,
        CancellationToken cancellationToken = default)
    {
        if (!int.TryParse(targetId, out var workflowId) || workflowId <= 0)
        {
            return new(false, "The Workflow target id is invalid.");
        }

        var workflow = await _workflows
            .GetObjectAsync(item => item.Id == workflowId && item.AdminUserId == ownerId)
            .ConfigureAwait(false);
        if (workflow == null || (tenantId > 0 && workflow.TenantId != tenantId))
        {
            return new(false, "The Workflow target was not found in the current scope.");
        }

        var proposal = await _versions.GetObjectAsync(item =>
                item.WorkflowId == workflowId
                && item.AdminUserId == ownerId
                && item.ChangeSetId == changeSetId
                && item.SaveSource == "proposal")
            .ConfigureAwait(false);
        if (proposal == null || proposal.Revision != workflow.Revision + 1)
        {
            return new(false, "The Workflow proposal is missing or stale.");
        }

        workflow.Update(
            proposal.Name,
            proposal.Description,
            proposal.GraphJson,
            proposal.Enabled,
            proposal.TriggerType,
            proposal.TriggerConfigJson,
            proposal.Enabled ? workflow.NextRunAt : null,
            proposal.AutoSaveMinutes);
        await _workflows.SaveObjectAsync(workflow).ConfigureAwait(false);
        await _versions.SaveObjectAsync(
            new NeuCharWorkflowVersion(workflow, ownerId, "proposal-promoted", changeSetId))
            .ConfigureAwait(false);

        return new(true, NewRevision: workflow.Revision.ToString());
    }

    public async Task<ChangeSetTargetState?> GetCurrentAsync(
        int tenantId,
        int ownerId,
        string targetId,
        CancellationToken cancellationToken = default)
    {
        if (!int.TryParse(targetId, out var workflowId) || workflowId <= 0)
        {
            return null;
        }

        var workflow = await _workflows
            .GetObjectAsync(item => item.Id == workflowId && item.AdminUserId == ownerId)
            .ConfigureAwait(false);
        if (workflow == null || (tenantId > 0 && workflow.TenantId != tenantId))
        {
            return null;
        }

        return new ChangeSetTargetState(
            targetId,
            workflow.Revision.ToString(),
            $"workflow-revision:{workflow.Revision}");
    }

    public async Task<ChangeSetTargetOperationResult> RollbackAsync(
        int tenantId,
        int ownerId,
        string targetId,
        string rollbackReference,
        CancellationToken cancellationToken = default)
    {
        if (!int.TryParse(targetId, out var workflowId) || workflowId <= 0)
        {
            return new(false, "The Workflow target id is invalid.");
        }

        var workflow = await _workflows
            .GetObjectAsync(item => item.Id == workflowId && item.AdminUserId == ownerId)
            .ConfigureAwait(false);
        if (workflow == null || (tenantId > 0 && workflow.TenantId != tenantId))
        {
            return new(false, "The Workflow target was not found in the current scope.");
        }

        var version = await ResolveVersionAsync(
            workflowId,
            ownerId,
            rollbackReference).ConfigureAwait(false);
        if (version == null)
        {
            return new(false, "The Workflow rollback version was not found.");
        }

        workflow.RestoreFromVersion(version);
        await _workflows.SaveObjectAsync(workflow).ConfigureAwait(false);
        await _versions.SaveObjectAsync(
            new NeuCharWorkflowVersion(workflow, ownerId, "rollback")).ConfigureAwait(false);

        return new(true, NewRevision: workflow.Revision.ToString());
    }

    private async Task<NeuCharWorkflowVersion?> ResolveVersionAsync(
        int workflowId,
        int ownerId,
        string rollbackReference)
    {
        if (string.IsNullOrWhiteSpace(rollbackReference))
        {
            return null;
        }

        var separator = rollbackReference.IndexOf(':');
        if (separator <= 0
            || !int.TryParse(rollbackReference[(separator + 1)..], out var value)
            || value <= 0)
        {
            return null;
        }

        var kind = rollbackReference[..separator];
        if (string.Equals(kind, "workflow-version", StringComparison.OrdinalIgnoreCase))
        {
            return await _versions.GetObjectAsync(item =>
                item.Id == value
                && item.WorkflowId == workflowId
                && item.AdminUserId == ownerId).ConfigureAwait(false);
        }

        if (string.Equals(kind, "workflow-revision", StringComparison.OrdinalIgnoreCase))
        {
            return await _versions.GetObjectAsync(item =>
                item.Revision == value
                && item.WorkflowId == workflowId
                && item.AdminUserId == ownerId).ConfigureAwait(false);
        }

        return null;
    }
}

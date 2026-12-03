/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharWorkflowCreationChangeSetTargetHandler.cs
    File description: Proposal target handler for safe Workflow creation

    Created by: Senparc - 20261202

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.2 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using Senparc.Ncf.Shared.Abstractions.Looping;
using Senparc.Xncf.NeuCharWorkflow.Domain.Models.DatabaseModel;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WorkflowEntity = Senparc.Xncf.NeuCharWorkflow.Domain.Models.DatabaseModel.NeuCharWorkflow;

namespace Senparc.Xncf.NeuCharWorkflow.Domain.Services;

/// <summary>
/// Promotes a tenant/owner-scoped Workflow draft into a live Workflow only after approval.
/// </summary>
public sealed class NeuCharWorkflowCreationChangeSetTargetHandler
    : IChangeSetTargetHandler, IChangeSetTargetPromoter
{
    private readonly NeuCharWorkflowService _workflows;
    private readonly NeuCharWorkflowDraftService _drafts;
    private readonly NeuCharWorkflowVersionService _versions;
    private readonly NeuCharWorkflowExecutionLogService _logs;
    private readonly NeuCharWorkflowChatMessageService _messages;

    public NeuCharWorkflowCreationChangeSetTargetHandler(
        NeuCharWorkflowService workflows,
        NeuCharWorkflowDraftService drafts,
        NeuCharWorkflowVersionService versions,
        NeuCharWorkflowExecutionLogService logs,
        NeuCharWorkflowChatMessageService messages)
    {
        _workflows = workflows;
        _drafts = drafts;
        _versions = versions;
        _logs = logs;
        _messages = messages;
    }

    public ChangeSetTargetType TargetType => ChangeSetTargetType.WorkflowCreation;

    public async Task<ChangeSetTargetOperationResult> PromoteAsync(
        int tenantId,
        int ownerId,
        string targetId,
        string proposedRevision,
        string changeSetId,
        CancellationToken cancellationToken = default)
    {
        if (!int.TryParse(targetId, out var draftId) || draftId <= 0
            || !int.TryParse(proposedRevision, out var revision) || revision <= 0)
        {
            return new(false, "The Workflow creation draft target is invalid.");
        }

        var draft = await _drafts.GetObjectAsync(item =>
                item.Id == draftId
                && item.AdminUserId == ownerId
                && item.TenantId == tenantId
                && item.WorkflowId == null
                && !item.IsDeleted)
            .ConfigureAwait(false);
        if (draft == null || draft.DraftRevision != revision)
        {
            return new(false, "The Workflow creation draft is missing or stale.");
        }

        var workflow = new WorkflowEntity(draft.Name, ownerId)
        {
            TenantId = tenantId
        };
        workflow.Update(
            draft.Name,
            draft.Description,
            draft.GraphJson,
            enabled: false,
            draft.TriggerType,
            draft.TriggerConfigJson,
            nextRunAt: null,
            draft.AutoSaveMinutes);
        await _workflows.SaveObjectAsync(workflow).ConfigureAwait(false);
        await _versions.SaveObjectAsync(
                new NeuCharWorkflowVersion(workflow, ownerId, "proposal-promoted", changeSetId))
            .ConfigureAwait(false);

        draft.AttachToWorkflow(workflow.Id);
        draft.MarkDeleted();
        await _drafts.SaveObjectAsync(draft).ConfigureAwait(false);

        return new(true, NewRevision: workflow.Revision.ToString());
    }

    public async Task<ChangeSetTargetState?> GetCurrentAsync(
        int tenantId,
        int ownerId,
        string targetId,
        CancellationToken cancellationToken = default)
    {
        if (!int.TryParse(targetId, out var draftId) || draftId <= 0)
            return null;

        var draft = await _drafts.GetObjectAsync(item =>
                item.Id == draftId
                && item.AdminUserId == ownerId
                && item.TenantId == tenantId
                && !item.IsDeleted)
            .ConfigureAwait(false);
        return draft == null
            ? null
            : new ChangeSetTargetState(
                targetId,
                draft.DraftRevision.ToString(),
                $"workflow-draft:{draft.Id}");
    }

    public async Task<ChangeSetTargetOperationResult> RollbackAsync(
        int tenantId,
        int ownerId,
        string targetId,
        string rollbackReference,
        CancellationToken cancellationToken = default)
    {
        if (!TryParseCreatedWorkflowId(rollbackReference, out var workflowId))
            return new(false, "The Workflow creation rollback reference is invalid.");

        var workflow = await _workflows.GetObjectAsync(item =>
                item.Id == workflowId
                && item.AdminUserId == ownerId
                && item.TenantId == tenantId)
            .ConfigureAwait(false);
        if (workflow == null)
            return new(true, NewRevision: "deleted");

        var logs = await _logs.GetFullListAsync(
                item => item.WorkflowId == workflowId,
                item => item.Id,
                Senparc.Ncf.Core.Enums.OrderingType.Ascending)
            .ConfigureAwait(false);
        if (logs.Any())
            return new(false, "A promoted Workflow cannot be rolled back after execution has started.");

        var versions = await _versions.GetFullListAsync(
                item => item.WorkflowId == workflowId,
                item => item.Id,
                Senparc.Ncf.Core.Enums.OrderingType.Ascending)
            .ConfigureAwait(false);
        foreach (var version in versions)
            await _versions.DeleteObjectAsync(version).ConfigureAwait(false);

        await _messages.DeleteByWorkflowAsync(workflowId, cancellationToken).ConfigureAwait(false);
        await _workflows.DeleteObjectAsync(workflow).ConfigureAwait(false);
        return new(true, NewRevision: "deleted");
    }

    private static bool TryParseCreatedWorkflowId(string? value, out int workflowId)
    {
        workflowId = 0;
        const string prefix = "workflow-created:";
        return value?.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) == true
            && int.TryParse(value[prefix.Length..], out workflowId)
            && workflowId > 0;
    }
}

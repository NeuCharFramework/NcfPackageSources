/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: PromptChangeSetTargetHandler.cs
    File description: Prompt proposal ChangeSet target adapter

    Created by: Senparc - 20261201

----------------------------------------------------------------*/

using Senparc.Ncf.Shared.Abstractions.Looping;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.PromptRange.Domain.Services;

/// <summary>
/// Bridges draft PromptItem proposals to the generic ChangeSet promotion flow.
/// </summary>
public sealed class PromptChangeSetTargetHandler
    : IChangeSetTargetHandler, IChangeSetTargetPromoter
{
    private readonly PromptItemService _items;

    public PromptChangeSetTargetHandler(PromptItemService items)
    {
        _items = items;
    }

    public ChangeSetTargetType TargetType => ChangeSetTargetType.Prompt;

    public async Task<ChangeSetTargetState?> GetCurrentAsync(
        int tenantId,
        int ownerId,
        string targetId,
        CancellationToken cancellationToken = default)
    {
        var item = await _items.GetBestPromptAsync(targetId, isAvg: true).ConfigureAwait(false);
        if (tenantId > 0 && item.TenantId != tenantId)
        {
            return null;
        }

        return new ChangeSetTargetState(
            targetId,
            item.IsDraft ? "new" : item.FullVersion,
            $"prompt-version:{item.FullVersion}");
    }

    public async Task<ChangeSetTargetOperationResult> PromoteAsync(
        int tenantId,
        int ownerId,
        string targetId,
        string proposedRevision,
        string changeSetId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(changeSetId)
            || string.IsNullOrWhiteSpace(proposedRevision))
        {
            return new(false, "The Prompt proposal binding is incomplete.");
        }

        var item = await _items.GetObjectAsync(prompt =>
                prompt.FullVersion == proposedRevision
                && prompt.ChangeSetId == changeSetId
                && prompt.IsDraft)
            .ConfigureAwait(false);
        if (item == null || (tenantId > 0 && item.TenantId != tenantId))
        {
            return new(false, "The Prompt proposal was not found in the current scope.");
        }

        item.PublishProposal();
        await _items.SaveObjectAsync(item).ConfigureAwait(false);
        return new(true, NewRevision: item.FullVersion);
    }

    public async Task<ChangeSetTargetOperationResult> RollbackAsync(
        int tenantId,
        int ownerId,
        string targetId,
        string rollbackReference,
        CancellationToken cancellationToken = default)
    {
        var reference = rollbackReference?.Trim();
        if (reference?.StartsWith("prompt-version:", StringComparison.OrdinalIgnoreCase) == true)
        {
            reference = reference["prompt-version:".Length..];
        }

        var item = string.IsNullOrWhiteSpace(reference)
            ? null
            : await _items.GetObjectAsync(prompt => prompt.FullVersion == reference)
                .ConfigureAwait(false);
        if (item == null || (tenantId > 0 && item.TenantId != tenantId))
        {
            return new(false, "The Prompt rollback version was not found.");
        }

        item.DraftSwitch(true);
        await _items.SaveObjectAsync(item).ConfigureAwait(false);
        return new(true, NewRevision: item.FullVersion);
    }
}

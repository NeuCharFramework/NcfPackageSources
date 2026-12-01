/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: PromptProposalService.cs
    File description: Prompt Draft and ChangeSet proposal service

    Created by: Senparc - 20261201

----------------------------------------------------------------*/

using Senparc.Ncf.Service;
using Senparc.Ncf.Shared.Abstractions.Looping;
using Senparc.Ncf.Shared.Abstractions.Security;
using Senparc.Xncf.PromptRange.Domain.Models.DatabaseModel;
using Senparc.Xncf.SystemManager.Domain.Services;
using System;
using System.Threading.Tasks;

namespace Senparc.Xncf.PromptRange.Domain.Services;

/// <summary>
/// Binds one draft PromptItem to an approval-gated ChangeSet.
/// </summary>
public sealed class PromptProposalService
{
    private readonly LoopingChangeSetService _changeSets;
    private readonly LoopingChangeSetEvidenceService _evidence;
    private readonly PromptItemService _items;

    public PromptProposalService(
        LoopingChangeSetService changeSets,
        LoopingChangeSetEvidenceService evidence,
        PromptItemService items)
    {
        _changeSets = changeSets;
        _evidence = evidence;
        _items = items;
    }

    public async Task<PromptProposalResult> CreateAsync(
        PromptItem proposalItem,
        string targetId,
        string baseRevision,
        int ownerId,
        string intent)
    {
        ArgumentNullException.ThrowIfNull(proposalItem);
        if (!proposalItem.IsDraft)
        {
            throw new InvalidOperationException("Only a draft PromptItem can become a proposal.");
        }
        if (ownerId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ownerId));
        }

        var descriptor = ChangeSetDescriptor.CreateDraft(
            proposalItem.TenantId,
            ownerId,
            ownerId.ToString(),
            ChangeSetTargetType.Prompt,
            targetId,
            intent,
            CapabilityRiskClass.R1,
            new[] { $"prompt:{targetId}", $"proposal:{proposalItem.FullVersion}" },
            baseRevision,
            proposalItem.FullVersion,
            "Validated Prompt draft; publication remains gated.",
            "Prompt content is stored in a tenant-scoped draft and is not published.",
            "Prompt version, tenant scope, and draft binding validation");
        var changeSet = await _changeSets.CreateDraftAsync(descriptor).ConfigureAwait(false);

        proposalItem.BindChangeSet(changeSet.ChangeSetId);
        await _items.SaveObjectAsync(proposalItem).ConfigureAwait(false);
        await _evidence.AddAsync(
                changeSet.ChangeSetId,
                "validation",
                "passed",
                "Prompt draft was bound to the ChangeSet and remains unpublished.",
                null,
                ownerId.ToString(),
                "PromptProposalValidation",
                baseRevision)
            .ConfigureAwait(false);
        await _changeSets.TransitionAsync(changeSet, ChangeSetStatus.Planned).ConfigureAwait(false);
        await _changeSets.TransitionAsync(changeSet, ChangeSetStatus.AwaitingApproval).ConfigureAwait(false);

        return new PromptProposalResult(
            Guid.Parse(changeSet.ChangeSetId),
            proposalItem.FullVersion,
            ChangeSetStatus.AwaitingApproval,
            true);
    }
}

public sealed record PromptProposalResult(
    Guid ChangeSetId,
    string PromptCode,
    ChangeSetStatus Status,
    bool HumanApprovalRequired);

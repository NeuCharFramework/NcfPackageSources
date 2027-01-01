/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: AgentTemplateChangeSetTargetHandler.cs
    File description: AgentTemplate ChangeSet promotion and rollback adapter

    Created by: Senparc - 20261201

    Modified by: Senparc - 20261218
    Change description: Promote protected Agent parameter fields.

    Modified by: Senparc - 20261218
    Change description: v1.1.0-preview.5 Protect Agent proposal parameters and preserve selected task metadata.

    Modified by: Senparc - 20261227
    Change description: v1.1.0-preview.5 Extend Senparc.Xncf.AgentsManager capabilities and integration behavior.

----------------------------------------------------------------*/

using Senparc.Ncf.Shared.Abstractions.Looping;
using Senparc.Xncf.AgentsManager.Models.DatabaseModel;
using Microsoft.AspNetCore.DataProtection;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.AgentsManager.Domain.Services;

public sealed class AgentTemplateChangeSetTargetHandler
    : IChangeSetTargetHandler, IChangeSetTargetPromoter
{
    private readonly AgentsTemplateService _templates;
    private readonly AgentTemplateChangeSetDraftService _drafts;
    private readonly IDataProtector _protector;

    public AgentTemplateChangeSetTargetHandler(
        AgentsTemplateService templates,
        AgentTemplateChangeSetDraftService drafts,
        IDataProtectionProvider protectionProvider = null)
    {
        _templates = templates;
        _drafts = drafts;
        _protector = protectionProvider?.CreateProtector(
            AgentTemplateProposalProtection.Purpose);
    }

    public ChangeSetTargetType TargetType => ChangeSetTargetType.Agent;

    public async Task<ChangeSetTargetState?> GetCurrentAsync(
        int tenantId,
        int ownerId,
        string targetId,
        CancellationToken cancellationToken = default)
    {
        if (!int.TryParse(targetId, out var agentId) || agentId <= 0)
        {
            return null;
        }

        var template = await _templates
            .GetObjectAsync(item => item.Id == agentId)
            .ConfigureAwait(false);
        if (template == null || (tenantId > 0 && template.TenantId != tenantId))
        {
            return null;
        }

        return new ChangeSetTargetState(
            targetId,
            AgentTemplateProposalCodec.Fingerprint(template),
            $"agent:{template.Id}");
    }

    public async Task<ChangeSetTargetOperationResult> PromoteAsync(
        int tenantId,
        int ownerId,
        string targetId,
        string proposedRevision,
        string changeSetId,
        CancellationToken cancellationToken = default)
    {
        var draft = await GetDraftAsync(targetId, ownerId, changeSetId).ConfigureAwait(false);
        if (draft == null)
        {
            return new(false, "The AgentTemplate proposal was not found in the current scope.");
        }

        var template = await _templates
            .GetObjectAsync(item => item.Id == draft.AgentTemplateId)
            .ConfigureAwait(false);
        if (template == null || (tenantId > 0 && template.TenantId != tenantId))
        {
            return new(false, "The AgentTemplate target was not found in the current scope.");
        }
        if (!string.Equals(
                AgentTemplateProposalCodec.Fingerprint(template),
                draft.BaseFingerprint,
                StringComparison.Ordinal))
        {
            return new(false, "The AgentTemplate target changed after the proposal was created.");
        }

        var payload = AgentTemplateProposalProtection.Unprotect(
            draft.PayloadJson,
            _protector);
        if (payload == null)
        {
            return new(false, "The AgentTemplate proposal payload is invalid.");
        }

        template.UpdateFromDto(AgentTemplateProposalCodec.ToDto(template, payload));
        await _templates.SaveObjectAsync(template).ConfigureAwait(false);
        return new(true, NewRevision: AgentTemplateProposalCodec.Fingerprint(template));
    }

    public async Task<ChangeSetTargetOperationResult> RollbackAsync(
        int tenantId,
        int ownerId,
        string targetId,
        string rollbackReference,
        CancellationToken cancellationToken = default)
    {
        var draft = await GetDraftAsync(targetId, ownerId, rollbackReference).ConfigureAwait(false);
        if (draft == null)
        {
            return new(false, "The AgentTemplate rollback proposal was not found.");
        }

        var template = await _templates
            .GetObjectAsync(item => item.Id == draft.AgentTemplateId)
            .ConfigureAwait(false);
        if (template == null || (tenantId > 0 && template.TenantId != tenantId))
        {
            return new(false, "The AgentTemplate target was not found in the current scope.");
        }

        var payload = AgentTemplateProposalProtection.Unprotect(
            draft.PreviousPayloadJson,
            _protector);
        if (payload == null)
        {
            return new(false, "The AgentTemplate rollback payload is invalid.");
        }

        template.UpdateFromDto(AgentTemplateProposalCodec.ToDto(template, payload));
        await _templates.SaveObjectAsync(template).ConfigureAwait(false);
        return new(true, NewRevision: AgentTemplateProposalCodec.Fingerprint(template));
    }

    private async Task<AgentTemplateChangeSetDraft?> GetDraftAsync(
        string targetId,
        int ownerId,
        string changeSetId)
    {
        if (!int.TryParse(targetId, out var agentId) || agentId <= 0)
        {
            return null;
        }

        return await _drafts.GetObjectAsync(item =>
                item.AgentTemplateId == agentId
                && item.OwnerId == ownerId
                && item.ChangeSetId == changeSetId)
            .ConfigureAwait(false);
    }
}

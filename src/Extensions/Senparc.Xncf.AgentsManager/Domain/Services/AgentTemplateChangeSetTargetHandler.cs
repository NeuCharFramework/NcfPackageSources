/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: AgentTemplateChangeSetTargetHandler.cs
    File description: AgentTemplate ChangeSet promotion and rollback adapter

    Created by: Senparc - 20261201

----------------------------------------------------------------*/

using Senparc.Ncf.Shared.Abstractions.Looping;
using Senparc.Xncf.AgentsManager.Models.DatabaseModel;
using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.AgentsManager.Domain.Services;

public sealed class AgentTemplateChangeSetTargetHandler
    : IChangeSetTargetHandler, IChangeSetTargetPromoter
{
    private readonly AgentsTemplateService _templates;
    private readonly AgentTemplateChangeSetDraftService _drafts;

    public AgentTemplateChangeSetTargetHandler(
        AgentsTemplateService templates,
        AgentTemplateChangeSetDraftService drafts)
    {
        _templates = templates;
        _drafts = drafts;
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

        var payload = JsonSerializer.Deserialize<AgentTemplateProposalPayload>(draft.PayloadJson);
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

        var payload = JsonSerializer.Deserialize<AgentTemplateProposalPayload>(draft.PreviousPayloadJson);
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

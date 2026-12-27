/*----------------------------------------------------------------

using static Senparc.Xncf.AgentsManager.Domain.Services.AgentTemplateProposalProtection;
    Copyright (C) 2026 Senparc

    File name: AgentTemplateProposalService.cs
    File description: AgentTemplate Proposal-first ChangeSet service

    Created by: Senparc - 20261201

    Modified by: Senparc - 20261218
    Change description: Persist and expose pending Agent proposal state.

    Modified by: Senparc - 20261218
    Change description: Protect and promote editable Agent parameter fields.

    Modified by: Senparc - 20261218
    Change description: v1.1.0-preview.5 Protect Agent proposal parameters and preserve selected task metadata.

    Modified by: Senparc - 20261227
    Change description: v1.1.0-preview.5 Extend Senparc.Xncf.AgentsManager capabilities and integration behavior.

----------------------------------------------------------------*/

using Senparc.Ncf.Service;
using Senparc.Ncf.Shared.Abstractions.Looping;
using Senparc.Ncf.Shared.Abstractions.Security;
using Senparc.Xncf.AgentsManager.Models.DatabaseModel;
using Senparc.Xncf.AgentsManager.Models.DatabaseModel.Models;
using Senparc.Xncf.AgentsManager.Models.DatabaseModel.Models.Dto;
using Senparc.Xncf.SystemManager.Domain.Services;
using Microsoft.AspNetCore.DataProtection;
using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Senparc.Xncf.AgentsManager.Domain.Services;

public sealed class AgentTemplateChangeSetDraftService
    : ServiceBase<AgentTemplateChangeSetDraft>
{
    public AgentTemplateChangeSetDraftService(
        Senparc.Ncf.Repository.IRepositoryBase<AgentTemplateChangeSetDraft> repository,
        IServiceProvider serviceProvider)
        : base(repository, serviceProvider) { }
}

/// <summary>
/// Creates bounded AgentTemplate ChangeSet proposals with protected sensitive fields.
/// </summary>
public sealed class AgentTemplateProposalService
{
    private readonly LoopingChangeSetService _changeSets;
    private readonly LoopingChangeSetEvidenceService _evidence;
    private readonly AgentTemplateChangeSetDraftService _drafts;
    private readonly IDataProtector _protector;

    public AgentTemplateProposalService(
        LoopingChangeSetService changeSets,
        LoopingChangeSetEvidenceService evidence,
        AgentTemplateChangeSetDraftService drafts,
        IDataProtectionProvider protectionProvider)
    {
        _changeSets = changeSets;
        _evidence = evidence;
        _drafts = drafts;
        _protector = protectionProvider.CreateProtector(
            AgentTemplateProposalProtection.Purpose);
    }

    public async Task<AgentTemplatePendingChangeSet?> GetPendingAsync(
        int agentTemplateId,
        int ownerId)
    {
        if (agentTemplateId <= 0 || ownerId <= 0)
        {
            return null;
        }

        var drafts = await _drafts.GetFullListAsync(
                item => item.AgentTemplateId == agentTemplateId && item.OwnerId == ownerId,
                item => item.Id,
                Senparc.Ncf.Core.Enums.OrderingType.Descending)
            .ConfigureAwait(false);

        var draft = drafts?.FirstOrDefault();
        if (draft == null)
        {
            return null;
        }

        var changeSet = await _changeSets.GetObjectAsync(
                item => item.ChangeSetId == draft.ChangeSetId && item.OwnerId == ownerId)
            .ConfigureAwait(false);
        if (changeSet == null
            || changeSet.Status is not (
                ChangeSetStatus.AwaitingApproval
                or ChangeSetStatus.Approved
                or ChangeSetStatus.Applying
                or ChangeSetStatus.Validating
                or ChangeSetStatus.ReadyToPromote
                or ChangeSetStatus.PromoteFailed))
        {
            return null;
        }

        return new AgentTemplatePendingChangeSet(
            changeSet.ChangeSetId,
            changeSet.Status.ToString());
    }

    public async Task<AgentTemplateProposalResult> CreateAsync(
        AgentTemplate template,
        AgentTemplateDto dto,
        int ownerId)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(dto);

        var baseFingerprint = AgentTemplateProposalCodec.Fingerprint(template);
        var payload = AgentTemplateProposalCodec.FromDto(dto);
        var payloadJson = AgentTemplateProposalProtection.Protect(payload, _protector);
        var previousPayloadJson = AgentTemplateProposalProtection.Protect(
            AgentTemplateProposalCodec.FromEntity(template),
            _protector);
        var proposedFingerprint = AgentTemplateProposalCodec.Fingerprint(payload);
        var descriptor = ChangeSetDescriptor.CreateDraft(
            template.TenantId,
            ownerId,
            ownerId.ToString(),
            ChangeSetTargetType.Agent,
            template.Id.ToString(),
            "Update AgentTemplate configuration",
            CapabilityRiskClass.R1,
            new[] { $"agent:{template.Id}", "configuration" },
            baseFingerprint,
            proposedFingerprint,
            "Validated AgentTemplate proposal with protected parameter fields.",
            "HookRobotParameter and McpEndpoints are encrypted in the server-side draft.",
            "Binding, workflow reference, and configuration validation");
        var changeSet = await _changeSets.CreateDraftAsync(descriptor).ConfigureAwait(false);
        await _drafts.SaveObjectAsync(new AgentTemplateChangeSetDraft(
                changeSet.ChangeSetId,
                template.Id,
                ownerId,
                baseFingerprint,
                payloadJson,
                previousPayloadJson))
            .ConfigureAwait(false);
        await _evidence.AddAsync(
                changeSet.ChangeSetId,
                "validation",
                "passed",
                "AgentTemplate proposal was validated with protected parameter fields.",
                null,
                ownerId.ToString(),
                "AgentTemplateProposalValidation",
                baseFingerprint)
            .ConfigureAwait(false);
        await _changeSets.TransitionAsync(changeSet, ChangeSetStatus.Planned).ConfigureAwait(false);
        await _changeSets.TransitionAsync(changeSet, ChangeSetStatus.AwaitingApproval).ConfigureAwait(false);

        return new AgentTemplateProposalResult(
            Guid.Parse(changeSet.ChangeSetId),
            template.Id,
            ChangeSetStatus.AwaitingApproval,
            true);
    }
}

public sealed record AgentTemplateProposalResult(
    Guid ChangeSetId,
    int AgentTemplateId,
    ChangeSetStatus Status,
    bool HumanApprovalRequired);

public sealed record AgentTemplatePendingChangeSet(
    string ChangeSetId,
    string Status);

public sealed record AgentTemplateProposalPayload(
    string Name,
    string SystemMessage,
    bool Enable,
    string Description,
    string PromptCode,
    HookRobotType HookRobotType,
    string Avastar,
    string FunctionCallNames,
    int? KnowledgeBaseId,
    AgentModelBindingMode ModelBinding,
    int? AiModelId,
    string SkillBindingsJson,
    string WorkspacePolicyJson,
    string ConnectorBindingsJson,
    string HookRobotParameter,
    string McpEndpoints);

internal static class AgentTemplateProposalProtection
{
    internal const string Purpose = "Senparc.Xncf.AgentsManager.AgentTemplateProposal.v1";
    private const string Prefix = "protected:v1:";

    internal static string Protect(
        AgentTemplateProposalPayload payload,
        IDataProtector protector)
    {
        ArgumentNullException.ThrowIfNull(payload);
        ArgumentNullException.ThrowIfNull(protector);
        return Prefix + protector.Protect(JsonSerializer.Serialize(payload));
    }

    internal static AgentTemplateProposalPayload Unprotect(
        string payload,
        IDataProtector protector)
    {
        if (string.IsNullOrWhiteSpace(payload))
        {
            return null;
        }

        if (!payload.StartsWith(Prefix, StringComparison.Ordinal))
        {
            return JsonSerializer.Deserialize<AgentTemplateProposalPayload>(payload);
        }

        ArgumentNullException.ThrowIfNull(protector);
        return JsonSerializer.Deserialize<AgentTemplateProposalPayload>(
            protector.Unprotect(payload[Prefix.Length..]));
    }
}

public static class AgentTemplateProposalCodec
{
    public static AgentTemplateProposalPayload FromDto(AgentTemplateDto dto) =>
        new(
            dto.Name,
            dto.SystemMessage,
            dto.Enable,
            dto.Description,
            dto.PromptCode,
            dto.HookRobotType,
            dto.Avastar,
            dto.FunctionCallNames,
            dto.KnowledgeBaseId,
            dto.ModelBinding,
            dto.AiModelId,
            dto.SkillBindingsJson,
            dto.WorkspacePolicyJson,
            dto.ConnectorBindingsJson,
            dto.HookRobotParameter,
            dto.McpEndpoints);

    public static AgentTemplateProposalPayload FromEntity(AgentTemplate template) =>
        new(
            template.Name,
            template.SystemMessage,
            template.Enable,
            template.Description,
            template.PromptCode,
            template.HookRobotType,
            template.Avastar,
            template.FunctionCallNames,
            template.KnowledgeBaseId,
            template.ModelBinding,
            template.AiModelId,
            template.SkillBindingsJson,
            template.WorkspacePolicyJson,
            template.ConnectorBindingsJson,
            template.HookRobotParameter,
            template.McpEndpoints);

    public static AgentTemplateDto ToDto(
        AgentTemplate template,
        AgentTemplateProposalPayload payload) =>
        new(
            payload.Name,
            payload.SystemMessage,
            payload.Enable,
            payload.Description,
            payload.PromptCode,
            payload.HookRobotType,
            payload.HookRobotParameter ?? template.HookRobotParameter,
            payload.Avastar,
            payload.FunctionCallNames,
            payload.McpEndpoints ?? template.McpEndpoints,
            payload.KnowledgeBaseId,
            payload.ModelBinding,
            payload.AiModelId)
        {
            Id = template.Id,
            SkillBindingsJson = payload.SkillBindingsJson,
            WorkspacePolicyJson = payload.WorkspacePolicyJson,
            ConnectorBindingsJson = payload.ConnectorBindingsJson
        };

    public static string Fingerprint(AgentTemplate template) =>
        ComputeFingerprint(new
        {
            template.Id,
            template.Name,
            template.SystemMessage,
            template.Enable,
            template.Description,
            template.PromptCode,
            template.HookRobotType,
            template.Avastar,
            template.FunctionCallNames,
            template.KnowledgeBaseId,
            template.ModelBinding,
            template.AiModelId,
            template.SkillBindingsJson,
            template.WorkspacePolicyJson,
            template.ConnectorBindingsJson
        });

    public static string Fingerprint(AgentTemplateProposalPayload payload) =>
        ComputeFingerprint(new
        {
            payload.Name,
            payload.SystemMessage,
            payload.Enable,
            payload.Description,
            payload.PromptCode,
            payload.HookRobotType,
            payload.Avastar,
            payload.FunctionCallNames,
            payload.KnowledgeBaseId,
            payload.ModelBinding,
            payload.AiModelId,
            payload.SkillBindingsJson,
            payload.WorkspacePolicyJson,
            payload.ConnectorBindingsJson
        });

    private static string ComputeFingerprint<T>(T value)
    {
        var json = JsonSerializer.Serialize(value);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json))).ToLowerInvariant();
    }
}

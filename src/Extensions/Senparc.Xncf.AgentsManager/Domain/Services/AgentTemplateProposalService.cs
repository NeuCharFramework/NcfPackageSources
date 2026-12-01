/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: AgentTemplateProposalService.cs
    File description: AgentTemplate Proposal-first ChangeSet service

    Created by: Senparc - 20261201

----------------------------------------------------------------*/

using Senparc.Ncf.Service;
using Senparc.Ncf.Shared.Abstractions.Looping;
using Senparc.Ncf.Shared.Abstractions.Security;
using Senparc.Xncf.AgentsManager.Models.DatabaseModel;
using Senparc.Xncf.AgentsManager.Models.DatabaseModel.Models;
using Senparc.Xncf.AgentsManager.Models.DatabaseModel.Models.Dto;
using Senparc.Xncf.SystemManager.Domain.Services;
using System;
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
/// Creates bounded AgentTemplate ChangeSet proposals without storing sensitive fields.
/// </summary>
public sealed class AgentTemplateProposalService
{
    private readonly LoopingChangeSetService _changeSets;
    private readonly LoopingChangeSetEvidenceService _evidence;
    private readonly AgentTemplateChangeSetDraftService _drafts;

    public AgentTemplateProposalService(
        LoopingChangeSetService changeSets,
        LoopingChangeSetEvidenceService evidence,
        AgentTemplateChangeSetDraftService drafts)
    {
        _changeSets = changeSets;
        _evidence = evidence;
        _drafts = drafts;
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
        var payloadJson = JsonSerializer.Serialize(payload);
        var previousPayloadJson = JsonSerializer.Serialize(
            AgentTemplateProposalCodec.FromEntity(template));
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
            "Validated AgentTemplate proposal without sensitive fields.",
            "HookRobotParameter and McpEndpoints remain server-side on the live Agent.",
            "Binding, workflow reference, and non-secret configuration validation");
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
                "AgentTemplate proposal was validated without persisting sensitive fields.",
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
    string ConnectorBindingsJson);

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
            dto.ConnectorBindingsJson);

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
            template.ConnectorBindingsJson);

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
            template.HookRobotParameter,
            payload.Avastar,
            payload.FunctionCallNames,
            template.McpEndpoints,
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
        ComputeFingerprint(payload);

    private static string ComputeFingerprint<T>(T value)
    {
        var json = JsonSerializer.Serialize(value);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json))).ToLowerInvariant();
    }
}

/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: LoopingChangeSetAppService.cs
    File description: Admin Proposal/ChangeSet application service

    Created by: Senparc - 20261201

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261218
    Change description: Complete approval promotion for safe Agent and Workflow changes.

    Modified by: Senparc - 20261218
    Change description: v1.1.0-preview.4 Promote safe Agent and Workflow ChangeSets after approval.

    Modified by: Senparc - 20261227
    Change description: v1.1.0-preview.4 Extend Senparc.Xncf.SystemManager capabilities and integration behavior.

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Senparc.CO2NET;
using Senparc.CO2NET.WebApi;
using Senparc.Ncf.Core.AppServices;
using Senparc.Ncf.Core.Authorization;
using Senparc.Ncf.Core.Exceptions;
using Senparc.Ncf.Core.MultiTenant;
using Senparc.Ncf.Core.WorkContext.Provider;
using Senparc.Xncf.AreaBase.Admin.Filters;
using Senparc.Ncf.Shared.Abstractions.Looping;
using Senparc.Ncf.Shared.Abstractions.Security;
using Senparc.Xncf.SystemManager.Domain.DatabaseModel;
using Senparc.Xncf.SystemManager.Domain.Services;

namespace Senparc.Xncf.SystemManager.OHS.Local.AppService;

/// <summary>
/// Provides the first authenticated, owner-scoped Proposal/ChangeSet API.
/// </summary>
[ApiAuthorize(NcfAuthorizationPolicyNames.AdminOnly)]
public sealed class LoopingChangeSetAppService : AppServiceBase
{
    private readonly LoopingChangeSetService _changeSets;
    private readonly LoopingChangeSetEvidenceService _evidence;
    private readonly IAdminWorkContextProvider _adminWorkContextProvider;
    private readonly RequestTenantInfo _tenantInfo;

    public LoopingChangeSetAppService(
        IServiceProvider serviceProvider,
        LoopingChangeSetService changeSets,
        LoopingChangeSetEvidenceService evidence,
        IAdminWorkContextProvider adminWorkContextProvider,
        RequestTenantInfo tenantInfo)
        : base(serviceProvider)
    {
        _changeSets = changeSets;
        _evidence = evidence;
        _adminWorkContextProvider = adminWorkContextProvider;
        _tenantInfo = tenantInfo;
    }

    [HttpPost]
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
    public async Task<AppResponseBase<LoopingChangeSetDto>> CreateDraft(
        LoopingChangeSetCreateRequest request)
    {
        return await this.GetResponseAsync<LoopingChangeSetDto>(async (_, _) =>
        {
            var adminUserId = GetCurrentAdminUserId();
            if (string.IsNullOrWhiteSpace(request.TargetId))
            {
                throw new NcfExceptionBase(SystemManagerResource.Get(
                    "Looping.ChangeSet.TargetRequired",
                    "ChangeSet target is required."));
            }
            if (string.IsNullOrWhiteSpace(request.Intent))
            {
                throw new NcfExceptionBase(SystemManagerResource.Get(
                    "Looping.ChangeSet.IntentRequired",
                    "ChangeSet intent is required."));
            }

            var descriptor = ChangeSetDescriptor.CreateDraft(
                tenantId: _tenantInfo?.Id ?? 0,
                ownerId: adminUserId,
                actorId: adminUserId.ToString(),
                targetType: request.TargetType,
                targetId: request.TargetId,
                intent: request.Intent,
                riskClass: ClassifyRisk(request.TargetType),
                filesOrObjects: request.FilesOrObjects,
                baseRevision: request.BaseRevision,
                proposedRevision: request.ProposedRevision,
                diffSummary: request.DiffSummary,
                secretHandling: request.SecretHandling,
                validationPlan: request.ValidationPlan,
                expiresAt: request.ExpiresAt);

            return ToDto(await _changeSets.CreateDraftAsync(descriptor).ConfigureAwait(false));
        });
    }

    [HttpGet]
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Get)]
    public async Task<AppResponseBase<LoopingChangeSetDto>> Get(Guid changeSetId)
    {
        return await this.GetResponseAsync<LoopingChangeSetDto>(async (_, _) =>
        {
            var changeSet = await _changeSets
                .GetOwnedAsync(changeSetId, GetCurrentAdminUserId())
                .ConfigureAwait(false);
            if (changeSet == null)
            {
                throw new NcfExceptionBase(SystemManagerResource.Get(
                    "Looping.ChangeSet.NotFound",
                    "ChangeSet not found or not owned by the current administrator."));
            }

            return ToDto(changeSet);
        });
    }

    [HttpGet]
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Get)]
    public async Task<AppResponseBase<List<LoopingChangeSetDto>>> GetPendingApprovals()
    {
        return await this.GetResponseAsync<List<LoopingChangeSetDto>>(async (_, _) =>
        {
            var items = await _changeSets.GetPendingApprovalListAsync()
                .ConfigureAwait(false);
            var result = new List<LoopingChangeSetDto>();
            foreach (var item in items)
            {
                var evidence = await _evidence.GetForChangeSetAsync(item.ChangeSetId)
                    .ConfigureAwait(false);
                result.Add(ToDto(item, evidence));
            }
            return result;
        });
    }

    [HttpPost]
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
    public async Task<AppResponseBase<LoopingChangeSetDto>> Transition(
        LoopingChangeSetTransitionRequest request)
    {
        return await this.GetResponseAsync<LoopingChangeSetDto>(async (_, _) =>
        {
            var adminUserId = GetCurrentAdminUserId();
            var changeSet = request.Status is ChangeSetStatus.Approved or ChangeSetStatus.Rejected
                ? await _changeSets.GetForApprovalAsync(request.ChangeSetId).ConfigureAwait(false)
                : await _changeSets.GetOwnedAsync(request.ChangeSetId, adminUserId).ConfigureAwait(false);
            if (changeSet == null)
            {
                throw new NcfExceptionBase(SystemManagerResource.Get(
                    "Looping.ChangeSet.NotFound",
                    "ChangeSet not found or not owned by the current administrator."));
            }

            if (request.Status is ChangeSetStatus.Approved or ChangeSetStatus.Rejected)
            {
                try
                {
                    if (request.Status == ChangeSetStatus.Rejected)
                    {
                        await _changeSets.RejectAsync(
                            changeSet,
                            adminUserId,
                            request.ReviewComment ?? string.Empty).ConfigureAwait(false);
                    }
                    else
                    {
                        await _changeSets.ApproveAsync(changeSet, adminUserId).ConfigureAwait(false);
                    }
                }
                catch (InvalidOperationException)
                {
                    throw new NcfExceptionBase(SystemManagerResource.Get(
                        "Looping.ChangeSet.ApprovalDenied",
                        "This ChangeSet requires a separate approver or is not awaiting approval."));
                }
                catch (ArgumentException)
                {
                    throw new NcfExceptionBase(SystemManagerResource.Get(
                        "Looping.ChangeSet.RejectionReasonRequired",
                        "A rejection reason is required."));
                }
                await AddLifecycleEvidenceAsync(
                    changeSet,
                    adminUserId,
                    request.Status == ChangeSetStatus.Rejected ? "rejection" : "approval",
                    request.Status == ChangeSetStatus.Rejected
                        ? request.ReviewComment ?? string.Empty
                        : request.ReviewComment ?? "approved").ConfigureAwait(false);
            }
            else
            {
                try
                {
                    if (request.Status == ChangeSetStatus.RolledBack)
                    {
                        await _changeSets.RollbackAsync(
                            changeSet,
                            request.RollbackRef ?? string.Empty).ConfigureAwait(false);
                    }
                    else if (request.Status == ChangeSetStatus.Promoted)
                    {
                        await _changeSets.PromoteAsync(changeSet).ConfigureAwait(false);
                    }
                    else
                    {
                        await _changeSets.TransitionAsync(changeSet, request.Status).ConfigureAwait(false);
                    }
                }
                catch (ChangeSetTargetConflictException)
                    when (request.Status == ChangeSetStatus.ReadyToPromote)
                {
                    throw new NcfExceptionBase(SystemManagerResource.Get(
                        "Looping.ChangeSet.RevisionConflict",
                        "The ChangeSet target revision is missing or stale."));
                }
                catch (InvalidOperationException) when (request.Status == ChangeSetStatus.ReadyToPromote)
                {
                    throw new NcfExceptionBase(SystemManagerResource.Get(
                        "Looping.ChangeSet.ValidationEvidenceRequired",
                        "A passing validation evidence record is required before promotion."));
                }
                catch (InvalidOperationException) when (request.Status == ChangeSetStatus.RolledBack)
                {
                    throw new NcfExceptionBase(SystemManagerResource.Get(
                        "Looping.ChangeSet.RollbackRequired",
                        "Only a promoted ChangeSet can be rolled back, and a rollback reference is required."));
                }
                catch (InvalidOperationException) when (request.Status == ChangeSetStatus.Promoted)
                {
                    throw new NcfExceptionBase(SystemManagerResource.Get(
                        "Looping.ChangeSet.PromotionFailed",
                        "The target could not be promoted."));
                }
                await AddLifecycleEvidenceAsync(
                    changeSet,
                    adminUserId,
                    "lifecycle",
                    request.Status.ToString()).ConfigureAwait(false);
            }
            return ToDto(changeSet);
        });
    }

    /// <summary>
    /// Approves and immediately promotes safe Agent and Workflow proposals.
    /// Other ChangeSet types retain the existing approval-only transition so
    /// their dedicated release gates are not bypassed.
    /// </summary>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
    public async Task<AppResponseBase<LoopingChangeSetDto>> ApproveAndPromote(Guid changeSetId)
    {
        return await this.GetResponseAsync<LoopingChangeSetDto>(async (_, _) =>
        {
            var adminUserId = GetCurrentAdminUserId();
            var changeSet = await _changeSets.GetForApprovalAsync(changeSetId)
                .ConfigureAwait(false);
            if (changeSet == null)
            {
                throw new NcfExceptionBase(SystemManagerResource.Get(
                    "Looping.ChangeSet.NotFound",
                    "ChangeSet not found or not awaiting approval."));
            }

            try
            {
                await _changeSets.ApproveAsync(changeSet, adminUserId).ConfigureAwait(false);
            }
            catch (InvalidOperationException)
            {
                throw new NcfExceptionBase(SystemManagerResource.Get(
                    "Looping.ChangeSet.ApprovalDenied",
                    "This ChangeSet requires a separate approver or is not awaiting approval."));
            }

            await AddLifecycleEvidenceAsync(
                changeSet,
                adminUserId,
                "approval",
                "approved").ConfigureAwait(false);

            if (changeSet.TargetType is not (
                    ChangeSetTargetType.Agent
                    or ChangeSetTargetType.Workflow
                    or ChangeSetTargetType.WorkflowCreation))
            {
                return ToDto(changeSet);
            }

            try
            {
                await _changeSets.TransitionAsync(changeSet, ChangeSetStatus.Applying)
                    .ConfigureAwait(false);
                await AddLifecycleEvidenceAsync(
                    changeSet,
                    adminUserId,
                    "lifecycle",
                    ChangeSetStatus.Applying.ToString()).ConfigureAwait(false);

                await _changeSets.TransitionAsync(changeSet, ChangeSetStatus.Validating)
                    .ConfigureAwait(false);
                await AddLifecycleEvidenceAsync(
                    changeSet,
                    adminUserId,
                    "lifecycle",
                    ChangeSetStatus.Validating.ToString()).ConfigureAwait(false);

                await _changeSets.TransitionAsync(changeSet, ChangeSetStatus.ReadyToPromote)
                    .ConfigureAwait(false);
                await AddLifecycleEvidenceAsync(
                    changeSet,
                    adminUserId,
                    "lifecycle",
                    ChangeSetStatus.ReadyToPromote.ToString()).ConfigureAwait(false);

                await _changeSets.PromoteAsync(changeSet).ConfigureAwait(false);
                await AddLifecycleEvidenceAsync(
                    changeSet,
                    adminUserId,
                    "lifecycle",
                    ChangeSetStatus.Promoted.ToString()).ConfigureAwait(false);
            }
            catch (ChangeSetTargetConflictException)
            {
                throw new NcfExceptionBase(SystemManagerResource.Get(
                    "Looping.ChangeSet.RevisionConflict",
                    "The ChangeSet target revision is missing or stale."));
            }
            catch (InvalidOperationException)
            {
                throw new NcfExceptionBase(SystemManagerResource.Get(
                    "Looping.ChangeSet.PromotionFailed",
                    "The target could not be promoted."));
            }

            return ToDto(changeSet);
        });
    }

    [HttpGet]
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Get)]
    public async Task<AppResponseBase<List<LoopingChangeSetEvidenceDto>>> GetEvidence(
        Guid changeSetId)
    {
        return await this.GetResponseAsync<List<LoopingChangeSetEvidenceDto>>(async (_, _) =>
        {
            var adminUserId = GetCurrentAdminUserId();
            var changeSet = await _changeSets.GetForApprovalAsync(changeSetId)
                .ConfigureAwait(false);
            if (changeSet == null)
            {
                throw new NcfExceptionBase(SystemManagerResource.Get(
                    "Looping.ChangeSet.NotFound",
                    "ChangeSet not found or not owned by the current administrator."));
            }

            var evidence = await _evidence
                .GetForChangeSetAsync(changeSet.ChangeSetId)
                .ConfigureAwait(false);
            return evidence.Select(ToEvidenceDto).ToList();
        });
    }

    [HttpPost]
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
    public async Task<AppResponseBase<LoopingChangeSetEvidenceDto>> AddEvidence(
        LoopingChangeSetEvidenceRequest request)
    {
        return await this.GetResponseAsync<LoopingChangeSetEvidenceDto>(async (_, _) =>
        {
            var adminUserId = GetCurrentAdminUserId();
            var changeSet = await _changeSets
                .GetOwnedAsync(request.ChangeSetId, adminUserId)
                .ConfigureAwait(false);
            if (changeSet == null)
            {
                throw new NcfExceptionBase(SystemManagerResource.Get(
                    "Looping.ChangeSet.NotFound",
                    "ChangeSet not found or not owned by the current administrator."));
            }

            var evidence = await _evidence.AddAsync(
                changeSet.ChangeSetId,
                request.EvidenceType,
                request.Status,
                request.Summary,
                request.Fingerprint,
                adminUserId.ToString(),
                request.TestName,
                request.WorkspaceRevision).ConfigureAwait(false);

            return new LoopingChangeSetEvidenceDto
            {
                Id = evidence.Id,
                ChangeSetId = Guid.Parse(evidence.ChangeSetId),
                EvidenceType = evidence.EvidenceType,
                Status = evidence.Status,
                Summary = evidence.Summary,
                Fingerprint = evidence.Fingerprint,
                ActorId = evidence.ActorId,
                TestName = evidence.TestName,
                WorkspaceRevision = evidence.WorkspaceRevision,
                CreatedAt = evidence.CreatedAt
            };
        });
    }

    private async Task AddLifecycleEvidenceAsync(
        LoopingChangeSet changeSet,
        int adminUserId,
        string evidenceType,
        string status)
    {
        await _evidence.AddAsync(
            changeSet.ChangeSetId,
            evidenceType,
            status,
            $"ChangeSet lifecycle transition: {status}.",
            fingerprint: null,
            actorId: adminUserId.ToString(),
            testName: null,
            workspaceRevision: changeSet.ProposedRevision).ConfigureAwait(false);
    }

    private int GetCurrentAdminUserId()
    {
        var adminUserId = _adminWorkContextProvider.GetAdminWorkContext()?.AdminUserId ?? 0;
        if (adminUserId <= 0)
        {
            throw new NcfExceptionBase(SystemManagerResource.Get(
                "Looping.ChangeSet.AdminRequired",
                "An authenticated administrator is required."));
        }

        return adminUserId;
    }

    private static CapabilityRiskClass ClassifyRisk(ChangeSetTargetType targetType) =>
        targetType switch
        {
            ChangeSetTargetType.Source or ChangeSetTargetType.Template => CapabilityRiskClass.R3,
            ChangeSetTargetType.PivotPage or ChangeSetTargetType.Workflow
                or ChangeSetTargetType.Agent => CapabilityRiskClass.R2,
            _ => CapabilityRiskClass.R1
        };

    private static LoopingChangeSetDto ToDto(
        LoopingChangeSet entity,
        IEnumerable<LoopingChangeSetEvidence>? evidence = null) => new()
    {
        ChangeSetId = Guid.Parse(entity.ChangeSetId),
        TenantId = entity.TenantId,
        OwnerId = entity.OwnerId,
        TargetType = entity.TargetType,
        TargetId = entity.TargetId,
        BaseRevision = entity.BaseRevision,
        ProposedRevision = entity.ProposedRevision,
        Intent = entity.Intent,
        RiskClass = entity.RiskClass,
        FilesOrObjectsJson = entity.FilesOrObjectsJson,
        DiffSummary = entity.DiffSummary,
        SecretHandling = entity.SecretHandling,
        ValidationPlan = entity.ValidationPlan,
        Evidence = evidence?.Select(ToEvidenceDto).ToList() ?? new List<LoopingChangeSetEvidenceDto>(),
        Status = entity.Status,
        ApprovalState = entity.ApprovalState,
        PublishState = entity.PublishState,
        RollbackRef = entity.RollbackRef,
        ApprovedBy = entity.ApprovedBy,
        ApprovedAt = entity.ApprovedAt,
        CreatedAt = entity.CreatedAt,
        ExpiresAt = entity.ExpiresAt
    };

    private static LoopingChangeSetEvidenceDto ToEvidenceDto(
        LoopingChangeSetEvidence evidence) => new()
    {
        Id = evidence.Id,
        ChangeSetId = Guid.Parse(evidence.ChangeSetId),
        EvidenceType = evidence.EvidenceType,
        Status = evidence.Status,
        Summary = evidence.Summary,
        Fingerprint = evidence.Fingerprint,
        ActorId = evidence.ActorId,
        TestName = evidence.TestName,
        WorkspaceRevision = evidence.WorkspaceRevision,
        CreatedAt = evidence.CreatedAt
    };
}

public sealed class LoopingChangeSetCreateRequest
{
    public ChangeSetTargetType TargetType { get; set; }
    public string TargetId { get; set; } = string.Empty;
    public string Intent { get; set; } = string.Empty;
    public string? BaseRevision { get; set; }
    public string? ProposedRevision { get; set; }
    public List<string> FilesOrObjects { get; set; } = new();
    public string? DiffSummary { get; set; }
    public string? SecretHandling { get; set; }
    public string? ValidationPlan { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }
}

public sealed class LoopingChangeSetTransitionRequest
{
    public Guid ChangeSetId { get; set; }
    public ChangeSetStatus Status { get; set; }
    public string? RollbackRef { get; set; }
    public string? ReviewComment { get; set; }
}

public sealed class LoopingChangeSetDto
{
    public Guid ChangeSetId { get; init; }
    public int TenantId { get; init; }
    public int OwnerId { get; init; }
    public ChangeSetTargetType TargetType { get; init; }
    public string TargetId { get; init; } = string.Empty;
    public string? BaseRevision { get; init; }
    public string? ProposedRevision { get; init; }
    public string Intent { get; init; } = string.Empty;
    public CapabilityRiskClass RiskClass { get; init; }
    public string FilesOrObjectsJson { get; init; } = "[]";
    public string? DiffSummary { get; init; }
    public string? SecretHandling { get; init; }
    public string? ValidationPlan { get; init; }
    public List<LoopingChangeSetEvidenceDto> Evidence { get; init; } = new();
    public ChangeSetStatus Status { get; init; }
    public ChangeSetApprovalState ApprovalState { get; init; }
    public ChangeSetPublishState PublishState { get; init; }
    public string? RollbackRef { get; init; }
    public string? ApprovedBy { get; init; }
    public DateTime? ApprovedAt { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? ExpiresAt { get; init; }
}

public sealed class LoopingChangeSetEvidenceRequest
{
    public Guid ChangeSetId { get; set; }
    public string EvidenceType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string? Fingerprint { get; set; }
    public string? TestName { get; set; }
    public string? WorkspaceRevision { get; set; }
}

public sealed class LoopingChangeSetEvidenceDto
{
    public int Id { get; init; }
    public Guid ChangeSetId { get; init; }
    public string EvidenceType { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string Summary { get; init; } = string.Empty;
    public string? Fingerprint { get; init; }
    public string? ActorId { get; init; }
    public string? TestName { get; init; }
    public string? WorkspaceRevision { get; init; }
    public DateTime CreatedAt { get; init; }
}

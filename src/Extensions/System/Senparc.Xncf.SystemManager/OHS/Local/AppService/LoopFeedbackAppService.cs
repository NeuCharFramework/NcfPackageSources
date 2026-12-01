using Microsoft.AspNetCore.Mvc;
using Senparc.CO2NET;
using Senparc.CO2NET.WebApi;
using Senparc.Ncf.Core.AppServices;
using Senparc.Ncf.Core.Authorization;
using Senparc.Ncf.Core.MultiTenant;
using Senparc.Ncf.Core.WorkContext.Provider;
using Senparc.Ncf.Shared.Abstractions.Looping;
using Senparc.Xncf.AreaBase.Admin.Filters;
using Senparc.Xncf.SystemManager.Domain.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.SystemManager.OHS.Local.AppService;

[ApiAuthorize(NcfAuthorizationPolicyNames.AdminOnly)]
public sealed class LoopFeedbackAppService : AppServiceBase
{
    private readonly LoopFeedbackService _feedback;
    private readonly IAdminWorkContextProvider _admin;
    private readonly RequestTenantInfo _tenant;
    private readonly LoopProposalService _proposals;

    public LoopFeedbackAppService(
        IServiceProvider serviceProvider,
        LoopFeedbackService feedback,
        IAdminWorkContextProvider admin,
        RequestTenantInfo tenant,
        LoopProposalService proposals)
        : base(serviceProvider)
    {
        _feedback = feedback;
        _admin = admin;
        _tenant = tenant;
        _proposals = proposals;
    }

    [HttpPost]
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
    public async Task<AppResponseBase<LoopFeedbackDto>> Create(LoopFeedbackCreateRequest request)
    {
        return await this.GetResponseAsync<LoopFeedbackDto>(async (_, _) =>
        {
            ArgumentNullException.ThrowIfNull(request);
            var ownerId = _admin.GetAdminWorkContext()?.AdminUserId ?? 0;
            var record = LoopFeedbackRecord.Create(
                _tenant?.Id ?? 0,
                ownerId,
                request.TargetId,
                request.TargetType,
                request.Category,
                request.Summary,
                request.Source,
                request.Severity,
                request.Disposition,
                request.ChangeSetId,
                request.EvidenceId,
                request.CorrelationId);
            var entity = await _feedback.CreateAsync(record).ConfigureAwait(false);
            return new LoopFeedbackDto(
                Guid.Parse(entity.FeedbackId),
                entity.TenantId,
                entity.OwnerId,
                entity.TargetType,
                entity.TargetId,
                entity.Category,
                entity.Severity,
                entity.Disposition);
        });
    }

    [HttpGet]
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Get)]
    public async Task<AppResponseBase<IReadOnlyList<LoopProposalDto>>> SuggestProposals()
    {
        return await this.GetResponseAsync<IReadOnlyList<LoopProposalDto>>(async (_, _) =>
        {
            var ownerId = _admin.GetAdminWorkContext()?.AdminUserId ?? 0;
            var feedback = await _feedback.GetRecentAsync(ownerId).ConfigureAwait(false);
            return _proposals.Suggest(feedback)
                .Select(item => new LoopProposalDto(
                    item.ProposalId,
                    item.ParentFeedbackId,
                    item.TenantId,
                    item.OwnerId,
                    item.TargetType,
                    item.TargetId,
                    item.Intent,
                    item.HumanApprovalRequired))
                .ToArray();
        });
    }
}

public sealed class LoopFeedbackCreateRequest
{
    public string TargetId { get; set; } = string.Empty;
    public ChangeSetTargetType TargetType { get; set; }
    public string Category { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public LoopFeedbackSource Source { get; set; }
    public LoopFeedbackSeverity Severity { get; set; }
    public LoopFeedbackDisposition Disposition { get; set; }
    public string? ChangeSetId { get; set; }
    public string? EvidenceId { get; set; }
    public string? CorrelationId { get; set; }
}

public sealed record LoopFeedbackDto(
    Guid FeedbackId,
    int TenantId,
    int OwnerId,
    ChangeSetTargetType TargetType,
    string TargetId,
    string Category,
    LoopFeedbackSeverity Severity,
    LoopFeedbackDisposition Disposition);

public sealed record LoopProposalDto(
    Guid ProposalId,
    Guid? ParentFeedbackId,
    int TenantId,
    int OwnerId,
    ChangeSetTargetType TargetType,
    string TargetId,
    string Intent,
    bool HumanApprovalRequired);

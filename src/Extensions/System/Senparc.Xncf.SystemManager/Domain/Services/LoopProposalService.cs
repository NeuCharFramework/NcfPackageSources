using Senparc.Ncf.Shared.Abstractions.Looping;
using Senparc.Xncf.SystemManager.Domain.DatabaseModel;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Senparc.Xncf.SystemManager.Domain.Services;

/// <summary>
/// Converts bounded feedback into candidate proposals without creating or applying
/// a ChangeSet. Human approval remains mandatory.
/// </summary>
public sealed class LoopProposalService
{
    public IReadOnlyList<LoopIterationProposal> Suggest(
        IEnumerable<LoopFeedback> feedback,
        LoopFeedbackPolicy? policy = null)
    {
        var normalizedPolicy = (policy ?? new LoopFeedbackPolicy()).Normalize();
        if (!normalizedPolicy.AutomaticProposalAllowed)
        {
            return Array.Empty<LoopIterationProposal>();
        }

        return (feedback ?? Array.Empty<LoopFeedback>())
            .Where(item => item.Disposition == LoopFeedbackDisposition.CreateProposal)
            .Where(item => item.Severity >= LoopFeedbackSeverity.Warning)
            .GroupBy(item => (item.TenantId, item.OwnerId, item.TargetType, item.TargetId))
            .Select(group => ToRecord(group.OrderByDescending(item => item.ObservedAt).First()))
            .Select(record => LoopIterationProposal.Create(
                record,
                $"Review feedback for {record.TargetType}:{record.TargetId}."))
            .ToArray();
    }

    private static LoopFeedbackRecord ToRecord(LoopFeedback item) =>
        LoopFeedbackRecord.Create(
            item.TenantId,
            item.OwnerId,
            item.TargetId,
            item.TargetType,
            item.Category,
            item.Summary,
            item.Source,
            item.Severity,
            item.Disposition,
            item.ChangeSetId,
            item.EvidenceId,
            item.CorrelationId,
            new DateTimeOffset(item.ObservedAt, TimeSpan.Zero));
}

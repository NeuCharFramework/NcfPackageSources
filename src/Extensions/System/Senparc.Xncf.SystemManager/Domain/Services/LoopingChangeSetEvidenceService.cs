/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: LoopingChangeSetEvidenceService.cs
    File description: Looping ChangeSet evidence persistence service

    Created by: Senparc - 20261201

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Senparc.Ncf.Service;
using Senparc.Xncf.SystemManager.ACL.Repository;
using Senparc.Xncf.SystemManager.Domain.DatabaseModel;

namespace Senparc.Xncf.SystemManager.Domain.Services;

public sealed class LoopingChangeSetEvidenceService
    : ServiceBase<LoopingChangeSetEvidence>
{
    public static bool HasPassedValidation(
        IEnumerable<LoopingChangeSetEvidence> evidence) =>
        evidence.Any(item =>
            string.Equals(item.EvidenceType, "validation", StringComparison.OrdinalIgnoreCase)
            && string.Equals(item.Status, "passed", StringComparison.OrdinalIgnoreCase));

    public LoopingChangeSetEvidenceService(
        ILoopingChangeSetEvidenceRepository repository,
        IServiceProvider serviceProvider)
        : base(repository, serviceProvider)
    {
    }

    public async Task<LoopingChangeSetEvidence> AddAsync(
        string changeSetId,
        string evidenceType,
        string status,
        string summary,
        string? fingerprint,
        string? actorId,
        string? testName,
        string? workspaceRevision)
    {
        var evidence = new LoopingChangeSetEvidence(
            changeSetId,
            evidenceType,
            status,
            summary,
            fingerprint,
            actorId,
            testName,
            workspaceRevision);
        await SaveObjectAsync(evidence).ConfigureAwait(false);
        return evidence;
    }

    /// <summary>Loads evidence for one ChangeSet within the current tenant scope.</summary>
    public async Task<IReadOnlyList<LoopingChangeSetEvidence>> GetForChangeSetAsync(
        string changeSetId)
    {
        var evidence = await GetFullListAsync(
            item => item.ChangeSetId == changeSetId,
            item => item.CreatedAt,
            Senparc.Ncf.Core.Enums.OrderingType.Ascending).ConfigureAwait(false);
        return evidence?.ToList() ?? new List<LoopingChangeSetEvidence>();
    }
}

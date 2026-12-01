/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: XncfDevelopmentChangeSetTargetPromoter.cs
    File description: Source ChangeSet promotion bridge for applied XNCF jobs

    Created by: Senparc - 20261201

----------------------------------------------------------------*/

using Senparc.Ncf.Shared.Abstractions.Looping;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.XncfBuilder.Domain.Services.Development;

/// <summary>
/// Confirms that the separately protected XncfDevelopmentJob apply operation
/// completed before the generic ChangeSet is marked Promoted.
/// </summary>
public sealed class XncfDevelopmentChangeSetTargetPromoter : IChangeSetTargetPromoter
{
    private readonly IXncfDevelopmentJobStateStore _stateStore;

    public XncfDevelopmentChangeSetTargetPromoter(IXncfDevelopmentJobStateStore stateStore)
    {
        _stateStore = stateStore;
    }

    public ChangeSetTargetType TargetType => ChangeSetTargetType.Source;

    public async Task<ChangeSetTargetOperationResult> PromoteAsync(
        int tenantId,
        int ownerId,
        string targetId,
        string proposedRevision,
        string changeSetId,
        CancellationToken cancellationToken = default)
    {
        var snapshot = await _stateStore
            .GetAsync(targetId, tenantId, cancellationToken)
            .ConfigureAwait(false);
        if (snapshot == null ||
            snapshot.OwnerAdminUserId != ownerId ||
            !string.Equals(snapshot.ChangeSetId, changeSetId, StringComparison.OrdinalIgnoreCase))
        {
            return new(false, "The isolated source job is not owned by the current scope.");
        }
        if (snapshot.Stage != XncfDevelopmentJobStage.Applied)
        {
            return new(false, "The isolated source job has not completed the approved apply step.");
        }

        return new(true, NewRevision: snapshot.WorkspaceModuleFingerprint);
    }
}

/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: ChangeSetTargetContracts.cs
    File description: ChangeSet target revision and rollback contracts

    Created by: Senparc - 20261201

----------------------------------------------------------------*/

using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Ncf.Shared.Abstractions.Looping;

/// <summary>Describes the current revision of a target owned by one administrator.</summary>
public sealed record ChangeSetTargetState(
    string TargetId,
    string CurrentRevision,
    string? RollbackReference);

/// <summary>Describes the result of a target-specific rollback operation.</summary>
public sealed record ChangeSetTargetOperationResult(
    bool Success,
    string? ErrorMessage = null,
    string? NewRevision = null);

/// <summary>
/// Bridges the generic ChangeSet control plane to one concrete target type.
/// </summary>
public interface IChangeSetTargetHandler
{
    ChangeSetTargetType TargetType { get; }

    Task<ChangeSetTargetState?> GetCurrentAsync(
        int tenantId,
        int ownerId,
        string targetId,
        CancellationToken cancellationToken = default);

    Task<ChangeSetTargetOperationResult> RollbackAsync(
        int tenantId,
        int ownerId,
        string targetId,
        string rollbackReference,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Extends a target handler with an explicit, gated promotion operation.
/// </summary>
public interface IChangeSetTargetPromoter
{
    ChangeSetTargetType TargetType { get; }

    Task<ChangeSetTargetOperationResult> PromoteAsync(
        int tenantId,
        int ownerId,
        string targetId,
        string proposedRevision,
        string changeSetId,
        CancellationToken cancellationToken = default);
}

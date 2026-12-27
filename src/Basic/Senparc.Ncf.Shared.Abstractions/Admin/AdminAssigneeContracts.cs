/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: AdminAssigneeContracts.cs
    File description: Cross-module administrator assignment contracts

    Created by: Senparc - 20261225

    Modified by: Senparc - 20261227
    Change description: v1.1.0-preview.4 Extend Senparc.Ncf.Shared.Abstractions capabilities and integration behavior.

----------------------------------------------------------------*/

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Ncf.Shared.Abstractions.Admin;

/// <summary>Describes an administrator that can receive an operational assignment.</summary>
public sealed record AdminAssigneeInfo(int Id, string DisplayName);

/// <summary>
/// Provides a module-neutral list of assignable administrator accounts.
/// Implementations must apply the host tenant and permission boundary.
/// </summary>
public interface IAdminAssigneeDirectory
{
    Task<IReadOnlyList<AdminAssigneeInfo>> GetAssignableAsync(
        CancellationToken cancellationToken = default);
}

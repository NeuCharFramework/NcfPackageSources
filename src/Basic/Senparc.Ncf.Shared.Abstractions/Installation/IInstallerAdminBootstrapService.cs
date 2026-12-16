/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: IInstallerAdminBootstrapService.cs
    File description: Installation-time administrator bootstrap contract.

    Created by: Copilot - 20261216

----------------------------------------------------------------*/

using System.Threading.Tasks;

namespace Senparc.Ncf.Shared.Abstractions.Installation;

/// <summary>
/// Provides the administrator operations required during first-time installation.
/// </summary>
public interface IInstallerAdminBootstrapService
{
    /// <summary>
    /// Determines whether an administrator account already exists.
    /// </summary>
    Task<bool> HasAdminAsync();

    /// <summary>
    /// Creates the initial administrator account.
    /// </summary>
    /// <param name="userName">The initial administrator user name.</param>
    Task<InstallerAdminInitializationResult> CreateInitialAdminAsync(string userName);
}

/// <summary>
/// Represents the initial administrator created by an installation provider.
/// </summary>
/// <param name="AdminUserId">The persisted administrator identifier.</param>
/// <param name="UserName">The persisted administrator user name.</param>
/// <param name="Password">The generated password.</param>
public sealed record InstallerAdminInitializationResult(
    int AdminUserId,
    string UserName,
    string Password);

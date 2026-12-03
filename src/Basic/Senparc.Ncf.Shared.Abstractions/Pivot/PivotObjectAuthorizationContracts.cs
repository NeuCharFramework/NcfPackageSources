/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: PivotObjectAuthorizationContracts.cs
    File description: Pluggable business-object authorization contracts for Pivot Functions

    Created by: Senparc - 20261202

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using System;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Ncf.Shared.Abstractions.Pivot;

/// <summary>
/// Carries server-derived identity and Function metadata for one Object-scoped
/// Pivot execution. The object identifier must come from a validated page
/// parameter and is never treated as authorization by itself.
/// </summary>
public sealed record PivotObjectAuthorizationRequest(
    int TenantId,
    int UserId,
    string ModuleUid,
    string FunctionKey,
    string ObjectId);

/// <summary>Contains the allow/deny result returned by an Object authorization provider.</summary>
public sealed record PivotObjectAuthorizationResult(
    bool Allowed,
    string Code,
    string Reason);

/// <summary>
/// Allows a domain module to authorize a business object for one Pivot
/// Function. No provider means Object scope remains denied.
/// </summary>
public interface IPivotObjectAuthorizationProvider
{
    /// <summary>Returns whether this provider owns the supplied Function.</summary>
    bool Supports(string moduleUid, string functionKey);

    /// <summary>
    /// Authorizes the object using server-derived tenant/user scope and the
    /// validated object identifier.
    /// </summary>
    Task<PivotObjectAuthorizationResult> AuthorizeAsync(
        PivotObjectAuthorizationRequest request,
        CancellationToken cancellationToken = default);
}

/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharPivotPageAccessService.cs
    File description: Published virtual page access policy evaluation

    Created by: Senparc - 20261229

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Authorization;
using Senparc.Ncf.Core.WorkContext.Provider;
using Senparc.Ncf.Shared.Abstractions.Pivot;
using Microsoft.AspNetCore.Http;
using System.Collections.Generic;
using System;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Areas.Admin.Domain.Services;

public sealed record NeuCharPivotPageAccessDecision(
    bool Allowed,
    string Code,
    string Reason);

/// <summary>
/// Evaluates the page-level role, permission, and administrator allow-list
/// before a published virtual page is rendered or invoked.
/// </summary>
public sealed class NeuCharPivotPageAccessService
{
    private readonly IAdminWorkContextProvider _workContextProvider;
    private readonly ICheckPermission _checkPermission;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public NeuCharPivotPageAccessService(
        IAdminWorkContextProvider workContextProvider,
        ICheckPermission checkPermission,
        IHttpContextAccessor httpContextAccessor)
    {
        _workContextProvider = workContextProvider;
        _checkPermission = checkPermission;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<NeuCharPivotPageAccessDecision> EvaluateAsync(
        PivotPageDefinition definition,
        int adminUserId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (definition == null)
        {
            return Deny("page-definition-missing", "The published page definition is missing.");
        }

        var context = _workContextProvider.GetAdminWorkContext();
        if (context == null || context.AdminUserId <= 0 || adminUserId <= 0)
        {
            return Deny("page-user-invalid", "A valid authenticated administrator is required.");
        }
        if (context.AdminUserId != adminUserId)
        {
            return Deny("page-user-mismatch", "The authenticated administrator context is invalid.");
        }

        var policy = definition.AccessPolicy ?? new PivotPageAccessPolicy();
        if (policy.IsUnrestricted)
        {
            return Allow();
        }
        if (policy.UserIds.Contains(adminUserId))
        {
            return Allow();
        }
        if (policy.RoleCodes.Count > 0
            && NeuCharPivotGlobalAccessService.RoleMatches(context, policy.RoleCodes))
        {
            return Allow();
        }
        if (policy.PermissionCodes.Count > 0
            && await _checkPermission.HasPermissionAsync(
                    policy.PermissionCodes.ToArray(),
                    adminUserId)
                .ConfigureAwait(false))
        {
            return Allow();
        }

        return Deny(
            "page-access-denied",
            "当前管理员不满足该页面配置的用户、角色或权限条件。");
    }

    /// <summary>
    /// Evaluates the same page policy for the authenticated non-admin API
    /// surface using server-issued role and permission claims.
    /// </summary>
    public Task<NeuCharPivotPageAccessDecision> EvaluateAuthenticatedAsync(
        PivotPageDefinition definition,
        int userId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var principal = _httpContextAccessor.HttpContext?.User;
        if (principal?.Identity?.IsAuthenticated != true || userId <= 0)
        {
            return Task.FromResult(Deny(
                "page-user-unauthenticated",
                "An authenticated user is required."));
        }

        var policy = definition?.AccessPolicy ?? new PivotPageAccessPolicy();
        if (policy.IsUnrestricted || policy.UserIds.Contains(userId))
        {
            return Task.FromResult(Allow());
        }

        var roles = ReadValues(principal, ClaimTypes.Role, "role", "roles");
        var permissions = ReadValues(principal, "permission", "permissions");
        if (policy.RoleCodes.Any(roles.Contains)
            || policy.PermissionCodes.Any(permissions.Contains))
        {
            return Task.FromResult(Allow());
        }

        return Task.FromResult(Deny(
            "page-access-denied",
            "The authenticated user does not satisfy the page access policy."));
    }

    private static NeuCharPivotPageAccessDecision Allow() =>
        new(true, "page-access-allowed", string.Empty);

    private static NeuCharPivotPageAccessDecision Deny(
        string code,
        string reason) =>
        new(false, code, reason);

    private static HashSet<string> ReadValues(
        ClaimsPrincipal principal,
        params string[] claimTypes)
    {
        var types = new HashSet<string>(
            claimTypes ?? Array.Empty<string>(),
            StringComparer.OrdinalIgnoreCase);
        return principal.Claims
            .Where(claim => types.Contains(claim.Type))
            .SelectMany(claim => (claim.Value ?? string.Empty)
                .Split(new[] { ',', ';', ' ', '\t', '\r', '\n' },
                    StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }
}

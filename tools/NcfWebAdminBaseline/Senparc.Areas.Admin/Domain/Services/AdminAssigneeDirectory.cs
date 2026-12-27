/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: AdminAssigneeDirectory.cs
    File description: Exposes tenant-scoped administrator assignees to modules

    Created by: Senparc - 20261225

    Modified by: Senparc - 20261227
    Change description: v1.2.1-preview.9 Expand administration workflows and shared admin capabilities.

----------------------------------------------------------------*/

using Senparc.Areas.Admin.Domain.Models;
using Senparc.Ncf.Shared.Abstractions.Admin;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Areas.Admin.Domain.Services;

/// <summary>Resolves the current tenant's assignable administrator accounts.</summary>
public sealed class AdminAssigneeDirectory : IAdminAssigneeDirectory
{
    private readonly AdminUserInfoService _users;

    public AdminAssigneeDirectory(AdminUserInfoService users)
    {
        _users = users;
    }

    public async Task<IReadOnlyList<AdminAssigneeInfo>> GetAssignableAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var users = await _users.GetFullListAsync(
                _ => true,
                user => user.UserName,
                Senparc.Ncf.Core.Enums.OrderingType.Ascending)
            .ConfigureAwait(false);
        return users
            .Where(user => user.Id > 0 && !string.IsNullOrWhiteSpace(user.UserName))
            .Select(user => new AdminAssigneeInfo(
                user.Id,
                string.IsNullOrWhiteSpace(user.RealName)
                    ? user.UserName
                    : $"{user.RealName} ({user.UserName})"))
            .ToArray();
    }
}

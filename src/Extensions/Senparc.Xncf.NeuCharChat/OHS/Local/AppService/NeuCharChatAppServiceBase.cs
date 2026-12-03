/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharChatAppServiceBase.cs
    File description: Senparc.Xncf.NeuCharChat.OHS.Local.AppService related implementation

    Created by: Senparc - 20261128

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 enhance workspace runtime capabilities in NeuCharChat

    Modified by: Senparc - 20261203
    Change description: v1.0.1-preview.3 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.2-preview.4 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Senparc.Ncf.Core.AppServices;
using Senparc.Ncf.Service;
using Senparc.Ncf.Core.WorkContext.Provider;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;

namespace Senparc.Xncf.NeuCharChat.OHS.Local.AppService;

public abstract class NeuCharChatAppServiceBase : AppServiceBase
{
    protected NeuCharChatAppServiceBase(IServiceProvider serviceProvider) : base(serviceProvider)
    {
    }

    public int GetCurrentAdminUserInfoId(HttpContext httpContext = null)
    {
        var accessor = ServiceProvider.GetService<IHttpContextAccessor>();
        var claims = httpContext?.User?.Claims ?? accessor?.HttpContext?.User?.Claims ?? Enumerable.Empty<Claim>();
        return int.TryParse(claims.FirstOrDefault(claim => claim.Type == ClaimTypes.NameIdentifier)?.Value, out var id)
            ? id
            : -1;
    }

    public List<string> GetCurrentAdminRoleCodes(HttpContext httpContext = null)
    {
        var accessor = ServiceProvider.GetService<IHttpContextAccessor>();
        var claims = httpContext?.User?.Claims ?? accessor?.HttpContext?.User?.Claims ?? Enumerable.Empty<Claim>();
        return claims
            .Where(claim => claim.Type == ClaimTypes.Role)
            .SelectMany(claim => claim.Value?.Split(',', StringSplitOptions.RemoveEmptyEntries) ?? Array.Empty<string>())
            .Select(role => role.Trim())
            .Where(role => role.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public bool IsCurrentAdminSuperAdmin(HttpContext httpContext = null)
    {
        return GetCurrentAdminRoleCodes(httpContext)
            .Any(role => string.Equals(
                role,
                Senparc.Ncf.Service.Config.SYSROLE_ADMINISTRATOR_ROLE_CODE,
                StringComparison.OrdinalIgnoreCase));
    }
}

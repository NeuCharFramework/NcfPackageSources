/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: SecuritySelfCheckAppService.cs
    File description: Senparc.Xncf.SystemManager.OHS.Local.AppService related implementation

    Created by: Senparc - 20261203

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.CO2NET;
using Senparc.CO2NET.WebApi;
using Senparc.Ncf.Core.AppServices;
using Senparc.Ncf.Core.Authorization;
using Senparc.Ncf.XncfBase.FunctionRenders;
using Senparc.Xncf.AreaBase.Admin.Filters;
using Senparc.Xncf.SystemManager.Domain.Services;
using System;
using System.Threading.Tasks;

namespace Senparc.Xncf.SystemManager.OHS.Local.AppService;

[ApiAuthorize(NcfAuthorizationPolicyNames.AdminOnly)]
public sealed class SecuritySelfCheckAppService : AppServiceBase
{
    private readonly SecuritySelfCheckService _security;

    public SecuritySelfCheckAppService(
        IServiceProvider serviceProvider,
        SecuritySelfCheckService security)
        : base(serviceProvider)
    {
        _security = security;
    }

    [HttpGet]
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Get)]
    [FunctionRender(
        typeof(SystemManagerResource),
        "Function.SystemManager.SecuritySelfCheck.Name",
        "Function.SystemManager.SecuritySelfCheck.Description",
        typeof(Register),
        AllowAiInvocation = false)]
    public async Task<AppResponseBase<SecuritySelfCheckReport>> Run()
    {
        return await this.GetResponseAsync<SecuritySelfCheckReport>((_, _) =>
            Task.FromResult(_security.Run()));
    }
}

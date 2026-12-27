/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: Pages.cshtml.cs
    File description: Global NeuCharPivot virtual page catalog

    Created by: Senparc - 20261225

    Modified by: Senparc - 20261227
    Change description: v1.2.1-preview.9 Expand administration workflows and shared admin capabilities.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Areas.Admin.Domain.Services;
using Senparc.Ncf.AreaBase.Admin.Filters;
using Senparc.Ncf.Core.WorkContext.Provider;
using System;
using System.Threading.Tasks;

namespace Senparc.Areas.Admin.Areas.Admin.Pages.NeuCharPivot;

[IgnoreAuth]
[AdminAuthorize(BackendJwtAuthorizeAttribute.SuperAdminPolicyName)]
public sealed class PagesModel(
    IServiceProvider serviceProvider,
    NeuCharPivotVirtualPageService virtualPageService,
    IAdminWorkContextProvider adminWorkContextProvider) : BaseAdminPageModel(serviceProvider)
{
    private readonly NeuCharPivotVirtualPageService _virtualPageService = virtualPageService;
    private readonly IAdminWorkContextProvider _adminWorkContextProvider = adminWorkContextProvider;

    public IActionResult OnGet() => Page();

    public async Task<IActionResult> OnGetListAsync()
    {
        var adminUserId = _adminWorkContextProvider.GetAdminWorkContext()?.AdminUserId ?? 0;
        if (adminUserId <= 0)
        {
            return Unauthorized();
        }

        var pages = await _virtualPageService.GetCatalogAsync(
                adminUserId,
                cancellationToken: HttpContext.RequestAborted)
            .ConfigureAwait(false);
        return Ok(pages);
    }
}

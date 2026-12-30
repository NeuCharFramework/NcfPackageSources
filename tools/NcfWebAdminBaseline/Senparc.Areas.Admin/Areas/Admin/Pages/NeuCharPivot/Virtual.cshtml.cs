/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: Virtual.cshtml.cs
    File description: NeuCharPivot virtual page runtime

    Created by: Senparc - 20261224

    Modified by: Senparc - 20261227
    Change description: v1.2.1-preview.9 Expand administration workflows and shared admin capabilities.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Areas.Admin.Domain.Services;
using Senparc.Ncf.AreaBase.Admin.Filters;
using Senparc.Ncf.Core.Authorization;
using Senparc.Ncf.Core.MultiTenant;
using Senparc.Ncf.Core.WorkContext.Provider;
using Senparc.Ncf.Shared.Abstractions.Pivot;
using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Areas.Admin.Areas.Admin.Pages.NeuCharPivot;

[IgnoreAuth]
[AdminAuthorize(NcfAuthorizationPolicyNames.AdminOnly)]
public sealed class VirtualModel(
    IServiceProvider serviceProvider,
    NeuCharPivotVirtualPageService virtualPageService,
    NeuCharPivotPageService pageService,
    NeuCharPivotPageAccessService pageAccessService,
    NeuCharPivotVirtualPageRuntimeService runtimeService,
    RequestTenantInfo tenantInfo,
    IAdminWorkContextProvider adminWorkContextProvider) : BaseAdminPageModel(serviceProvider)
{
    private readonly NeuCharPivotVirtualPageService _virtualPageService = virtualPageService;
    private readonly NeuCharPivotPageService _pageService = pageService;
    private readonly NeuCharPivotPageAccessService _pageAccessService = pageAccessService;
    private readonly NeuCharPivotVirtualPageRuntimeService _runtimeService = runtimeService;
    private readonly RequestTenantInfo _tenantInfo = tenantInfo;
    private readonly IAdminWorkContextProvider _adminWorkContextProvider = adminWorkContextProvider;

    public string ModuleUid { get; private set; }
    public string PageKey { get; private set; }
    public string Title { get; private set; }
    public bool HasPublishedRevision { get; private set; }

    public async Task<IActionResult> OnGetAsync(
        [FromQuery] string moduleUid,
        [FromQuery] string pageKey)
    {
        var registration = _virtualPageService.GetRegistration(moduleUid, pageKey);
        if (registration == null)
        {
            return NotFound();
        }

        ModuleUid = moduleUid.Trim();
        PageKey = registration.GetQualifiedPageKey(ModuleUid);
        Title = registration.Title;
        var published = await _pageService.GetPublishedAsync(
                PageKey,
                HttpContext.RequestAborted)
            .ConfigureAwait(false);
        HasPublishedRevision = published.Page != null && published.Revision != null;
        if (published.Revision != null)
        {
            var parsed = PivotPageDefinitionJsonCodec.Parse(
                published.Revision.DefinitionJson,
                _tenantInfo?.Id ?? 0,
                published.Page.AdminUserId);
            var access = await _pageAccessService.EvaluateAsync(
                    parsed.Definition,
                    _adminWorkContextProvider.GetAdminWorkContext()?.AdminUserId ?? 0,
                    HttpContext.RequestAborted)
                .ConfigureAwait(false);
            if (!parsed.IsValid || !access.Allowed)
            {
                return Forbid();
            }

            Title = parsed.Definition?.Title ?? Title;
        }

        return Page();
    }

    public async Task<IActionResult> OnGetDefinitionAsync(
        [FromQuery] string moduleUid,
        [FromQuery] string pageKey)
    {
        var registration = _virtualPageService.GetRegistration(moduleUid, pageKey);
        if (registration == null)
        {
            return NotFound();
        }

        var qualifiedPageKey = registration.GetQualifiedPageKey(moduleUid);
        var published = await _pageService.GetPublishedAsync(
                qualifiedPageKey,
                HttpContext.RequestAborted)
            .ConfigureAwait(false);
        if (published.Revision == null)
        {
            return Ok(new
            {
                pageKey = qualifiedPageKey,
                title = registration.Title,
                published = false,
                definitionJson = string.Empty
            });
        }

        var parsed = PivotPageDefinitionJsonCodec.Parse(
            published.Revision.DefinitionJson,
            _tenantInfo?.Id ?? 0,
            published.Page.AdminUserId);
        var validation = parsed.IsValid
            ? PivotPageDefinitionValidator.ValidatePublishedRuntime(
                parsed.Definition,
                _tenantInfo?.Id ?? 0)
            : new PivotPageValidationResult(parsed.Errors);
        if (!validation.IsValid)
        {
            return BadRequest(new
            {
                success = false,
                errorMessage = "The published virtual page definition is invalid."
            });
        }
        var access = await _pageAccessService.EvaluateAsync(
                parsed.Definition,
                _adminWorkContextProvider.GetAdminWorkContext()?.AdminUserId ?? 0,
                HttpContext.RequestAborted)
            .ConfigureAwait(false);
        if (!access.Allowed)
        {
            return Forbid();
        }

        return Ok(new
        {
            pageKey = qualifiedPageKey,
            title = registration.Title,
            published = true,
            definitionJson = published.Revision.DefinitionJson
        });
    }

    public async Task<IActionResult> OnPostExecuteAsync(
        [FromQuery] string moduleUid,
        [FromQuery] string pageKey,
        [FromBody] VirtualFunctionRequest request)
    {
        var adminUserId = _adminWorkContextProvider.GetAdminWorkContext()?.AdminUserId ?? 0;
        if (adminUserId <= 0 || request == null || string.IsNullOrWhiteSpace(request.NodeId))
        {
            return BadRequest(new
            {
                success = false,
                code = "request-invalid",
                errorMessage = "The virtual page Function request is invalid."
            });
        }

        var result = await _runtimeService.ExecuteAsync(
                moduleUid,
                pageKey,
                request.NodeId,
                adminUserId,
                request.Parameters.ValueKind == JsonValueKind.Undefined
                    ? JsonSerializer.SerializeToElement(new { })
                    : request.Parameters,
                HttpContext.RequestAborted)
            .ConfigureAwait(false);
        return Ok(result);
    }

    public sealed class VirtualFunctionRequest
    {
        public string NodeId { get; set; }
        public JsonElement Parameters { get; set; }
    }
}

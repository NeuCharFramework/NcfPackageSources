/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: Pages.cshtml.cs
    File description: Global NeuCharPivot virtual page catalog

    Created by: Senparc - 20261225

    Modified by: Senparc - 20261227
    Change description: v1.2.1-preview.9 Expand administration workflows and shared admin capabilities.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Senparc.Areas.Admin.Domain.Services;
using Senparc.Ncf.Core.MultiTenant;
using Senparc.Ncf.Core.WorkContext.Provider;
using Senparc.Ncf.AreaBase.Admin.Filters;
using Senparc.Ncf.Shared.Abstractions.Looping;
using Senparc.Ncf.Shared.Abstractions.Pivot;
using Senparc.Ncf.Shared.Abstractions.Security;
using Senparc.Ncf.XncfBase;
using Senparc.Xncf.SystemManager.Domain.Services;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Areas.Admin.Areas.Admin.Pages.NeuCharPivot;

[IgnoreAuth]
[AdminAuthorize(BackendJwtAuthorizeAttribute.SuperAdminPolicyName)]
public sealed class PagesModel(
    IServiceProvider serviceProvider,
    NeuCharPivotVirtualPageService virtualPageService,
    NeuCharPivotPageService pageService,
    NeuCharPivotGlobalFunctionService functionService,
    LoopingChangeSetService changeSetService,
    LoopingChangeSetEvidenceService evidenceService,
    RequestTenantInfo tenantInfo,
    IAdminWorkContextProvider adminWorkContextProvider) : BaseAdminPageModel(serviceProvider)
{
    private readonly NeuCharPivotVirtualPageService _virtualPageService = virtualPageService;
    private readonly NeuCharPivotPageService _pageService = pageService;
    private readonly NeuCharPivotGlobalFunctionService _functionService = functionService;
    private readonly LoopingChangeSetService _changeSetService = changeSetService;
    private readonly LoopingChangeSetEvidenceService _evidenceService = evidenceService;
    private readonly RequestTenantInfo _tenantInfo = tenantInfo;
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
        var modules = XncfRegisterManager.RegisterList
            .Where(register => !string.IsNullOrWhiteSpace(register.Uid))
            .Select(register => new
            {
                uid = register.Uid,
                menuName = register.MenuName
            })
            .OrderBy(register => register.menuName)
            .ToArray();
        return Ok(new { pages, modules });
    }

    public async Task<IActionResult> OnPostCreateAsync(
        [FromBody] CreateVirtualPageRequest request)
    {
        var adminUserId = _adminWorkContextProvider.GetAdminWorkContext()?.AdminUserId ?? 0;
        if (adminUserId <= 0)
        {
            return Unauthorized();
        }
        if (request == null ||
            string.IsNullOrWhiteSpace(request.ModuleUid) ||
            string.IsNullOrWhiteSpace(request.PageKey) ||
            string.IsNullOrWhiteSpace(request.Title))
        {
            return BadRequest(new { success = false, errorMessage = "模块、页面标识和页面名称不能为空。" });
        }
        if (!IsValidLocalPageKey(request.PageKey) || request.Title.Trim().Length > 200)
        {
            return BadRequest(new { success = false, errorMessage = "页面标识或页面名称无效。" });
        }

        var register = XncfRegisterManager.RegisterList.FirstOrDefault(
            item => string.Equals(
                item.Uid,
                request.ModuleUid.Trim(),
                StringComparison.OrdinalIgnoreCase));
        if (register == null)
        {
            return NotFound(new { success = false, errorMessage = "XNCF 模块未加载。" });
        }

        var registration = new PivotPageRegistration(
            request.PageKey.Trim(),
            request.Title.Trim(),
            string.IsNullOrWhiteSpace(request.Icon) ? "fa fa-file-o" : request.Icon.Trim());
        var qualifiedPageKey = registration.GetQualifiedPageKey(register.Uid);
        var existing = await _pageService.GetOwnedByPageKeyAsync(
                qualifiedPageKey,
                adminUserId)
            .ConfigureAwait(false);
        if (existing != null)
        {
            return StatusCode(
                StatusCodes.Status409Conflict,
                new { success = false, errorMessage = "该模块下已经存在相同页面标识。" });
        }

        var definitionJson = NeuCharPivotVirtualPageService.CreateDefinitionJson(
            registration,
            register.Uid,
            qualifiedPageKey,
            _tenantInfo?.Id ?? 0,
            adminUserId);
        var parsed = PivotPageDefinitionJsonCodec.Parse(
            definitionJson,
            _tenantInfo?.Id ?? 0,
            adminUserId);
        var allowedFunctions = await _functionService
            .GetAllowedPageFunctionKeysAsync(HttpContext.RequestAborted)
            .ConfigureAwait(false);
        var validation = PivotPageDefinitionValidator.Validate(
            parsed.Definition,
            _tenantInfo?.Id ?? 0,
            adminUserId,
            allowedFunctions);
        if (!parsed.IsValid || !validation.IsValid)
        {
            var errors = parsed.Errors.Concat(validation.Errors)
                .Select(error => error.Message)
                .Distinct()
                .ToArray();
            return BadRequest(new
            {
                success = false,
                errorMessage = string.Join(" ", errors)
            });
        }

        var changeSet = await _changeSetService.CreateDraftAsync(
                ChangeSetDescriptor.CreateDraft(
                    _tenantInfo?.Id ?? 0,
                    adminUserId,
                    adminUserId.ToString(),
                    ChangeSetTargetType.PivotPage,
                    qualifiedPageKey,
                    "Create an XNCF virtual page from the global NeuCharPivot catalog.",
                    CapabilityRiskClass.R2,
                    filesOrObjects: new[] { qualifiedPageKey, "revision:1" },
                    baseRevision: "0",
                    proposedRevision: "1",
                    validationPlan: "PivotPageDefinitionValidator and Function capability resolver"))
            .ConfigureAwait(false);
        var page = await _pageService.CreateAsync(
                qualifiedPageKey,
                registration.Title,
                adminUserId)
            .ConfigureAwait(false);
        var revision = await _pageService.CreateDraftRevisionAsync(
                page.Id,
                definitionJson,
                PivotPageDefinition.CurrentSchemaVersion,
                adminUserId,
                Guid.Parse(changeSet.ChangeSetId),
                HttpContext.RequestAborted)
            .ConfigureAwait(false);
        await _evidenceService.AddAsync(
                changeSet.ChangeSetId,
                "validation",
                "passed",
                "Global NeuCharPivot virtual page creation validation passed.",
                fingerprint: null,
                actorId: adminUserId.ToString(),
                testName: "GlobalVirtualPageCreation",
                workspaceRevision: revision.Revision.ToString())
            .ConfigureAwait(false);

        return Ok(new
        {
            success = true,
            data = new
            {
                pageId = page.Id,
                revision = revision.Revision,
                editorUrl = NeuCharPivotVirtualPageService.BuildEditorUrl(
                    register.Uid,
                    qualifiedPageKey)
            }
        });
    }

    private static bool IsValidLocalPageKey(string value)
    {
        var normalized = value.Trim();
        return normalized.Length <= 60 &&
               normalized.All(character =>
                   char.IsLetterOrDigit(character) ||
                   character is '-' or '_' or '.');
    }

    public sealed class CreateVirtualPageRequest
    {
        public string ModuleUid { get; set; }
        public string PageKey { get; set; }
        public string Title { get; set; }
        public string Icon { get; set; }
    }
}

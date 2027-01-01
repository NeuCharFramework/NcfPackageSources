/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Editor.cshtml.cs
    File description: NeuCharPivot virtual page visual editor

    Created by: Senparc - 20261224

    Modified by: Senparc - 20261227
    Change description: v1.2.1-preview.9 Expand administration workflows and shared admin capabilities.

    Modified by: Senparc - 20261231
    Change description: v1.2.1-preview.14 Bind editor operations to the loaded virtual page revision.

    Modified by: Senparc - 20270102
    Change description: v1.2.1-preview.47 Improve Admin tab reordering and split-pane resizing.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Senparc.Areas.Admin;
using Senparc.Areas.Admin.Domain.Models.DatabaseModel;
using Senparc.Areas.Admin.Domain.Services;
using Senparc.Areas.Admin.OHS.Local.AppService;
using Senparc.Ncf.AreaBase.Admin.Filters;
using Senparc.Ncf.Core.Authorization;
using Senparc.Ncf.Core.MultiTenant;
using Senparc.Ncf.Core.WorkContext.Provider;
using Senparc.Ncf.Shared.Abstractions.Looping;
using Senparc.Ncf.Shared.Abstractions.Pivot;
using Senparc.Ncf.Shared.Abstractions.Security;
using System;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Senparc.Xncf.SystemManager.Domain.DatabaseModel;
using Senparc.Xncf.SystemManager.Domain.Services;

namespace Senparc.Areas.Admin.Areas.Admin.Pages.NeuCharPivot;

[IgnoreAuth]
[AdminAuthorize(NcfAuthorizationPolicyNames.AdminOnly)]
public sealed class EditorModel(
    IServiceProvider serviceProvider,
    NeuCharPivotVirtualPageService virtualPageService,
    NeuCharPivotPageService pageService,
    NeuCharPivotGlobalFunctionService functionService,
    IAdminWorkContextProvider adminWorkContextProvider,
    RequestTenantInfo tenantInfo,
    LoopingChangeSetService changeSetService,
    LoopingChangeSetEvidenceService evidenceService,
    IStringLocalizer<AdminResource> localizer) : BaseAdminPageModel(serviceProvider)
{
    private readonly NeuCharPivotVirtualPageService _virtualPageService = virtualPageService;
    private readonly NeuCharPivotPageService _pageService = pageService;
    private readonly NeuCharPivotGlobalFunctionService _functionService = functionService;
    private readonly IAdminWorkContextProvider _adminWorkContextProvider = adminWorkContextProvider;
    private readonly RequestTenantInfo _tenantInfo = tenantInfo;
    private readonly LoopingChangeSetService _changeSetService = changeSetService;
    private readonly LoopingChangeSetEvidenceService _evidenceService = evidenceService;
    private readonly IStringLocalizer<AdminResource> _localizer = localizer;

    public string ModuleUid { get; private set; }
    public string PageKey { get; private set; }
    public string Title { get; private set; }

    public IActionResult OnGet(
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
        return Page();
    }

    public async Task<IActionResult> OnGetDefinitionAsync(
        [FromQuery] string moduleUid,
        [FromQuery] string pageKey)
    {
        var adminUserId = GetAdminUserId();
        if (adminUserId <= 0)
        {
            return Unauthorized();
        }

        var registration = _virtualPageService.GetRegistration(moduleUid, pageKey);
        if (registration == null)
        {
            return NotFound();
        }

        var (page, revision, changeSet) = await GetChangeSetAsync(moduleUid, pageKey, 0)
            .ConfigureAwait(false);
        if (page?.CurrentRevision > 0 && revision == null)
        {
            return NotFound(new { success = false, errorMessage = _localizer["Admin.PivotPage.NotFound"].Value });
        }
        return Ok(new
        {
            definitionJson = revision?.DefinitionJson ?? NeuCharPivotVirtualPageService.CreateDefinitionJson(
                registration, moduleUid, registration.GetQualifiedPageKey(moduleUid), _tenantInfo?.Id ?? 0, adminUserId),
            revision = revision?.Revision ?? 0,
            status = changeSet?.Status.ToString(),
            changeSetId = revision?.ChangeSetId,
            moduleUid = moduleUid.Trim(),
            pageKey = registration.GetQualifiedPageKey(moduleUid),
            title = page?.Name ?? registration.Title
        });
    }

    public async Task<IActionResult> OnGetFunctionsAsync()
    {
        var catalog = await _functionService.GetAllowedPageFunctionsAsync(HttpContext.RequestAborted)
            .ConfigureAwait(false);
        return Ok(catalog
            .Select(item => new
            {
                item.ModuleUid,
                item.ModuleName,
                item.FunctionKey,
                item.Name,
                item.Description,
                item.Parameters,
                item.PivotPageScope,
                available = item.ModuleAvailable,
                catalogError = item.CatalogError
            }));
    }

    public async Task<IActionResult> OnPostSaveAsync(
        [FromQuery] string moduleUid,
        [FromBody] VirtualPageSaveRequest request)
    {
        var adminUserId = GetAdminUserId();
        if (adminUserId <= 0)
        {
            return Unauthorized();
        }
        if (request == null ||
            string.IsNullOrWhiteSpace(request.DefinitionJson) ||
            request.DefinitionJson.Length > 1_000_000)
        {
            return BadRequest(new { success = false, errorMessage = "页面定义不能为空且不能超过 1000000 个字符。" });
        }

        var registration = _virtualPageService.GetRegistration(moduleUid, request.PageKey);
        if (registration == null)
        {
            return NotFound(new { success = false, errorMessage = "虚拟页面注册不存在。" });
        }

        var tenantId = _tenantInfo?.Id ?? 0;
        var qualifiedPageKey = registration.GetQualifiedPageKey(moduleUid);
        var parsed = PivotPageDefinitionJsonCodec.Parse(
            request.DefinitionJson,
            tenantId,
            adminUserId);
        if (!parsed.IsValid ||
            !string.Equals(parsed.Definition?.PageKey, qualifiedPageKey, StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new
            {
                success = false,
                errorMessage = string.Join(
                    " ",
                    parsed.Errors.Select(item => item.Message)
                        .Append("页面标识必须匹配模块注册。"))
            });
        }

        var allowedFunctions = await _functionService
            .GetAllowedPageFunctionKeysAsync(HttpContext.RequestAborted)
            .ConfigureAwait(false);
        var validation = PivotPageDefinitionValidator.Validate(
            parsed.Definition,
            tenantId,
            adminUserId,
            allowedFunctions);
        if (!validation.IsValid)
        {
            return BadRequest(new
            {
                success = false,
                errorMessage = string.Join(" ", validation.Errors.Select(item => item.Message))
            });
        }

        var page = await _pageService.GetOwnedByPageKeyAsync(
                qualifiedPageKey,
                adminUserId)
            .ConfigureAwait(false);
        if (request.ExpectedRevision.HasValue && request.ExpectedRevision != (page?.CurrentRevision ?? 0))
        {
            return RevisionConflict();
        }
        // ChangeSet concurrency is based on the currently published revision,
        // while CurrentRevision may already include unpublished drafts created
        // by the global page catalog.
        var currentRevision = await GetPublishedRevisionNumberAsync(page)
            .ConfigureAwait(false);
        var nextRevision = (page?.CurrentRevision ?? 0) + 1;
        var changeSet = await _changeSetService.CreateDraftAsync(
                ChangeSetDescriptor.CreateDraft(
                    tenantId,
                    adminUserId,
                    adminUserId.ToString(),
                    ChangeSetTargetType.PivotPage,
                    qualifiedPageKey,
                    "Create a validated XNCF virtual page draft.",
                    CapabilityRiskClass.R2,
                    filesOrObjects: new[]
                    {
                        qualifiedPageKey,
                        $"revision:{nextRevision}"
                    },
                    baseRevision: currentRevision.ToString(),
                    proposedRevision: nextRevision.ToString(),
                    validationPlan: "PivotPageDefinitionValidator and Function capability resolver"))
            .ConfigureAwait(false);

        page ??= await _pageService.CreateAsync(
                qualifiedPageKey,
                parsed.Definition.Title,
                adminUserId)
            .ConfigureAwait(false);
        var revision = await _pageService.CreateDraftRevisionAsync(
                page.Id,
                request.DefinitionJson,
                parsed.Definition.SchemaVersion,
                adminUserId,
                Guid.Parse(changeSet.ChangeSetId),
                HttpContext.RequestAborted)
            .ConfigureAwait(false);

        await _evidenceService.AddAsync(
                changeSet.ChangeSetId,
                "validation",
                "passed",
                "XNCF virtual page visual editor validation passed.",
                fingerprint: null,
                actorId: adminUserId.ToString(),
                testName: "PivotVirtualPageDraftValidation",
                workspaceRevision: revision.Revision.ToString())
            .ConfigureAwait(false);

        return Ok(new
        {
            success = true,
            data = new
            {
                pageId = page.Id,
                revisionId = revision.Id,
                revision = revision.Revision,
                status = changeSet.Status.ToString(),
                changeSetId = changeSet.ChangeSetId
            }
        });
    }

    public async Task<IActionResult> OnPostSubmitAsync(
        [FromQuery] string moduleUid,
        [FromQuery] string pageKey,
        [FromQuery] int revision = 0)
    {
        var (page, pageRevision, changeSet) = await GetChangeSetAsync(
                moduleUid,
                pageKey,
                revision)
            .ConfigureAwait(false);
        if (page == null || pageRevision?.ChangeSetId is not Guid changeSetId ||
            changeSet == null)
        {
            return NotFound(new { success = false, errorMessage = "草稿不存在。" });
        }
        if (pageRevision.Revision != page.CurrentRevision) return RevisionConflict();
        if (changeSet.Status == ChangeSetStatus.AwaitingApproval)
        {
            return Ok(new
            {
                success = true,
                status = changeSet.Status.ToString(),
                changeSetId,
                message = _localizer["Admin.PivotPage.SubmitAlreadyAwaitingApproval"].Value
            });
        }
        if (changeSet.Status != ChangeSetStatus.Draft &&
            changeSet.Status != ChangeSetStatus.Planned)
        {
            return BadRequest(new
            {
                success = false,
                status = changeSet.Status.ToString(),
                errorMessage = GetSubmitStateMessage(changeSet.Status)
            });
        }
        if (changeSet.Status == ChangeSetStatus.Draft)
        {
            await _changeSetService.TransitionAsync(changeSet, ChangeSetStatus.Planned)
                .ConfigureAwait(false);
        }
        if (changeSet.Status == ChangeSetStatus.Planned)
        {
            await _changeSetService.TransitionAsync(changeSet, ChangeSetStatus.AwaitingApproval)
                .ConfigureAwait(false);
        }
        await _evidenceService.AddAsync(
                changeSet.ChangeSetId,
                "submission",
                "passed",
                "The XNCF virtual page draft was submitted for independent review.",
                fingerprint: null,
                actorId: GetAdminUserId().ToString(),
                testName: "PivotVirtualPageSubmittedForReview",
                workspaceRevision: pageRevision.Revision.ToString())
            .ConfigureAwait(false);
        return Ok(new
        {
            success = true,
            status = changeSet.Status.ToString(),
            changeSetId,
            message = _localizer["Admin.PivotPage.SubmittedForReviewGuidance"].Value
        });
    }

    public async Task<IActionResult> OnPostPublishAsync(
        [FromQuery] string moduleUid,
        [FromQuery] string pageKey,
        [FromQuery] int revision = 0)
    {
        var (page, pageRevision, changeSet) = await GetChangeSetAsync(
                moduleUid,
                pageKey,
                revision)
            .ConfigureAwait(false);
        if (page == null || pageRevision?.ChangeSetId is not Guid changeSetId ||
            changeSet == null)
        {
            return NotFound(new { success = false, errorMessage = "草稿不存在。" });
        }
        if (pageRevision.Revision != page.CurrentRevision) return RevisionConflict();
        if (changeSet.Status != ChangeSetStatus.Approved)
        {
            return BadRequest(new { success = false, errorMessage = "必须先经过独立审批才能发布。" });
        }

        await _changeSetService.TransitionAsync(changeSet, ChangeSetStatus.Applying)
            .ConfigureAwait(false);
        await _changeSetService.TransitionAsync(changeSet, ChangeSetStatus.Validating)
            .ConfigureAwait(false);
        await _changeSetService.TransitionAsync(changeSet, ChangeSetStatus.ReadyToPromote)
            .ConfigureAwait(false);
        await _changeSetService.PromoteAsync(changeSet).ConfigureAwait(false);
        await _evidenceService.AddAsync(
                changeSet.ChangeSetId,
                "promotion",
                "passed",
                "The XNCF virtual page was promoted after independent approval.",
                fingerprint: null,
                actorId: GetAdminUserId().ToString(),
                testName: "PivotVirtualPagePromotion",
                workspaceRevision: pageRevision.Revision.ToString())
            .ConfigureAwait(false);

        return Ok(new { success = true, status = changeSet.Status.ToString(), changeSetId });
    }

    private async Task<(NeuCharPivotPage Page, NeuCharPivotPageRevision Revision, LoopingChangeSet ChangeSet)>
        GetChangeSetAsync(string moduleUid, string pageKey, int revision)
    {
        var adminUserId = GetAdminUserId();
        var registration = _virtualPageService.GetRegistration(moduleUid, pageKey);
        if (adminUserId <= 0 || registration == null)
        {
            return (null, null, null);
        }

        var qualifiedPageKey = registration.GetQualifiedPageKey(moduleUid);
        var page = await _pageService.GetOwnedByPageKeyAsync(
                qualifiedPageKey,
                adminUserId)
            .ConfigureAwait(false);
        var requestedRevision = revision > 0 ? revision : page?.CurrentRevision ?? 0;
        var pageRevision = page == null
            ? null
            : await _pageService.GetOwnedRevisionAsync(
                    page.Id,
                    requestedRevision,
                    adminUserId,
                    HttpContext.RequestAborted)
                .ConfigureAwait(false);
        var changeSet = pageRevision?.ChangeSetId is Guid changeSetId
            ? await _changeSetService.GetOwnedAsync(changeSetId, adminUserId)
                .ConfigureAwait(false)
            : null;
        return (page, pageRevision, changeSet);
    }

    private IActionResult RevisionConflict() =>
        StatusCode(409, new { success = false, errorMessage = _localizer["Admin.PivotPage.Stale"].Value });

    private int GetAdminUserId() =>
        _adminWorkContextProvider.GetAdminWorkContext()?.AdminUserId ?? 0;

    private async Task<int> GetPublishedRevisionNumberAsync(
        NeuCharPivotPage page)
    {
        if (page?.PublishedRevisionId is not int publishedRevisionId)
        {
            return 0;
        }

        var published = await _pageService.GetOwnedRevisionByIdAsync(
                page.Id,
                publishedRevisionId,
                GetAdminUserId(),
                HttpContext.RequestAborted)
            .ConfigureAwait(false);
        return published?.Revision ?? 0;
    }

    private string GetSubmitStateMessage(ChangeSetStatus status) =>
        status switch
        {
            ChangeSetStatus.Approved =>
                _localizer["Admin.PivotPage.SubmitApprovedGuidance"].Value,
            ChangeSetStatus.Promoted =>
                _localizer["Admin.PivotPage.SubmitPromotedGuidance"].Value,
            ChangeSetStatus.Rejected =>
                _localizer["Admin.PivotPage.SubmitRejectedGuidance"].Value,
            ChangeSetStatus.Cancelled or ChangeSetStatus.Expired =>
                _localizer["Admin.PivotPage.SubmitResetGuidance"].Value,
            _ => string.Format(
                _localizer["Admin.PivotPage.SubmitStateInvalidDetailed"].Value,
                status)
        };

    public sealed class VirtualPageSaveRequest
    {
        public string PageKey { get; set; }
        public string DefinitionJson { get; set; }
        public int? ExpectedRevision { get; set; }
    }
}

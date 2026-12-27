/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: Review.cshtml.cs
    File description: Senparc.Areas.Admin.Areas.Admin.Pages.Looping related implementation

    Created by: Senparc - 20261203

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261217
    Change description: Fix ChangeSet review page model compatibility with the admin layout.

    Modified by: Senparc - 20261217
    Change description: Allow authenticated administrators to open the reviewer without a menu permission record.

    Modified by: Senparc - 20261217
    Change description: Bind reviewer approval requests from the JSON request body.

    Modified by: Senparc - 20261218
    Change description: Promote safe Agent and Workflow changes after approval.

    Modified by: Senparc - 20261218
    Change description: v1.2.1-preview.9 Promote approved Agent and Workflow changes and expose stable selector metadata.

    Modified by: Senparc - 20261227
    Change description: v1.2.1-preview.9 Expand administration workflows and shared admin capabilities.

----------------------------------------------------------------*/

using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Senparc.Areas.Admin;
using Senparc.Ncf.AreaBase.Admin.Filters;
using Senparc.Ncf.Core.Authorization;
using Senparc.Xncf.AreaBase.Admin.Filters;
using Senparc.Xncf.SystemManager.OHS.Local.AppService;
using Senparc.Ncf.Shared.Abstractions.Looping;

namespace Senparc.Areas.Admin.Areas.Admin.Pages.Looping;

/// <summary>
/// Provides the protected reviewer surface for pending ChangeSets.
/// </summary>
[IgnoreAuth]
[AdminAuthorize(NcfAuthorizationPolicyNames.AdminOnly)]
public sealed class ReviewModel : BaseAdminPageModel
{
    private readonly LoopingChangeSetAppService _changeSets;
    private readonly IStringLocalizer<AdminResource> _localizer;

    public ReviewModel(
        IServiceProvider serviceProvider,
        LoopingChangeSetAppService changeSets,
        IStringLocalizer<AdminResource> localizer) : base(serviceProvider)
    {
        _changeSets = changeSets;
        _localizer = localizer;
    }

    public string Text(string key) => _localizer[key].Value;

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnGetPendingAsync()
    {
        return new JsonResult(await _changeSets.GetPendingApprovals());
    }

    public async Task<IActionResult> OnPostApproveAsync(
        [FromBody] LoopingChangeSetTransitionRequest? request)
    {
        return new JsonResult(await _changeSets.ApproveAndPromote(
            request?.ChangeSetId ?? Guid.Empty));
    }

    public async Task<IActionResult> OnPostRejectAsync(
        [FromBody] LoopingChangeSetTransitionRequest? request)
    {
        if (request == null)
        {
            return new JsonResult(new { success = false, errorMessage = Text("Reviewer.ReasonRequired") });
        }

        return new JsonResult(await _changeSets.Transition(
            new LoopingChangeSetTransitionRequest
            {
                ChangeSetId = request.ChangeSetId,
                Status = ChangeSetStatus.Rejected,
                ReviewComment = request.ReviewComment
            }));
    }
}

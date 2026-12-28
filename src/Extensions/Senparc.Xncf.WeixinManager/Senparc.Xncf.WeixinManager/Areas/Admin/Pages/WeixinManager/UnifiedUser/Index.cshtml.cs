/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: Index.cshtml.cs
    File description: UnionId-oriented unified user page model.

    Created by: Senparc - 20261227

    Modified by: Senparc - 20261227
    Change description: v1.1.0-preview.9 Expand WeixinManager platform administration and operational workflows.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Service;
using Senparc.Xncf.WeixinManager.Domain.Services;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using System;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager.UnifiedUser
{
    public sealed class IndexModel : BaseAdminWeixinManagerModel
    {
        private readonly WeixinUnifiedUserService _users;

        public IndexModel(
            Lazy<XncfModuleService> xncfModuleService,
            WeixinUnifiedUserService users) : base(xncfModuleService)
        {
            _users = users;
        }

        public async Task<IActionResult> OnGetAjaxAsync(string keyword = null, int? userId = null)
        {
            try
            {
                var groups = await _users.SearchAsync(keyword, userId: userId).ConfigureAwait(false);
                return Ok(new
                {
                    groups,
                    keyword = keyword?.Trim()
                });
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }
    }
}

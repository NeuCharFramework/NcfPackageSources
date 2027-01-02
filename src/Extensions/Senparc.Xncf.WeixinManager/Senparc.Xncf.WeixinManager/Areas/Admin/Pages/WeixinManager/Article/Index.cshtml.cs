/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Index.cshtml.cs
    File description: Official-account article list administration.

    Created by: Senparc - 20261224

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Service;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager.Article
{
    public class IndexModel : BaseAdminWeixinManagerModel
    {
        private readonly MpAccountService _accounts;
        private readonly WeixinArticleService _articles;

        public IReadOnlyList<MpAccount> Accounts { get; private set; } = Array.Empty<MpAccount>();
        public int AccountId { get; private set; }

        public IndexModel(
            Lazy<XncfModuleService> xncfModuleService,
            MpAccountService accounts,
            WeixinArticleService articles) : base(xncfModuleService)
        {
            _accounts = accounts;
            _articles = articles;
        }

        public async Task OnGetAsync(int accountId = 0)
        {
            Accounts = await _accounts.GetObjectListAsync(0, 0, z => z.Enabled, z => z.Id, OrderingType.Descending)
                .ConfigureAwait(false);
            AccountId = accountId > 0 ? accountId : (Accounts.Count > 0 ? Accounts[0].Id : 0);
        }

        public async Task<IActionResult> OnGetAjaxAsync(int accountId, int pageIndex = 1, int pageSize = 20, string keyword = null)
        {
            var result = await _articles.SearchAsync(accountId, pageIndex, pageSize, keyword).ConfigureAwait(false);
            return Ok(result);
        }
    }
}

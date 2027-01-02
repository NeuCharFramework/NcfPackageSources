/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Index.cshtml.cs
    File description: Official-account blacklist administration.

    Created by: Senparc - 20261231

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Service;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager.Blacklist
{
    public sealed class IndexModel : BaseAdminWeixinManagerModel
    {
        private readonly MpAccountService _accounts;
        private readonly WeixinUserBlacklistService _blacklist;

        public IReadOnlyList<MpAccount> Accounts { get; private set; } = Array.Empty<MpAccount>();
        public int AccountId { get; private set; }

        public IndexModel(
            Lazy<XncfModuleService> xncfModuleService,
            MpAccountService accounts,
            WeixinUserBlacklistService blacklist)
            : base(xncfModuleService)
        {
            _accounts = accounts;
            _blacklist = blacklist;
        }

        public async Task OnGetAsync(int accountId = 0, int mpId = 0)
        {
            Accounts = await _accounts.GetObjectListAsync(
                    0, 0, account => account.Enabled, account => account.Id, OrderingType.Descending)
                .ConfigureAwait(false);
            var selected = accountId > 0 ? accountId : mpId;
            AccountId = selected > 0
                ? selected
                : Accounts.FirstOrDefault()?.Id ?? 0;
        }

        public async Task<IActionResult> OnGetListAjaxAsync(
            int accountId, string keyword = null, int pageIndex = 1, int pageSize = 20, bool remote = false)
        {
            try
            {
                if (remote)
                {
                    var items = await _blacklist.ListRemoteAsync(accountId, keyword).ConfigureAwait(false);
                    return Ok(new { total = items.Count, items, remote = true });
                }

                var page = await _blacklist.ListLocalAsync(accountId, keyword, pageIndex, pageSize)
                    .ConfigureAwait(false);
                return Ok(new { total = page.Total, items = page.Items, remote = false });
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostSyncAjaxAsync(int accountId)
        {
            try
            {
                var result = await _blacklist.SyncAsync(accountId, User?.Identity?.Name).ConfigureAwait(false);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostApplyAjaxAsync(
            int accountId, int[] userIds, string openIds, bool remove = false)
        {
            try
            {
                var parsed = string.IsNullOrWhiteSpace(openIds)
                    ? Array.Empty<string>()
                    : WeixinUserBlacklistRules.ParseOpenIdText(openIds);
                var count = await _blacklist.ApplyAsync(
                        accountId, userIds, parsed, remove, User?.Identity?.Name)
                    .ConfigureAwait(false);
                return Ok(new { count, remove });
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }
    }
}

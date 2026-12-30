/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: PublishRecords.cshtml.cs
    File description: Official-account article publish record administration.

    Created by: Senparc - 20261224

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

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager.Article
{
    public class PublishRecordsModel : BaseAdminWeixinManagerModel
    {
        private readonly MpAccountService _accounts;
        private readonly ServiceBase<WeixinArticlePublishRecord> _records;

        public IReadOnlyList<MpAccount> Accounts { get; private set; } = Array.Empty<MpAccount>();
        public int AccountId { get; private set; }

        public PublishRecordsModel(
            Lazy<XncfModuleService> xncfModuleService,
            MpAccountService accounts,
            ServiceBase<WeixinArticlePublishRecord> records) : base(xncfModuleService)
        {
            _accounts = accounts;
            _records = records;
        }

        public async Task OnGetAsync(int accountId = 0)
        {
            Accounts = await _accounts.GetObjectListAsync(
                0, 0, z => z.Enabled, z => z.Id, OrderingType.Descending).ConfigureAwait(false);
            AccountId = accountId > 0 ? accountId : (Accounts.Count > 0 ? Accounts[0].Id : 0);
        }

        public async Task<IActionResult> OnGetAjaxAsync(
            int accountId, string status = null, int pageIndex = 1, int pageSize = 20)
        {
            if (accountId <= 0)
            {
                return Ok(new { items = Array.Empty<object>(), totalCount = 0 });
            }

            var result = await _records.GetObjectListAsync(
                pageIndex,
                pageSize,
                z => z.MpAccountId == accountId
                    && (string.IsNullOrWhiteSpace(status) || z.Status == status),
                z => z.Id,
                OrderingType.Descending).ConfigureAwait(false);

            return Ok(new
            {
                items = result.Select(z => new
                {
                    id = z.Id,
                    articleId = z.WeixinArticleId,
                    versionId = z.WeixinArticleVersionId,
                    operation = z.Operation,
                    status = z.Status,
                    remoteMediaId = z.RemoteMediaId,
                    remotePublishId = z.RemotePublishId,
                    errorCode = z.ErrorCode,
                    errorMessage = z.ErrorMessage,
                    operatorName = z.OperatorName,
                    addTime = z.AddTime,
                    completedAt = z.CompletedAt
                }).ToList(),
                totalCount = result.TotalCount
            });
        }
    }
}

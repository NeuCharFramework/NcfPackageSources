/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Analytics.cshtml.cs
    File description: Official-account daily AnalysisApi analytics page model.

    Created by: Senparc - 20261227

    Modified by: Senparc - 20261227
    Change description: v1.1.0-preview.9 Expand WeixinManager platform administration and operational workflows.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Service;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager
{
    public sealed class AnalyticsModel : BaseAdminWeixinManagerModel
    {
        private readonly MpAccountService _accounts;
        private readonly WeixinAnalyticsService _analytics;

        public IReadOnlyList<AnalyticsAccountOption> Accounts { get; private set; } =
            Array.Empty<AnalyticsAccountOption>();

        public int AccountId { get; private set; }

        public string DefaultBeginDate { get; } =
            DateTime.UtcNow.Date.AddDays(-7).ToString("yyyy-MM-dd");

        public string DefaultEndDate { get; } =
            DateTime.UtcNow.Date.AddDays(-1).ToString("yyyy-MM-dd");

        public AnalyticsModel(
            Lazy<XncfModuleService> xncfModuleService,
            MpAccountService accounts,
            WeixinAnalyticsService analytics)
            : base(xncfModuleService)
        {
            _accounts = accounts ?? throw new ArgumentNullException(nameof(accounts));
            _analytics = analytics ?? throw new ArgumentNullException(nameof(analytics));
        }

        public async Task OnGetAsync(int accountId = 0)
        {
            var accounts = await _accounts.GetObjectListAsync(
                0, 0, z => z.Enabled, z => z.Id,
                Senparc.Ncf.Core.Enums.OrderingType.Descending).ConfigureAwait(false);
            Accounts = accounts
                .Select(z => new AnalyticsAccountOption(z.Id, z.Name, z.AppId))
                .ToList();
            AccountId = Accounts.Any(z => z.Id == accountId)
                ? accountId
                : Accounts.FirstOrDefault()?.Id ?? 0;
        }

        public async Task<IActionResult> OnPostDailyTrendsAjaxAsync(
            [FromBody] AnalyticsRequest request)
        {
            if (request == null)
            {
                return Ok(new { }, false, "公众号数据分析参数不完整。");
            }

            try
            {
                var result = await _analytics.QueryDailyTrendsAsync(
                    request.AccountId,
                    request.BeginDate,
                    request.EndDate,
                    User?.Identity?.Name).ConfigureAwait(false);
                return Ok(new
                {
                    accountId = result.AccountId,
                    accountName = result.AccountName,
                    appId = result.AppId,
                    beginDate = result.BeginDate,
                    endDate = result.EndDate,
                    daily = result.Daily,
                    retrievedAt = result.RetrievedAt
                });
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public sealed class AnalyticsRequest
        {
            public int AccountId { get; set; }
            public string BeginDate { get; set; }
            public string EndDate { get; set; }
        }

        public sealed record AnalyticsAccountOption(int Id, string Name, string AppId);
    }
}

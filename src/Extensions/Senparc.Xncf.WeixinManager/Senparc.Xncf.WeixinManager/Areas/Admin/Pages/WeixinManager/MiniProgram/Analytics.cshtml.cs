/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Analytics.cshtml.cs
    File description: Mini Program DataCube analytics page model.

    Created by: Senparc - 20261227

    Modified by: Senparc - 20261227
    Change description: v1.1.0-preview.9 Expand WeixinManager platform administration and operational workflows.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Service;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager.MiniProgram
{
    public sealed class AnalyticsModel : BaseAdminWeixinManagerModel
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinMiniProgramAnalyticsService _analytics;

        public IReadOnlyList<WeixinPlatformAccountDto> Accounts { get; private set; } =
            Array.Empty<WeixinPlatformAccountDto>();
        public int AccountId { get; private set; }
        public string DefaultBeginDate { get; } =
            DateTime.UtcNow.Date.AddDays(-1).ToString("yyyy-MM-dd");
        public string DefaultEndDate { get; } =
            DateTime.UtcNow.Date.AddDays(-1).ToString("yyyy-MM-dd");

        public AnalyticsModel(
            Lazy<XncfModuleService> xncfModuleService,
            WeixinPlatformAccountService accounts,
            WeixinMiniProgramAnalyticsService analytics) : base(xncfModuleService)
        {
            _accounts = accounts;
            _analytics = analytics;
        }

        public async Task OnGetAsync(int accountId = 0)
        {
            Accounts = (await _accounts.GetDtosAsync().ConfigureAwait(false))
                .Where(z => z.PlatformType == Senparc.Weixin.PlatformType.WxOpen && z.Enabled)
                .ToList();
            AccountId = Accounts.Any(z => z.Id == accountId)
                ? accountId
                : Accounts.FirstOrDefault()?.Id ?? 0;
        }

        public async Task<IActionResult> OnPostAnalyticsAjaxAsync(
            [FromBody] AnalyticsRequest request)
        {
            if (request == null)
            {
                return Ok(new { }, false, "Mini Program analytics parameters are incomplete.");
            }

            try
            {
                var result = await _analytics.GetAsync(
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
                    dailySummary = result.DailySummary,
                    dailyVisitTrend = result.DailyVisitTrend,
                    visitPage = result.VisitPage,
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
    }
}

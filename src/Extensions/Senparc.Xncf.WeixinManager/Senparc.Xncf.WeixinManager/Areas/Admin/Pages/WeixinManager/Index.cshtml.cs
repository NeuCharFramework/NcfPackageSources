/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: Index.cshtml.cs
    File description: Index.cshtml related implementation

    Created by: Senparc - 20250712

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261119
    Change description: v0.25.1 Localized Weixin account and administration surfaces

    Modified by: Senparc - 20261127
    Change description: v0.25.1.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261228
    Change description: v1.1.0-preview.9 Refresh dashboard status handling and account workbench integration.

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Senparc.CO2NET.Extensions;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Service;
using Senparc.Weixin.Entities;
using Senparc.Weixin.MP.Containers;
using Senparc.Weixin.MP.Entities;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using Senparc.Xncf.WeixinManager.Domain.Services;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.WeixinManager
{
    public class IndexModel : BaseAdminWeixinManagerModel
    {
        public class AccessTokenData
        {
            public int Id { get; set; }
            public string AppId { get; set; }
            public int TotalSeconds { get; set; }
            public double LeftPercent { get; set; }
            public string Status { get; set; }
        }

        public List<MpAccountDto> MpAccountDtos { get; set; }
        public int RegisteredMpAccountCount { get; set; }
        public int WeixinUserCount { get; set; }
        public int TodayWeixinUserCount { get; set; }

        public List<AccessTokenBag> AccessTokenBags { get; set; }

        private readonly ServiceBase<Domain.Models.DatabaseModel.MpAccount> _mpAccountService;
        private readonly ServiceBase<Domain.Models.DatabaseModel.WeixinUser> _weixinUserService;
        private readonly WeixinPlatformAccountService _platformAccountService;
        public IndexModel(Lazy<XncfModuleService> xncfModuleService,
            ServiceBase<Domain.Models.DatabaseModel.MpAccount> mpAccountService,
            ServiceBase<Domain.Models.DatabaseModel.WeixinUser> weixinUserService,
            WeixinPlatformAccountService platformAccountService
            ) : base(xncfModuleService)
        {
            _mpAccountService = mpAccountService;
            _weixinUserService = weixinUserService;
            _platformAccountService = platformAccountService;
        }

        /// <summary>
        /// Returns the enabled account options used by the account selectors on
        /// WeixinManager administration pages without re-rendering the page.
        /// </summary>
        public async Task<IActionResult> OnGetAccountOptionsAjaxAsync()
        {
            var officialAccounts = (await _mpAccountService.GetObjectListAsync(
                    0, 0, z => z.Enabled, z => z.Id, OrderingType.Descending))
                .Select(z => new { id = z.Id, name = z.Name, appId = z.AppId })
                .ToList();

            var platformAccounts = await _platformAccountService.GetDtosAsync().ConfigureAwait(false);
            var enabledPlatformAccounts = platformAccounts.Where(z => z.Enabled).ToList();

            static object ProjectPlatformAccount(
                Domain.Models.DatabaseModel.Dto.WeixinPlatformAccountDto account,
                string appId)
                => new { id = account.Id, name = account.Name, appId };

            return Ok(new
            {
                officialAccounts,
                miniProgramAccounts = enabledPlatformAccounts
                    .Where(z => !string.IsNullOrWhiteSpace(z.WxOpenAppId))
                    .Select(z => ProjectPlatformAccount(z, z.WxOpenAppId))
                    .ToList(),
                paymentAccounts = enabledPlatformAccounts
                    .Where(z => !string.IsNullOrWhiteSpace(z.TenPayV3AppId))
                    .Select(z => ProjectPlatformAccount(z, z.TenPayV3AppId))
                    .ToList(),
                workWeixinAccounts = enabledPlatformAccounts
                    .Where(z => !string.IsNullOrWhiteSpace(z.WeixinCorpId))
                    .Select(z => ProjectPlatformAccount(z, z.WeixinCorpId))
                    .ToList(),
                openPlatformAccounts = enabledPlatformAccounts
                    .Where(z => !string.IsNullOrWhiteSpace(z.ComponentAppId))
                    .Select(z => ProjectPlatformAccount(z, z.ComponentAppId))
                    .ToList()
            });
        }

        /// <summary>
        /// Loads all public-account configurations, access-token state, and user counters
        /// needed by the Weixin-manager dashboard.
        /// </summary>
        /// <returns>A task that completes after the dashboard properties are populated.</returns>
        public async Task OnGetAsync()
        {
            var allMpAccounts = await _mpAccountService.GetObjectListAsync(0, 0, z => true, z => z.Id, OrderingType.Descending);

            MpAccountDtos = allMpAccounts.Select(z => _mpAccountService.Mapper.Map<MpAccountDto>(z)).ToList();

            AccessTokenBags = new List<AccessTokenBag>();
            RegisteredMpAccountCount = 0;
            foreach (var mpAccount in allMpAccounts)
            {
                if (await AccessTokenContainer.CheckRegisteredAsync(mpAccount.AppId))
                {
                    var bag = await AccessTokenContainer.TryGetItemAsync(mpAccount.AppId);
                    if (bag.AccessTokenResult != null &&
                        !bag.AccessTokenResult.access_token.IsNullOrEmpty() &&
                        bag.AccessTokenExpireTime > SystemTime.Now)
                    {
                        RegisteredMpAccountCount++;
                    }
                    AccessTokenBags.Add(bag);
                }
            }

            WeixinUserCount = await _weixinUserService.GetCountAsync(z => true);
            TodayWeixinUserCount = await _weixinUserService.GetCountAsync(z => z.AddTime >= DateTime.Today);
        }

        /// <summary>
        /// Returns the current public-account dashboard data, including connection counts
        /// and total/today user counts, for asynchronous refresh.
        /// </summary>
        /// <returns>An <see cref="OkObjectResult"/> containing the dashboard snapshot.</returns>
        public async Task<IActionResult> OnGetAjaxAsync()
        {
            var allMpAccounts = await _mpAccountService.GetObjectListAsync(0, 0, z => true, z => z.Id, OrderingType.Descending);

            var mpAccountDtos = allMpAccounts.Select(z => new { z.Id, z.Name, z.AppId, z.AdminRemark }).ToList();

            var registeredMpAccountCount = 0;
            foreach (var mpAccount in allMpAccounts)
            {
                if (await AccessTokenContainer.CheckRegisteredAsync(mpAccount.AppId))
                {
                    var bag = await AccessTokenContainer.TryGetItemAsync(mpAccount.AppId);
                    if (bag.AccessTokenResult != null &&
                        !bag.AccessTokenResult.access_token.IsNullOrEmpty() &&
                        bag.AccessTokenExpireTime > SystemTime.Now)
                    {
                        registeredMpAccountCount++;
                    }
                }
            }

            var weixinUserCount = await _weixinUserService.GetCountAsync(z => true);
            var todayWeixinUserCount = await _weixinUserService.GetCountAsync(z => z.AddTime >= DateTime.Today);
            return Ok(new 
            {
                mpAccountDtos,
                registeredMpAccountCount,
                weixinUserCount,
                todayWeixinUserCount
            });
        }

        /// <summary>
        /// Calculates access-token status and remaining-lifetime percentages for the requested accounts.
        /// </summary>
        /// <param name="ids">The public-account identifiers whose token state is requested.</param>
        /// <returns>An <see cref="OkObjectResult"/> containing one status record per known identifier.</returns>
        public async Task<IActionResult> OnPostAccessTokenStatusAsync([FromBody] int[] ids)
        {
            var data = new List<AccessTokenData>();
            if (ids == null || ids.Length == 0)
            {
                return Ok(data);
            }

            var allMpAccounts = await _mpAccountService.GetFullListAsync(z => true);
            foreach (var id in ids)
            {
                var mpAccount = allMpAccounts.FirstOrDefault(z => z.Id == id);
                if (mpAccount == null)
                {
                    continue;
                }
                var appId = mpAccount.AppId;
                string status = null;
                double leftSeconds = 0;
                AccessTokenBag bag = null;
                if (!appId.IsNullOrEmpty())
                {
                    if (await AccessTokenContainer.CheckRegisteredAsync(appId))
                    {
                        bag = await AccessTokenContainer.TryGetItemAsync(appId);
                        if (bag.AccessTokenResult != null && !bag.AccessTokenResult.access_token.IsNullOrEmpty())
                        {
                            leftSeconds = (bag.AccessTokenExpireTime - SystemTime.Now).TotalSeconds;
                            if (leftSeconds > 9999)
                            {
                                leftSeconds = 0;
                                status = "unknown";
                            }
                            else if (leftSeconds > 0)
                            {
                                status = "valid";
                            }
                            else //leftSeconds <= 0
                            {
                                leftSeconds = 0;
                                status = "expired";
                            }
                        }
                        else
                        {
                            status = "missing";
                        }
                    }
                    else
                    {
                        status = "not_registered";
                    }
                }
                else
                {
                    status = "missing_app_id";
                }

                var totalSeconds = bag?.AccessTokenResult?.expires_in ?? 0;
                var leftPercent = totalSeconds > 0
                    ? Math.Round(Math.Max(0, Math.Min(100, leftSeconds / totalSeconds * 100)), 1)
                    : 0;
                data.Add(new AccessTokenData()
                {
                    Id = id,
                    AppId = appId,
                    Status = status,
                    LeftPercent = leftPercent,
                    TotalSeconds = totalSeconds,
                });
            }
            return Ok(data);
        }
    }
}

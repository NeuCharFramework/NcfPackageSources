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

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager.Media
{
    public class IndexModel : BaseAdminWeixinManagerModel
    {
        private readonly MpAccountService _accounts;
        private readonly ServiceBase<WeixinMediaAsset> _assets;

        public IReadOnlyList<MpAccount> Accounts { get; private set; } = Array.Empty<MpAccount>();
        public int AccountId { get; private set; }

        public IndexModel(Lazy<XncfModuleService> xncfModuleService,
            MpAccountService accounts, ServiceBase<WeixinMediaAsset> assets)
            : base(xncfModuleService)
        {
            _accounts = accounts;
            _assets = assets;
        }

        public async Task OnGetAsync(int accountId = 0)
        {
            Accounts = await _accounts.GetObjectListAsync(0, 0, z => z.Enabled, z => z.Id, OrderingType.Descending)
                .ConfigureAwait(false);
            AccountId = accountId > 0 ? accountId : (Accounts.Count > 0 ? Accounts[0].Id : 0);
        }

        public async Task<IActionResult> OnGetAjaxAsync(int accountId)
        {
            var assets = await _assets.GetObjectListAsync(1, 200, z => z.MpAccountId == accountId,
                z => z.AddTime, OrderingType.Descending).ConfigureAwait(false);
            return Ok(new { items = assets.Select(z => new
            {
                z.Id,
                z.Name,
                z.MediaType,
                z.ContentType,
                z.Status,
                z.RemoteMediaId,
                z.RemoteUrl,
                z.Size
            }).ToList() });
        }
    }
}

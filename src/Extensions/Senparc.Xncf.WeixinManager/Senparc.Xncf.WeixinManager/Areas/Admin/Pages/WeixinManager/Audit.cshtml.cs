using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Service;
using Senparc.Weixin;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager
{
    public class AuditModel : BaseAdminWeixinManagerModel
    {
        private readonly WeixinAuditLogService _service;

        [BindProperty(SupportsGet = true)] public int PageIndex { get; set; } = 1;
        [BindProperty(SupportsGet = true)] public int? AccountId { get; set; }
        [BindProperty(SupportsGet = true)] public PlatformType? PlatformType { get; set; }
        [BindProperty(SupportsGet = true)] public string Action { get; set; }
        [BindProperty(SupportsGet = true)] public bool? Success { get; set; }

        public PagedList<WeixinAuditLog> Items { get; private set; }

        public AuditModel(Lazy<XncfModuleService> xncfModuleService, WeixinAuditLogService service)
            : base(xncfModuleService)
        {
            _service = service;
        }

        public async Task OnGetAsync()
        {
            Items = await _service.SearchAsync(PageIndex, 30, AccountId, PlatformType, Action, Success).ConfigureAwait(false);
        }
    }
}

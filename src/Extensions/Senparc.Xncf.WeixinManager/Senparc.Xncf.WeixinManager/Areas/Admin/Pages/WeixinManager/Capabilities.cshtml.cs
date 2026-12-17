/*----------------------------------------------------------------
    Copyright (C) 2026 Senparc

    File name: Capabilities.cshtml.cs
    File description: Administrative page model for the Senparc.Weixin capability matrix

    Created by: Senparc - 20261217

    Modified by: Senparc - 20261217
    Change description: v1.1.0-preview.6 Add Weixin capability matrix and token health diagnostics

    Modified by: Senparc - 20261218
    Change description: v1.1.0-preview.8 Add Weixin menu and page navigation management.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Service;
using Senparc.Xncf.WeixinManager.Domain.Capabilities;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager
{
    public class CapabilitiesModel : BaseAdminWeixinManagerModel
    {
        public const int PageSize = 50;

        [BindProperty(SupportsGet = true)] public WeixinPlatformKind? Platform { get; set; }
        [BindProperty(SupportsGet = true)] public WeixinImplementationStatus? Status { get; set; }
        [BindProperty(SupportsGet = true)] public WeixinRiskLevel? Risk { get; set; }
        [BindProperty(SupportsGet = true)] public string Keyword { get; set; }
        [BindProperty(SupportsGet = true)] public int PageIndex { get; set; } = 1;

        public IReadOnlyList<WeixinPlatformSummary> Summaries { get; private set; }
        public List<WeixinCapabilityEntry> Items { get; private set; }
        public int Total { get; private set; }
        public int TotalPages => Math.Max(1, (int)Math.Ceiling(Total / (double)PageSize));

        public CapabilitiesModel(Lazy<XncfModuleService> xncfModuleService) : base(xncfModuleService)
        {
        }

        public void OnGet()
        {
            Summaries = WeixinCapabilityCatalog.Summarize();
            var query = WeixinCapabilityCatalog.Query(Platform, Keyword, Status, Risk).ToList();
            Total = query.Count;
            PageIndex = Math.Min(Math.Max(1, PageIndex), TotalPages);
            Items = query.Skip((PageIndex - 1) * PageSize).Take(PageSize).ToList();
        }
    }
}

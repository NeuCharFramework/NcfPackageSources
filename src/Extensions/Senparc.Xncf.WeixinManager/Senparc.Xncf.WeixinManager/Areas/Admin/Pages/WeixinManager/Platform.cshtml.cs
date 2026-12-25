/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: Platform.cshtml.cs
    File description: Shared Weixin platform hub and platform roadmap page.

    Created by: Senparc - 20261224

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Service;
using Senparc.Weixin;
using Senparc.Xncf.WeixinManager.Domain.Capabilities;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Services;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager
{
    public class PlatformModel : BaseAdminWeixinManagerModel
    {
        private readonly WeixinPlatformAccountService _platformAccounts;
        private readonly MpAccountService _mpAccounts;

        public IReadOnlyList<PlatformCard> Cards { get; private set; } = Array.Empty<PlatformCard>();
        public PlatformCard Selected { get; private set; }
        public string PlatformKey { get; private set; }

        public PlatformModel(
            Lazy<XncfModuleService> xncfModuleService,
            WeixinPlatformAccountService platformAccounts,
            MpAccountService mpAccounts) : base(xncfModuleService)
        {
            _platformAccounts = platformAccounts;
            _mpAccounts = mpAccounts;
        }

        public async Task OnGetAsync(string platform = null)
        {
            var definitions = WeixinPlatformHubCatalog.All;
            var configured = await _platformAccounts.GetDtosAsync().ConfigureAwait(false);
            var officialAccountCount = await _mpAccounts.GetCountAsync(z => z.Enabled).ConfigureAwait(false);

            Cards = definitions.Select(definition =>
            {
                var matching = configured.Where(z => z.PlatformType == definition.SdkPlatformType).ToList();
                var configuredCount = definition.Kind == WeixinPlatformKind.OfficialAccount
                    ? Math.Max(officialAccountCount, matching.Count)
                    : matching.Count;
                var enabled = matching.Any(z => z.Enabled)
                    || definition.Kind == WeixinPlatformKind.OfficialAccount && officialAccountCount > 0;
                return new PlatformCard
                {
                    Key = definition.Key,
                    Kind = definition.Kind,
                    Name = WeixinManagerResource.Get(
                        $"Platform.{definition.Kind}", definition.Kind.ToString()),
                    Icon = definition.Icon,
                    Summary = WeixinManagerResource.Get(
                        definition.SummaryResourceKey, "Platform roadmap"),
                    Scope = WeixinManagerResource.Get(
                        definition.ScopeResourceKey, "Platform scope"),
                    Status = definition.IsImplemented
                        ? WeixinManagerResource.Get("PlatformHub.Available", "Available")
                        : WeixinManagerResource.Get("PlatformHub.InDevelopment", "In development"),
                    StatusType = definition.IsImplemented ? "success" : "warning",
                    ConfiguredCount = configuredCount,
                    Enabled = enabled,
                    IsImplemented = definition.IsImplemented,
                    HubUrl = WeixinPlatformHubCatalog.BuildUrl(definition),
                    SettingsUrl = $"/Admin/WeixinManager/Settings?uid={Uri.EscapeDataString(Uid ?? string.Empty)}&new=true&platform={Uri.EscapeDataString(definition.Key)}"
                };
            }).ToList();

            PlatformKey = platform;
            Selected = string.IsNullOrWhiteSpace(platform)
                ? null
                : Cards.FirstOrDefault(z => string.Equals(z.Key, platform, StringComparison.OrdinalIgnoreCase));
        }

        public sealed class PlatformCard
        {
            public string Key { get; init; }
            public WeixinPlatformKind Kind { get; init; }
            public string Name { get; init; }
            public string Icon { get; init; }
            public string Summary { get; init; }
            public string Scope { get; init; }
            public string Status { get; init; }
            public string StatusType { get; init; }
            public int ConfiguredCount { get; init; }
            public bool Enabled { get; init; }
            public bool IsImplemented { get; init; }
            public string HubUrl { get; init; }
            public string SettingsUrl { get; init; }
        }
    }
}

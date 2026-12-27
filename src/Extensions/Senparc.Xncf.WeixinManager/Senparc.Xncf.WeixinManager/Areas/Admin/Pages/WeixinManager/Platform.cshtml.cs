/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: Platform.cshtml.cs
    File description: Shared Weixin platform hub and platform roadmap page.

    Created by: Senparc - 20261224

    Modified by: Senparc - 20261225
    Change description: Add multi-level workflow sections and platform connection checks.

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
        private readonly WeixinAccountOperationService _accountOperations;

        public IReadOnlyList<PlatformCard> Cards { get; private set; } = Array.Empty<PlatformCard>();
        public PlatformCard Selected { get; private set; }
        public IReadOnlyList<SectionCard> Sections { get; private set; } = Array.Empty<SectionCard>();
        public SectionCard SelectedSection { get; private set; }
        public string PlatformKey { get; private set; }

        public PlatformModel(
            Lazy<XncfModuleService> xncfModuleService,
            WeixinPlatformAccountService platformAccounts,
            MpAccountService mpAccounts,
            WeixinAccountOperationService accountOperations) : base(xncfModuleService)
        {
            _platformAccounts = platformAccounts;
            _mpAccounts = mpAccounts;
            _accountOperations = accountOperations;
        }

        public async Task OnGetAsync(string platform = null, string section = null)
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
                    HubUrl = WeixinPlatformHubCatalog.BuildUrl(definition, Uid),
                    AccountId = matching.OrderBy(z => z.Id).Select(z => z.Id).FirstOrDefault(),
                    SettingsUrl = $"/Admin/WeixinManager/Settings?uid={Uri.EscapeDataString(Uid ?? string.Empty)}&new=true&platform={Uri.EscapeDataString(definition.Key)}"
                };
            }).ToList();

            PlatformKey = platform;
            Selected = string.IsNullOrWhiteSpace(platform)
                ? null
                : Cards.FirstOrDefault(z => string.Equals(z.Key, platform, StringComparison.OrdinalIgnoreCase));
            if (Selected != null)
            {
                var definition = WeixinPlatformHubCatalog.Require(Selected.Key);
                Sections = WeixinPlatformHubCatalog.GetSections(Selected.Key)
                    .Select(item => new SectionCard
                    {
                        Key = item.Key,
                        Title = WeixinManagerResource.Get(item.TitleResourceKey, item.Key),
                        Summary = WeixinManagerResource.Get(item.SummaryResourceKey, "Platform capability"),
                        Status = item.IsImplemented
                            ? WeixinManagerResource.Get("PlatformHub.Available", "Available")
                            : WeixinManagerResource.Get("PlatformHub.InDevelopment", "In development"),
                        StatusType = item.IsImplemented ? "success" : "warning",
                        Url = BuildSectionUrl(definition, item)
                    }).ToList();
                SelectedSection = Sections.FirstOrDefault(z =>
                    string.Equals(z.Key, section, StringComparison.OrdinalIgnoreCase));
            }
        }

        public async Task<IActionResult> OnPostCheckAjaxAsync([FromBody] CheckRequest request)
            {
                if (request == null || request.AccountId <= 0)
                {
                    return Ok(new { }, false, WeixinManagerResource.Get(
                        "PlatformHub.ConnectionCheckFailed", "A configured platform account is required."));
                }

                try
                {
                    var results = await _accountOperations.CheckAsync(
                        request.AccountId, User?.Identity?.Name).ConfigureAwait(false);
                    return Ok(new
                    {
                        results = results.Select(z => new
                        {
                            platform = z.Platform.ToString(),
                            success = z.Success,
                            code = z.Code
                        }).ToList()
                    });
                }
                catch (Exception ex)
                {
                    return Ok(new { }, false, ex.Message);
            }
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
            public int AccountId { get; init; }
            public string HubUrl { get; init; }
            public string SettingsUrl { get; init; }
        }

        public sealed class CheckRequest
        {
            public int AccountId { get; set; }
        }

        public sealed class SectionCard
        {
            public string Key { get; init; }
            public string Title { get; init; }
            public string Summary { get; init; }
            public string Status { get; init; }
            public string StatusType { get; init; }
            public string Url { get; init; }
        }

        private string BuildSectionUrl(
            WeixinPlatformHubDefinition definition,
            WeixinPlatformSectionDefinition section)
        {
            if (definition.Kind == WeixinPlatformKind.OfficialAccount)
            {
                var actualPath = section.Key switch
                {
                    "accounts" => "/Admin/WeixinManager/MpAccount",
                    "content" => "/Admin/WeixinManager/Article",
                    "audience" => "/Admin/WeixinManager/WeixinUser",
                    "engagement" => "/Admin/WeixinManager/Operations",
                    "analytics" => "/Admin/WeixinManager/Analytics",
                    _ => null
                };
                if (actualPath != null)
                {
                    return $"{actualPath}?uid={Uri.EscapeDataString(Uid ?? string.Empty)}";
                }
            }
            if (definition.Kind == WeixinPlatformKind.MiniProgram)
            {
                var miniProgramPath = section.Key switch
                {
                    "versions" => "/Admin/WeixinManager/MiniProgram/Releases",
                    "operations" => "/Admin/WeixinManager/MiniProgram/Subscriptions",
                    _ => "/Admin/WeixinManager/MiniProgram/Diagnostics"
                };
                return $"{miniProgramPath}?uid={Uri.EscapeDataString(Uid ?? string.Empty)}"
                    + $"&accountId={Uri.EscapeDataString(Selected?.AccountId.ToString() ?? "0")}";
            }
            if (definition.Kind == WeixinPlatformKind.Payment &&
                string.Equals(section.Key, "merchant", StringComparison.OrdinalIgnoreCase))
            {
                return $"/Admin/WeixinManager/Payment/MerchantDiagnostics?uid={Uri.EscapeDataString(Uid ?? string.Empty)}"
                    + $"&accountId={Uri.EscapeDataString(Selected?.AccountId.ToString() ?? "0")}";
            }
            if (definition.Kind == WeixinPlatformKind.Payment &&
                string.Equals(section.Key, "orders", StringComparison.OrdinalIgnoreCase))
            {
                return $"/Admin/WeixinManager/Payment/Orders?uid={Uri.EscapeDataString(Uid ?? string.Empty)}"
                    + $"&accountId={Uri.EscapeDataString(Selected?.AccountId.ToString() ?? "0")}";
            }
            if (definition.Kind == WeixinPlatformKind.Payment &&
                string.Equals(section.Key, "funds", StringComparison.OrdinalIgnoreCase))
            {
                return $"/Admin/WeixinManager/Payment/Bills?uid={Uri.EscapeDataString(Uid ?? string.Empty)}"
                    + $"&accountId={Uri.EscapeDataString(Selected?.AccountId.ToString() ?? "0")}";
            }
            if (definition.Kind == WeixinPlatformKind.OpenPlatform &&
                string.Equals(section.Key, "authorization", StringComparison.OrdinalIgnoreCase))
            {
                return $"/Admin/WeixinManager/OpenPlatform/Authorization?uid={Uri.EscapeDataString(Uid ?? string.Empty)}"
                    + $"&accountId={Uri.EscapeDataString(Selected?.AccountId.ToString() ?? "0")}";
            }
            if (definition.Kind == WeixinPlatformKind.OpenPlatform &&
                string.Equals(section.Key, "apps", StringComparison.OrdinalIgnoreCase))
            {
                return $"/Admin/WeixinManager/OpenPlatform/CodeTemplates?uid={Uri.EscapeDataString(Uid ?? string.Empty)}"
                    + $"&accountId={Uri.EscapeDataString(Selected?.AccountId.ToString() ?? "0")}";
            }
            if (definition.Kind == WeixinPlatformKind.WorkWeixin &&
                string.Equals(section.Key, "contacts", StringComparison.OrdinalIgnoreCase))
            {
                return $"/Admin/WeixinManager/WorkWeixin/Inventory?uid={Uri.EscapeDataString(Uid ?? string.Empty)}"
                    + $"&accountId={Uri.EscapeDataString(Selected?.AccountId.ToString() ?? "0")}";
            }
            if (definition.Kind == WeixinPlatformKind.WorkWeixin &&
                string.Equals(section.Key, "messaging", StringComparison.OrdinalIgnoreCase))
            {
                return $"/Admin/WeixinManager/WorkWeixin/Messaging?uid={Uri.EscapeDataString(Uid ?? string.Empty)}"
                    + $"&accountId={Uri.EscapeDataString(Selected?.AccountId.ToString() ?? "0")}";
            }

            return WeixinPlatformHubCatalog.BuildSectionUrl(definition, section, Uid);
        }
    }
}

/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinPlatformHubCatalog.cs
    File description: Shared platform hub definitions for WeixinManager.

    Created by: Senparc - 20261224

    Modified by: Senparc - 20261225
    Change description: Add operator workflow sections for all Weixin platform contexts.

----------------------------------------------------------------*/

using Senparc.Weixin;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Senparc.Xncf.WeixinManager.Domain.Capabilities
{
    public sealed record WeixinPlatformHubDefinition(
        WeixinPlatformKind Kind,
        string Key,
        string Icon,
        PlatformType SdkPlatformType,
        string SummaryResourceKey,
        string ScopeResourceKey,
        bool IsImplemented);

    public sealed record WeixinPlatformSectionDefinition(
        string Key,
        string TitleResourceKey,
        string SummaryResourceKey,
        bool IsImplemented);

    public static class WeixinPlatformHubCatalog
    {
        public static IReadOnlyList<WeixinPlatformHubDefinition> All { get; } =
            new[]
            {
                new WeixinPlatformHubDefinition(
                    WeixinPlatformKind.OfficialAccount,
                    "OfficialAccount",
                    "fa fa-comments",
                    PlatformType.MP,
                    "PlatformHub.OfficialAccountSummary",
                    "PlatformHub.OfficialAccountScope",
                    true),
                new WeixinPlatformHubDefinition(
                    WeixinPlatformKind.MiniProgram,
                    "MiniProgram",
                    "fa fa-cubes",
                    PlatformType.WxOpen,
                    "PlatformHub.MiniProgramSummary",
                    "PlatformHub.MiniProgramScope",
                    false),
                new WeixinPlatformHubDefinition(
                    WeixinPlatformKind.Payment,
                    "Payment",
                    "fa fa-credit-card",
                    PlatformType.TenPayV3,
                    "PlatformHub.PaymentSummary",
                    "PlatformHub.PaymentScope",
                    false),
                new WeixinPlatformHubDefinition(
                    WeixinPlatformKind.WorkWeixin,
                    "WorkWeixin",
                    "fa fa-building",
                    PlatformType.Work,
                    "PlatformHub.WorkWeixinSummary",
                    "PlatformHub.WorkWeixinScope",
                    false),
                new WeixinPlatformHubDefinition(
                    WeixinPlatformKind.OpenPlatform,
                    "OpenPlatform",
                    "fa fa-sitemap",
                    PlatformType.Open,
                    "PlatformHub.OpenPlatformSummary",
                    "PlatformHub.OpenPlatformScope",
                    false)
            };

        private static readonly IReadOnlyDictionary<string, IReadOnlyList<WeixinPlatformSectionDefinition>> SectionMap =
            new Dictionary<string, IReadOnlyList<WeixinPlatformSectionDefinition>>(StringComparer.OrdinalIgnoreCase)
            {
                ["OfficialAccount"] = new[]
                {
                    new WeixinPlatformSectionDefinition("accounts", "PlatformHub.Section.OfficialAccounts", "PlatformHub.Section.OfficialAccountsSummary", true),
                    new WeixinPlatformSectionDefinition("content", "PlatformHub.Section.OfficialContent", "PlatformHub.Section.OfficialContentSummary", true),
                    new WeixinPlatformSectionDefinition("audience", "PlatformHub.Section.OfficialAudience", "PlatformHub.Section.OfficialAudienceSummary", true),
                    new WeixinPlatformSectionDefinition("engagement", "PlatformHub.Section.OfficialEngagement", "PlatformHub.Section.OfficialEngagementSummary", true),
                    new WeixinPlatformSectionDefinition("analytics", "PlatformHub.Section.OfficialAnalytics", "PlatformHub.Section.OfficialAnalyticsSummary", true)
                },
                ["MiniProgram"] = new[]
                {
                    new WeixinPlatformSectionDefinition("accounts", "PlatformHub.Section.MiniAccounts", "PlatformHub.Section.MiniAccountsSummary", false),
                    new WeixinPlatformSectionDefinition("versions", "PlatformHub.Section.MiniVersions", "PlatformHub.Section.MiniVersionsSummary", false),
                    new WeixinPlatformSectionDefinition("operations", "PlatformHub.Section.MiniOperations", "PlatformHub.Section.MiniOperationsSummary", false)
                },
                ["Payment"] = new[]
                {
                    new WeixinPlatformSectionDefinition("merchant", "PlatformHub.Section.PaymentMerchant", "PlatformHub.Section.PaymentMerchantSummary", false),
                    new WeixinPlatformSectionDefinition("orders", "PlatformHub.Section.PaymentOrders", "PlatformHub.Section.PaymentOrdersSummary", false),
                    new WeixinPlatformSectionDefinition("funds", "PlatformHub.Section.PaymentFunds", "PlatformHub.Section.PaymentFundsSummary", false)
                },
                ["WorkWeixin"] = new[]
                {
                    new WeixinPlatformSectionDefinition("enterprise", "PlatformHub.Section.WorkEnterprise", "PlatformHub.Section.WorkEnterpriseSummary", false),
                    new WeixinPlatformSectionDefinition("contacts", "PlatformHub.Section.WorkContacts", "PlatformHub.Section.WorkContactsSummary", false),
                    new WeixinPlatformSectionDefinition("messaging", "PlatformHub.Section.WorkMessaging", "PlatformHub.Section.WorkMessagingSummary", false)
                },
                ["OpenPlatform"] = new[]
                {
                    new WeixinPlatformSectionDefinition("component", "PlatformHub.Section.OpenComponent", "PlatformHub.Section.OpenComponentSummary", false),
                    new WeixinPlatformSectionDefinition("apps", "PlatformHub.Section.OpenApps", "PlatformHub.Section.OpenAppsSummary", false),
                    new WeixinPlatformSectionDefinition("authorization", "PlatformHub.Section.OpenAuthorization", "PlatformHub.Section.OpenAuthorizationSummary", false)
                }
            };

        public static WeixinPlatformHubDefinition Find(string key)
            => string.IsNullOrWhiteSpace(key)
                ? null
                : All.FirstOrDefault(z => string.Equals(z.Key, key.Trim(), StringComparison.OrdinalIgnoreCase));

        public static WeixinPlatformHubDefinition Require(string key)
            => Find(key) ?? throw new ArgumentException($"Unknown Weixin platform: {key}", nameof(key));

        public static IReadOnlyList<WeixinPlatformSectionDefinition> GetSections(string platformKey)
            => platformKey != null && SectionMap.TryGetValue(platformKey, out var sections)
                ? sections
                : Array.Empty<WeixinPlatformSectionDefinition>();

        public static string BuildUrl(WeixinPlatformHubDefinition definition, string uid = null)
            => BuildUrl(definition?.Key, null, uid);

        public static string BuildSectionUrl(
            WeixinPlatformHubDefinition definition,
            WeixinPlatformSectionDefinition section,
            string uid = null)
            => BuildUrl(definition?.Key, section?.Key, uid);

        private static string BuildUrl(string platformKey, string sectionKey, string uid)
        {
            var query = $"platform={Uri.EscapeDataString(platformKey ?? string.Empty)}";
            if (!string.IsNullOrWhiteSpace(sectionKey))
            {
                query += $"&section={Uri.EscapeDataString(sectionKey)}";
            }
            if (!string.IsNullOrWhiteSpace(uid))
            {
                query += $"&uid={Uri.EscapeDataString(uid)}";
            }
            return $"/Admin/WeixinManager/Platform?{query}";
        }
    }
}

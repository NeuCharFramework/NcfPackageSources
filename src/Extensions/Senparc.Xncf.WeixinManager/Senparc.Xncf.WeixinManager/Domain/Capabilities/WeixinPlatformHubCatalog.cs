/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinPlatformHubCatalog.cs
    File description: Shared platform hub definitions for WeixinManager.

    Created by: Senparc - 20261224

    Modified by: Senparc - 20261225
    Change description: Add operator workflow sections for all Weixin platform contexts.

    Modified by: Senparc - 20261231
    Change description: v1.1.2-preview.12 Add commerce, logistics, meetings and cloud hub sections.

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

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
        string Page)
    {
        public bool IsImplemented => !string.IsNullOrEmpty(Page);
    }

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
                    true),
                new WeixinPlatformHubDefinition(
                    WeixinPlatformKind.Payment,
                    "Payment",
                    "fa fa-credit-card",
                    PlatformType.TenPayV3,
                    "PlatformHub.PaymentSummary",
                    "PlatformHub.PaymentScope",
                    true),
                new WeixinPlatformHubDefinition(
                    WeixinPlatformKind.WorkWeixin,
                    "WorkWeixin",
                    "fa fa-building",
                    PlatformType.Work,
                    "PlatformHub.WorkWeixinSummary",
                    "PlatformHub.WorkWeixinScope",
                    true),
                new WeixinPlatformHubDefinition(
                    WeixinPlatformKind.OpenPlatform,
                    "OpenPlatform",
                    "fa fa-sitemap",
                    PlatformType.Open,
                    "PlatformHub.OpenPlatformSummary",
                    "PlatformHub.OpenPlatformScope",
                    true)
            };

        private static readonly IReadOnlyDictionary<string, IReadOnlyList<WeixinPlatformSectionDefinition>> SectionMap =
            new Dictionary<string, IReadOnlyList<WeixinPlatformSectionDefinition>>(StringComparer.OrdinalIgnoreCase)
            {
                ["OfficialAccount"] = new[]
                {
                    new WeixinPlatformSectionDefinition("accounts", "PlatformHub.Section.OfficialAccounts", "PlatformHub.Section.OfficialAccountsSummary", "MpAccount"),
                    new WeixinPlatformSectionDefinition("content", "PlatformHub.Section.OfficialContent", "PlatformHub.Section.OfficialContentSummary", "Article"),
                    new WeixinPlatformSectionDefinition("audience", "PlatformHub.Section.OfficialAudience", "PlatformHub.Section.OfficialAudienceSummary", "WeixinUser"),
                    new WeixinPlatformSectionDefinition("blacklist", "Hub.Blacklist", "Hub.BlacklistHint", "Blacklist"),
                    new WeixinPlatformSectionDefinition("engagement", "PlatformHub.Section.OfficialEngagement", "PlatformHub.Section.OfficialEngagementSummary", "Operations"),
                    new WeixinPlatformSectionDefinition("analytics", "PlatformHub.Section.OfficialAnalytics", "PlatformHub.Section.OfficialAnalyticsSummary", "Analytics"),
                    new WeixinPlatformSectionDefinition("draft", "Area.WeixinManager.Draft", "Area.WeixinManager.DraftHint", "Draft"),
                    new WeixinPlatformSectionDefinition("media", "Media.Title", "Media.TitleHint", "Media"),
                    new WeixinPlatformSectionDefinition("menu", "Area.WeixinManager.Menu", "Area.WeixinManager.MenuHint", "Menu"),
                    new WeixinPlatformSectionDefinition("oauth", "Area.WeixinManager.OAuth", "Area.WeixinManager.OAuthHint", "OAuth"),
                    new WeixinPlatformSectionDefinition("customerservice", "CustomerService.Title", "CustomerService.TitleHint", "CustomerService"),
                    new WeixinPlatformSectionDefinition("messagehandler", "MessageHandler.Title", "MessageHandler.TitleHint", "MessageHandler"),
                    new WeixinPlatformSectionDefinition("comments", "Hub.Comments", "Hub.CommentsHint", "Comments"),
                    new WeixinPlatformSectionDefinition("unifieduser", "Hub.Identity", "Hub.IdentityHint", "UnifiedUser"),
                    new WeixinPlatformSectionDefinition("semantic", "Hub.Semantic", "Hub.SemanticHint", "Semantic"),
                    new WeixinPlatformSectionDefinition("commerce", "Hub.MpCommerce", "Hub.MpCommerceHint", "MpCommerce"),
                    new WeixinPlatformSectionDefinition("records", "Article.PublishRecords", "Article.PublishRecordsHint", "Article/PublishRecords")
                },
                ["MiniProgram"] = new[]
                {
                    new WeixinPlatformSectionDefinition("accounts", "PlatformHub.Section.MiniAccounts", "PlatformHub.Section.MiniAccountsSummary", "MiniProgram/Diagnostics"),
                    new WeixinPlatformSectionDefinition("versions", "PlatformHub.Section.MiniVersions", "PlatformHub.Section.MiniVersionsSummary", "MiniProgram/Releases"),
                    new WeixinPlatformSectionDefinition("operations", "PlatformHub.Section.MiniOperations", "PlatformHub.Section.MiniOperationsSummary", "MiniProgram/Subscriptions"),
                    new WeixinPlatformSectionDefinition("testers", "MiniProgram.TesterTitle", "MiniProgram.TesterTitleHint", "MiniProgram/Testers"),
                    new WeixinPlatformSectionDefinition("links", "Hub.Links", "Hub.LinksHint", "MiniProgram/Links"),
                    new WeixinPlatformSectionDefinition("analytics", "MiniProgram.Analytics", "MiniProgram.AnalyticsHint", "MiniProgram/Analytics"),
                    new WeixinPlatformSectionDefinition("logistics", "Hub.Logistics", "Hub.LogisticsHint", "MiniProgram/Logistics")
                },
                ["Payment"] = new[]
                {
                    new WeixinPlatformSectionDefinition("merchant", "PlatformHub.Section.PaymentMerchant", "PlatformHub.Section.PaymentMerchantSummary", "Payment/MerchantDiagnostics"),
                    new WeixinPlatformSectionDefinition("orders", "PlatformHub.Section.PaymentOrders", "PlatformHub.Section.PaymentOrdersSummary", "Payment/Orders"),
                    new WeixinPlatformSectionDefinition("funds", "PlatformHub.Section.PaymentFunds", "PlatformHub.Section.PaymentFundsSummary", "Payment/Bills"),
                    new WeixinPlatformSectionDefinition("apiv3", "Hub.V3", "Hub.V3Hint", "Payment/ApiV3"),
                    new WeixinPlatformSectionDefinition("refunds", "Payment.RefundManagement", "Payment.RefundManagementHint", "Payment/Refunds"),
                    new WeixinPlatformSectionDefinition("queries", "Payment.AdvancedQueries", "Payment.AdvancedQueriesHint", "Payment/Queries")
                },
                ["WorkWeixin"] = new[]
                {
                    new WeixinPlatformSectionDefinition("enterprise", "PlatformHub.Section.WorkEnterprise", "PlatformHub.Section.WorkEnterpriseSummary", "WorkWeixin/Diagnostics"),
                    new WeixinPlatformSectionDefinition("contacts", "PlatformHub.Section.WorkContacts", "PlatformHub.Section.WorkContactsSummary", "WorkWeixin/Inventory"),
                    new WeixinPlatformSectionDefinition("messaging", "PlatformHub.Section.WorkMessaging", "PlatformHub.Section.WorkMessagingSummary", "WorkWeixin/Messaging"),
                    new WeixinPlatformSectionDefinition("customertags", "Hub.Tags", "Hub.TagsHint", "WorkWeixin/CustomerTags"),
                    new WeixinPlatformSectionDefinition("customerservice", "CustomerService.Title", "CustomerService.TitleHint", "WorkWeixin/CustomerService"),
                    new WeixinPlatformSectionDefinition("media", "Work.Media", "Work.MediaHint", "WorkWeixin/Media"),
                    new WeixinPlatformSectionDefinition("meetings", "Hub.Meetings", "Hub.MeetingsHint", "WorkWeixin/Meetings")
                },
                ["OpenPlatform"] = new[]
                {
                    new WeixinPlatformSectionDefinition("component", "PlatformHub.Section.OpenComponent", "PlatformHub.Section.OpenComponentSummary", "OpenPlatform/Diagnostics"),
                    new WeixinPlatformSectionDefinition("apps", "Hub.Templates", "Hub.TemplatesHint", "OpenPlatform/CodeTemplates"),
                    new WeixinPlatformSectionDefinition("authorization", "PlatformHub.Section.OpenAuthorization", "PlatformHub.Section.OpenAuthorizationSummary", "OpenPlatform/Authorization"),
                    new WeixinPlatformSectionDefinition("cloud", "Hub.Cloud", "Hub.CloudHint", "OpenPlatform/Cloud")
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
            string uid = null, int accountId = 0)
        {
            if (definition == null || section == null || !GetSections(definition.Key).Contains(section))
                throw new ArgumentException("Invalid Weixin platform section.", nameof(section));
            var url = $"/Admin/WeixinManager/{section.Page}?uid={Uri.EscapeDataString(uid ?? string.Empty)}";
            // Delegated releases and testers require a component account, not the direct WxOpen ID.
            if (accountId <= 0 || section.Page is "MiniProgram/Releases" or "MiniProgram/Testers" or "MpAccount" or "UnifiedUser")
                return url;
            return url + (section.Page is "WeixinUser" or "Blacklist" ? "&mpId=" : "&accountId=") + accountId;
        }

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

/*----------------------------------------------------------------
    Copyright (C) 2027 Senparc

    File name: WeixinCapabilityCatalog.cs
    File description: Capability matrix of the Senparc.Weixin APIs referenced by WeixinManager

    Created by: Senparc - 20261217

    Modified by: Senparc - 20261217
    Change description: v1.1.0-preview.6 Add Weixin capability matrix and token health diagnostics

    Modified by: Senparc - 20261218
    Change description: v1.1.0-preview.8 Add Weixin menu and page navigation management.

    Modified by: Senparc - 20261231
    Change description: v1.1.2-preview.11 Track partial coverage and supplemental SDK classes.

    Modified by: Senparc - 20261231
    Change description: v1.1.2-preview.12 Track the new platform workflows and their destinations.

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Senparc.Weixin.MP.AdvancedAPIs;
using Senparc.Weixin.MP.AdvancedAPIs.Semantic;
using Senparc.Weixin.TenPayV3.Apis.BasePay;
using Senparc.Weixin.TenPayV3.Apis;

namespace Senparc.Xncf.WeixinManager.Domain.Capabilities
{
    public enum WeixinPlatformKind
    {
        OfficialAccount,
        MiniProgram,
        Payment,
        WorkWeixin,
        OpenPlatform
    }

    public enum WeixinRiskLevel
    {
        Low,
        Medium,
        High
    }

    public enum WeixinImplementationStatus
    {
        Planned,
        Partial,
        Implemented,
        /// <summary>The referenced SDK packages do not expose the capability; it is shown as unsupported.</summary>
        SdkGap
    }

    /// <summary>One Senparc.Weixin API class and how far WeixinManager covers it.</summary>
    public sealed record WeixinCapabilityEntry(
        WeixinPlatformKind Platform,
        string ApiClass,
        string Category,
        int MethodCount,
        WeixinRiskLevel Risk,
        WeixinImplementationStatus Status = WeixinImplementationStatus.Planned,
        string Note = null)
    {
        public string Page { get; init; }
    }

    public sealed record WeixinPlatformSummary(
        WeixinPlatformKind Platform, int ApiClasses, int Methods, int Delivered, int Gaps)
    {
        public int Partial { get; init; }
        public int Planned => ApiClasses - Delivered - Partial;
    }

    public static class WeixinCapabilityCatalog
    {
        private static readonly Dictionary<string, string> Workspaces = new()
        {
            [Key(WeixinPlatformKind.OfficialAccount, "OpenAPIs.OpenApi")] = "TokenHealth",
            [Key(WeixinPlatformKind.MiniProgram, "OpenAPIs.OpenApi")] = "TokenHealth",
            [Key(WeixinPlatformKind.OpenPlatform, "ComponentAPIs.ComponentOpenApi")] = "TokenHealth",
            [Key(WeixinPlatformKind.OfficialAccount, "CommonAPIs.CommonApi")] = "Menu",
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.AnalysisApi")] = "Analytics",
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.CommentApi")] = "Comments",
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.CustomApi")] = "CustomerService",
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.GroupMessageApi")] = "Operations",
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.MediaApi")] = "Media",
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.OAuthApi")] = "OAuth",
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.QrCodeApi")] = "Operations",
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.TemplateApi")] = "Operations",
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.Draft.DraftApi")] = "Draft",
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.FreePublish.FreePublishApi")] = "Article/PublishRecords",
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.UserApi")] = "WeixinUser",
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.CustomServiceApi")] = "CustomerService",
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.UrlApi")] = "OAuth",
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.UserTagApi")] = "WeixinUser",
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.CardApi")] = "MpCommerce",
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.InvoiceApi")] = "MpCommerce",
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.AutoReplyApi")] = "Operations",
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.GroupsApi")] = "MpCommerce",
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.ExpressApi")] = "MpCommerce",
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.PoiApi")] = "MpCommerce",
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.WiFiApi")] = "MpCommerce",
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.ScanApi")] = "MpCommerce",
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.ShakeAroundApi")] = "MpCommerce",
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.NewTmpl.NewTmplApi")] = "Operations",
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.MerChant.OrderApi")] = "MpCommerce",
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.MerChant.ProductApi")] = "MpCommerce",
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.WxaApi")] = "MpCommerce",
            [Key(WeixinPlatformKind.WorkWeixin, "CommonAPIs.CommonApi")] = "WorkWeixin/Diagnostics",
            [Key(WeixinPlatformKind.WorkWeixin, "AdvancedAPIs.MailListApi")] = "WorkWeixin/Inventory",
            [Key(WeixinPlatformKind.WorkWeixin, "AdvancedAPIs.AppApi")] = "WorkWeixin/Diagnostics",
            [Key(WeixinPlatformKind.WorkWeixin, "AdvancedAPIs.ExternalApi")] = "WorkWeixin/Inventory",
            [Key(WeixinPlatformKind.WorkWeixin, "AdvancedAPIs.MassApi")] = "WorkWeixin/Messaging",
            [Key(WeixinPlatformKind.WorkWeixin, "AdvancedAPIs.MediaApi")] = "WorkWeixin/Media",
            [Key(WeixinPlatformKind.WorkWeixin, "AdvancedAPIs.CustomerTag.CustomerTagApi")] = "WorkWeixin/CustomerTags",
            [Key(WeixinPlatformKind.WorkWeixin, "AdvancedAPIs.WeChatCustomerService.WeChatCustomerServiceApi")] = "WorkWeixin/CustomerService",
            [Key(WeixinPlatformKind.WorkWeixin, "AdvancedAPIs.Meeting.MeetingApi")] = "WorkWeixin/Meetings",
            [Key(WeixinPlatformKind.WorkWeixin, "AdvancedAPIs.MeetingRoom.MeetingRoomApi")] = "WorkWeixin/Meetings",
            [Key(WeixinPlatformKind.MiniProgram, "AdvancedAPIs.Operation.OperationApi")] = "MiniProgram/Diagnostics",
            [Key(WeixinPlatformKind.MiniProgram, "AdvancedAPIs.DataCube.DataCubeApi")] = "MiniProgram/Analytics",
            [Key(WeixinPlatformKind.OpenPlatform, "WxaAPIs.NewTmpl.NewTmplApi")] = "MiniProgram/Subscriptions",
            [Key(WeixinPlatformKind.MiniProgram, "AdvancedAPIs.MessageApi")] = "MiniProgram/Subscriptions",
            [Key(WeixinPlatformKind.MiniProgram, "AdvancedAPIs.UrlSchemeApi")] = "MiniProgram/Links",
            [Key(WeixinPlatformKind.MiniProgram, "AdvancedAPIs.WxApp.UrlLinkApi")] = "MiniProgram/Links",
            [Key(WeixinPlatformKind.MiniProgram, "AdvancedAPIs.WxApp.ShortLinkApi")] = "MiniProgram/Links",
            [Key(WeixinPlatformKind.MiniProgram, "AdvancedAPIs.ExpressApi")] = "MiniProgram/Logistics",
            [Key(WeixinPlatformKind.MiniProgram, "AdvancedAPIs.WeixinExpress.WeixinExpressApi")] = "MiniProgram/Logistics",
            [Key(WeixinPlatformKind.MiniProgram, "AdvancedAPIs.Delivery.DeliveryApi")] = "MiniProgram/Logistics",
            [Key(WeixinPlatformKind.OpenPlatform, "ComponentAPIs.ComponentApi")] = "OpenPlatform/Authorization",
            [Key(WeixinPlatformKind.OpenPlatform, "WxaAPIs.CodeApi")] = "MiniProgram/Releases",
            [Key(WeixinPlatformKind.OpenPlatform, "WxaAPIs.DomainApi")] = "OpenPlatform/Diagnostics",
            [Key(WeixinPlatformKind.OpenPlatform, "WxaAPIs.IcpApi")] = "OpenPlatform/Diagnostics",
            [Key(WeixinPlatformKind.OpenPlatform, "WxaAPIs.CodeTemplateApi")] = "OpenPlatform/CodeTemplates",
            [Key(WeixinPlatformKind.OpenPlatform, "WxaAPIs.TesterApi")] = "MiniProgram/Testers",
            [Key(WeixinPlatformKind.OpenPlatform, "WxaAPIs.CloudBaseApi")] = "OpenPlatform/Cloud",
            [Key(WeixinPlatformKind.OpenPlatform, "WxaAPIs.CloudRunApi")] = "OpenPlatform/Cloud",
            [Key(WeixinPlatformKind.Payment, "V3.TenPayV3")] = "Payment/Orders",
        };

        /// <summary>Confirmed gaps between the requested scope and the referenced packages.</summary>
        private static readonly WeixinCapabilityEntry[] Gaps = Array.Empty<WeixinCapabilityEntry>();

        public static IReadOnlyList<WeixinCapabilityEntry> All { get; } = Build();

        public static IReadOnlyList<WeixinPlatformSummary> Summarize()
            => Enum.GetValues(typeof(WeixinPlatformKind)).Cast<WeixinPlatformKind>()
                .Select(p =>
                {
                    var items = All.Where(z => z.Platform == p).ToList();
                    return new WeixinPlatformSummary(p, items.Count(z => z.Status != WeixinImplementationStatus.SdkGap),
                        items.Sum(z => z.MethodCount),
                        items.Count(z => z.Status == WeixinImplementationStatus.Implemented),
                        items.Count(z => z.Status == WeixinImplementationStatus.SdkGap))
                    {
                        Partial = items.Count(z => z.Status == WeixinImplementationStatus.Partial)
                    };
                }).ToList();

        public static IEnumerable<WeixinCapabilityEntry> Query(
            WeixinPlatformKind? platform, string keyword, WeixinImplementationStatus? status, WeixinRiskLevel? risk)
        {
            var query = All.AsEnumerable();
            if (platform.HasValue) query = query.Where(z => z.Platform == platform.Value);
            if (status.HasValue) query = query.Where(z => z.Status == status.Value);
            if (risk.HasValue) query = query.Where(z => z.Risk == risk.Value);
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var k = keyword.Trim();
                query = query.Where(z => z.ApiClass.Contains(k, StringComparison.OrdinalIgnoreCase)
                    || z.Category.Contains(k, StringComparison.OrdinalIgnoreCase)
                    || z.Page?.Contains(k, StringComparison.OrdinalIgnoreCase) == true);
            }
            return query;
        }

        private static string Key(WeixinPlatformKind platform, string apiClass) => $"{platform}:{apiClass}";

        private static IReadOnlyList<WeixinCapabilityEntry> Build()
        {
            var seed = WeixinCapabilitySeed.Entries.Select(e =>
                Workspaces.TryGetValue(Key(e.Platform, e.ApiClass), out var page)
                    ? e with { Status = WeixinImplementationStatus.Partial, Page = page } : e);
            // These classes were not included in the original XML documentation snapshot.
            return seed
                .Append(Supplement(WeixinPlatformKind.OfficialAccount, typeof(SemanticApi), "Semantic", WeixinRiskLevel.Medium) with { Page = "Semantic" })
                .Append(Supplement(WeixinPlatformKind.Payment, typeof(BasePayApis), "BasePay", WeixinRiskLevel.High) with { Page = "Payment/ApiV3" })
                .Concat(Gaps)
                .OrderBy(z => z.Platform).ThenBy(z => z.ApiClass, StringComparer.Ordinal).ToList();
        }

        private static WeixinCapabilityEntry Supplement(WeixinPlatformKind platform, Type type, string category, WeixinRiskLevel risk)
        {
            var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(method => !method.IsSpecialName)
                .Select(method => method.Name.EndsWith("Async", StringComparison.Ordinal) ? method.Name[..^5] : method.Name)
                .Distinct().Count();
            return new(platform, type.FullName, category, methods, risk, WeixinImplementationStatus.Partial);
        }
    }
}

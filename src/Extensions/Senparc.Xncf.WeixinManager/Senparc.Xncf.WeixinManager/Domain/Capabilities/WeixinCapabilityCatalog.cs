/*----------------------------------------------------------------
    Copyright (C) 2026 Senparc

    File name: WeixinCapabilityCatalog.cs
    File description: Capability matrix of the Senparc.Weixin APIs referenced by WeixinManager

    Created by: Senparc - 20261217

    Modified by: Senparc - 20261217
    Change description: v1.1.0-preview.6 Add Weixin capability matrix and token health diagnostics

    Modified by: Senparc - 20261218
    Change description: v1.1.0-preview.8 Add Weixin menu and page navigation management.

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Linq;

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
        string Note = null);

    public sealed record WeixinPlatformSummary(
        WeixinPlatformKind Platform, int ApiClasses, int Methods, int Delivered, int Gaps);

    public static class WeixinCapabilityCatalog
    {
        // Delivered slices; keyed by "{Platform}:{ApiClass}".
        private static readonly Dictionary<string, WeixinImplementationStatus> Delivered = new()
        {
            [Key(WeixinPlatformKind.OfficialAccount, "CommonAPIs.CommonApi")] = WeixinImplementationStatus.Partial,
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.AnalysisApi")] = WeixinImplementationStatus.Partial,
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.CommentApi")] = WeixinImplementationStatus.Partial,
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.CustomApi")] = WeixinImplementationStatus.Partial,
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.GroupMessageApi")] = WeixinImplementationStatus.Partial,
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.MediaApi")] = WeixinImplementationStatus.Partial,
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.Draft.DraftApi")] = WeixinImplementationStatus.Partial,
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.FreePublish.FreePublishApi")] = WeixinImplementationStatus.Partial,
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.UserApi")] = WeixinImplementationStatus.Partial,
            [Key(WeixinPlatformKind.OfficialAccount, "AdvancedAPIs.UserTagApi")] = WeixinImplementationStatus.Partial,
            [Key(WeixinPlatformKind.WorkWeixin, "CommonAPIs.CommonApi")] = WeixinImplementationStatus.Partial,
            [Key(WeixinPlatformKind.WorkWeixin, "AdvancedAPIs.MailListApi")] = WeixinImplementationStatus.Partial,
            [Key(WeixinPlatformKind.WorkWeixin, "AdvancedAPIs.AppApi")] = WeixinImplementationStatus.Partial,
            [Key(WeixinPlatformKind.WorkWeixin, "AdvancedAPIs.MassApi")] = WeixinImplementationStatus.Partial,
            [Key(WeixinPlatformKind.WorkWeixin, "AdvancedAPIs.MediaApi")] = WeixinImplementationStatus.Partial,
            [Key(WeixinPlatformKind.WorkWeixin, "AdvancedAPIs.CustomerTag.CustomerTagApi")] = WeixinImplementationStatus.Partial,
            [Key(WeixinPlatformKind.WorkWeixin, "AdvancedAPIs.WeChatCustomerService.WeChatCustomerServiceApi")] = WeixinImplementationStatus.Partial,
            [Key(WeixinPlatformKind.MiniProgram, "AdvancedAPIs.Operation.OperationApi")] = WeixinImplementationStatus.Partial,
            [Key(WeixinPlatformKind.MiniProgram, "AdvancedAPIs.DataCube.DataCubeApi")] = WeixinImplementationStatus.Partial,
            [Key(WeixinPlatformKind.OpenPlatform, "WxaAPIs.NewTmpl.NewTmplApi")] = WeixinImplementationStatus.Partial,
            [Key(WeixinPlatformKind.MiniProgram, "AdvancedAPIs.MessageApi")] = WeixinImplementationStatus.Partial,
            [Key(WeixinPlatformKind.MiniProgram, "AdvancedAPIs.UrlSchemeApi")] = WeixinImplementationStatus.Partial,
            [Key(WeixinPlatformKind.MiniProgram, "AdvancedAPIs.WxApp.UrlLinkApi")] = WeixinImplementationStatus.Partial,
            [Key(WeixinPlatformKind.MiniProgram, "AdvancedAPIs.WxApp.ShortLinkApi")] = WeixinImplementationStatus.Partial,
            [Key(WeixinPlatformKind.OpenPlatform, "ComponentAPIs.ComponentApi")] = WeixinImplementationStatus.Partial,
            [Key(WeixinPlatformKind.OpenPlatform, "WxaAPIs.CodeApi")] = WeixinImplementationStatus.Partial,
            [Key(WeixinPlatformKind.OpenPlatform, "WxaAPIs.CodeTemplateApi")] = WeixinImplementationStatus.Partial,
            [Key(WeixinPlatformKind.OpenPlatform, "WxaAPIs.TesterApi")] = WeixinImplementationStatus.Partial,
            [Key(WeixinPlatformKind.Payment, "V3.TenPayV3")] = WeixinImplementationStatus.Partial,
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
                        items.Count(z => z.Status == WeixinImplementationStatus.SdkGap));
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
                    || z.Category.Contains(k, StringComparison.OrdinalIgnoreCase));
            }
            return query;
        }

        private static string Key(WeixinPlatformKind platform, string apiClass) => $"{platform}:{apiClass}";

        private static IReadOnlyList<WeixinCapabilityEntry> Build()
        {
            var seed = WeixinCapabilitySeed.Entries.Select(e =>
                Delivered.TryGetValue(Key(e.Platform, e.ApiClass), out var status) ? e with { Status = status } : e);
            return seed.Concat(Gaps)
                .OrderBy(z => z.Platform).ThenBy(z => z.ApiClass, StringComparer.Ordinal).ToList();
        }
    }
}

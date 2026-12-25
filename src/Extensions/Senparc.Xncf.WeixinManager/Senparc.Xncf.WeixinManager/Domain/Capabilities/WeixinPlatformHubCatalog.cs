/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinPlatformHubCatalog.cs
    File description: Shared platform hub definitions for WeixinManager.

    Created by: Senparc - 20261224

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

        public static WeixinPlatformHubDefinition Find(string key)
            => string.IsNullOrWhiteSpace(key)
                ? null
                : All.FirstOrDefault(z => string.Equals(z.Key, key.Trim(), StringComparison.OrdinalIgnoreCase));

        public static WeixinPlatformHubDefinition Require(string key)
            => Find(key) ?? throw new ArgumentException($"Unknown Weixin platform: {key}", nameof(key));

        public static string BuildUrl(WeixinPlatformHubDefinition definition)
            => $"/Admin/WeixinManager/Platform?platform={Uri.EscapeDataString(definition.Key)}";
    }
}

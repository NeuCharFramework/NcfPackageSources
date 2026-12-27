/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: Register.Areas.cs
    File description: Registers the Senparc.Xncf.WeixinManager module services.

    Created by: Senparc - 20250712

    Modified by: Senparc - 20261218
    Change description: v1.1.0-preview.8 Add Weixin menu and page navigation management.

----------------------------------------------------------------*/

﻿/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: Register.Areas.cs
    File description: Register.Areas related implementation

    Created by: Senparc - 20250712

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20260717
    Change description: v0.23.0-preview3 Updated module behavior and related support.

    Modified by: Senparc - 20260729
    Change description: v0.23.1-preview4 Updated module behavior and related support.

    Modified by: Senparc - 20261005
    Change description: v0.24.9 0.24.9 Merge branch 'Developer-MAF-V3-Spark' of https://github.com/NeuCharFramework/NcfPackageSources into Developer-MAF-V3-Spark

    Modified by: Senparc - 20261103
    Change description: v0.24.16 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.25.1 Localized Weixin account and administration surfaces

    Modified by: Senparc - 20261127
    Change description: v0.25.1.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261216
    Change description: v1.1.0-preview.5 Add Weixin platform account administration pages

    Modified by: Senparc - 20261225
    Change description: Register multi-level menus for all Weixin platform workbenches.

    Modified by: Senparc - 20261227
    Change description: Add official-account comment management navigation.

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Senparc.CO2NET.ApiBind;
using Senparc.CO2NET.Utilities;
using Senparc.CO2NET.WebApi.WebApiEngines;
using Senparc.Ncf.Core.Areas;
using Senparc.Ncf.Core.Models.DataBaseModel;
using Senparc.Xncf.WeixinManager.Domain.Capabilities;

namespace Senparc.Xncf.WeixinManager
{
    public partial class Register : IAreaRegister //register the XNCF page interface (optional)
    {
        #region Legacy section

        /// <summary>Gets the WeixinManager administration home URL.</summary>
        public string HomeUrl => "/Admin/WeixinManager/Index";

        /// <summary>Gets the legacy flat WeixinManager administration menu entries.</summary>
        public List<AreaPageMenuItem> AreaPageMenuItems => new List<AreaPageMenuItem>()
        {
            new AreaPageMenuItem("weixin-home", GetAreaUrl("/Admin/WeixinManager/Index"), WeixinManagerResource.Get("Area.Home", "首页"), "fa fa-laptop", null, MenuType.菜单),
            new AreaPageMenuItem("weixin-platform-hub", GetAreaUrl("/Admin/WeixinManager/Platform"), WeixinManagerResource.Get("Area.WeixinManager.Platforms", "微信平台中心"), "fa fa-weixin", null, MenuType.菜单),
            new AreaPageMenuItem("weixin-settings", GetAreaUrl("/Admin/WeixinManager/Settings"), WeixinManagerResource.Get("Settings.Title", "微信统一配置"), "fa fa-cog", null, MenuType.菜单),
            new AreaPageMenuItem("weixin-token-health", GetAreaUrl("/Admin/WeixinManager/TokenHealth"), WeixinManagerResource.Get("Area.TokenHealth", "Token 健康"), "fa fa-heartbeat", null, MenuType.菜单),
            new AreaPageMenuItem("weixin-capabilities", GetAreaUrl("/Admin/WeixinManager/Capabilities"), WeixinManagerResource.Get("Area.Capabilities", "能力矩阵"), "fa fa-th-list", null, MenuType.菜单),
            new AreaPageMenuItem("weixin-audit", GetAreaUrl("/Admin/WeixinManager/Audit"), WeixinManagerResource.Get("Audit.Title", "操作审计"), "fa fa-history", null, MenuType.菜单),
            new AreaPageMenuItem("weixin-personal-bot", GetAreaUrl("/Admin/WeixinManager/WeixinClaw"), WeixinManagerResource.Get("Frontend.WeixinManager.PersonalWeChatBotAlternate", "个人微信 Bot"), "fa fa-wechat", null, MenuType.菜单),
            new AreaPageMenuItem("weixin-api-docs", GetAreaUrl("/swagger"), WeixinManagerResource.Get("Area.ApiDocumentation", "Web API 文档"), "fa fa-file-code-o", null, MenuType.菜单),
            new AreaPageMenuItem("weixin-official-account", GetAreaUrl("/Admin/WeixinManager/MpAccount"), WeixinManagerResource.Get("Area.WeixinManager.OfficialAccounts", "公众号管理"), "fa fa-comments", null, MenuType.菜单),
            new AreaPageMenuItem("weixin-user", GetAreaUrl("/Admin/WeixinManager/WeixinUser"), WeixinManagerResource.Get("Area.WeixinManager.Users", "用户管理"), "fa fa-users", null, MenuType.菜单),
            new AreaPageMenuItem("weixin-oauth", GetAreaUrl("/Admin/WeixinManager/OAuth"), WeixinManagerResource.Get("Area.WeixinManager.OAuth", "网页授权"), "fa fa-sign-in", null, MenuType.菜单),
            new AreaPageMenuItem("weixin-menu", GetAreaUrl("/Admin/WeixinManager/Menu"), WeixinManagerResource.Get("Area.WeixinManager.Menu", "自定义菜单"), "fa fa-bars", null, MenuType.菜单),
            new AreaPageMenuItem("weixin-draft", GetAreaUrl("/Admin/WeixinManager/Draft"), WeixinManagerResource.Get("Area.WeixinManager.Draft", "草稿箱"), "fa fa-newspaper-o", null, MenuType.菜单),
            new AreaPageMenuItem("weixin-article", GetAreaUrl("/Admin/WeixinManager/Article"), WeixinManagerResource.Get("Area.WeixinManager.Articles", "文章管理"), "fa fa-file-text-o", null, MenuType.菜单),
            new AreaPageMenuItem("weixin-article-publish-records", GetAreaUrl("/Admin/WeixinManager/Article/PublishRecords"), WeixinManagerResource.Get("Article.PublishRecords", "发布记录"), "fa fa-history", null, MenuType.菜单),
            new AreaPageMenuItem("weixin-media", GetAreaUrl("/Admin/WeixinManager/Media"), WeixinManagerResource.Get("Media.Title", "素材库"), "fa fa-picture-o", null, MenuType.菜单),
            new AreaPageMenuItem("weixin-operations", GetAreaUrl("/Admin/WeixinManager/Operations"), WeixinManagerResource.Get("Area.WeixinManager.Operations", "运营中心"), "fa fa-tasks", null, MenuType.菜单),
            new AreaPageMenuItem("weixin-comments", GetAreaUrl("/Admin/WeixinManager/Comments"), "公众号评论管理", "fa fa-commenting", null, MenuType.菜单),
            new AreaPageMenuItem("weixin-customer-service", GetAreaUrl("/Admin/WeixinManager/CustomerService"), WeixinManagerResource.Get("CustomerService.Title", "客服管理"), "fa fa-comments", null, MenuType.菜单),
            new AreaPageMenuItem("weixin-message-handler", GetAreaUrl("/Admin/WeixinManager/MessageHandler"), WeixinManagerResource.Get("MessageHandler.Title", "消息处理器"), "fa fa-code-fork", null, MenuType.菜单)
        };

        /// <summary>
        /// Gets the hierarchical WeixinManager administration menu. The flat
        /// <see cref="AreaPageMenuItems"/> property remains available for legacy consumers.
        /// </summary>
        public IReadOnlyList<AreaPageMenuItem> AreaPageMenuTree => new List<AreaPageMenuItem>
        {
            MenuItem("weixin-home", GetAreaUrl("/Admin/WeixinManager/Index"), WeixinManagerResource.Get("Area.Home", "首页"), "fa fa-laptop"),
            MenuItem("weixin-settings", GetAreaUrl("/Admin/WeixinManager/Settings"), WeixinManagerResource.Get("Settings.Title", "微信统一配置"), "fa fa-cog"),
            new AreaPageMenuItem(null, WeixinManagerResource.Get("Area.WeixinManager.Platforms", "微信平台中心"), "fa fa-weixin")
            {
                Id = "weixin-platform-hub",
                Children = new List<AreaPageMenuItem>
                {
                    MenuItem("weixin-platform-overview", GetAreaUrl("/Admin/WeixinManager/Platform"), WeixinManagerResource.Get("PlatformHub.Overview", "平台总览"), "fa fa-th-large")
                }.Concat(WeixinPlatformHubCatalog.All.Select(BuildPlatformMenu)).ToList()
            },
            MenuItem("weixin-token-health", GetAreaUrl("/Admin/WeixinManager/TokenHealth"), WeixinManagerResource.Get("Area.TokenHealth", "Token 健康"), "fa fa-heartbeat"),
            MenuItem("weixin-capabilities", GetAreaUrl("/Admin/WeixinManager/Capabilities"), WeixinManagerResource.Get("Area.Capabilities", "能力矩阵"), "fa fa-th-list"),
            MenuItem("weixin-audit", GetAreaUrl("/Admin/WeixinManager/Audit"), WeixinManagerResource.Get("Audit.Title", "操作审计"), "fa fa-history"),
            MenuItem("weixin-personal-bot", GetAreaUrl("/Admin/WeixinManager/WeixinClaw"), WeixinManagerResource.Get("Frontend.WeixinManager.PersonalWeChatBotAlternate", "个人微信 Bot"), "fa fa-wechat"),
            new AreaPageMenuItem(null, WeixinManagerResource.Get("Area.WeixinManager.DevelopmentTools", "开发工具"), "fa fa-wrench")
            {
                Id = "weixin-development-tools",
                Children = new List<AreaPageMenuItem>
                {
                    MenuItem("weixin-api-docs", GetAreaUrl("/swagger"), WeixinManagerResource.Get("Area.ApiDocumentation", "Web API 文档"), "fa fa-file-code-o")
                }
            }
        };

        private AreaPageMenuItem BuildPlatformMenu(WeixinPlatformHubDefinition definition)
        {
            var children = WeixinPlatformHubCatalog.GetSections(definition.Key)
                .Select(section => BuildPlatformSectionMenu(definition, section))
                .ToList();
            if (definition.Kind == WeixinPlatformKind.OfficialAccount)
            {
                children.Add(MenuItem(
                    "weixin-platform-official-account-comments",
                    GetAreaUrl("/Admin/WeixinManager/Comments"),
                    "公众号评论管理",
                    "fa fa-commenting"));
            }

            return new AreaPageMenuItem(
                "weixin-platform-" + definition.Key,
                WeixinPlatformHubCatalog.BuildUrl(definition, Uid),
                WeixinManagerResource.Get($"Platform.{definition.Kind}", definition.Kind.ToString()),
                definition.Icon,
                null,
                MenuType.菜单)
            {
                Children = children
            };
        }

        private AreaPageMenuItem BuildPlatformSectionMenu(
            WeixinPlatformHubDefinition definition,
            WeixinPlatformSectionDefinition section)
        {
            var actualPath = definition.Kind == WeixinPlatformKind.OfficialAccount
                ? section.Key switch
                {
                    "accounts" => "/Admin/WeixinManager/MpAccount",
                    "content" => "/Admin/WeixinManager/Article",
                    "audience" => "/Admin/WeixinManager/WeixinUser",
                    "engagement" => "/Admin/WeixinManager/Operations",
                    "analytics" => "/Admin/WeixinManager/Analytics",
                    _ => null
                }
                : null;
            if (definition.Kind == WeixinPlatformKind.MiniProgram)
            {
                actualPath = section.Key switch
                {
                    "versions" => "/Admin/WeixinManager/MiniProgram/Releases",
                    "operations" => "/Admin/WeixinManager/MiniProgram/Subscriptions",
                    _ => "/Admin/WeixinManager/MiniProgram/Diagnostics"
                };
            }
            if (definition.Kind == WeixinPlatformKind.Payment &&
                string.Equals(section.Key, "merchant", StringComparison.OrdinalIgnoreCase))
            {
                actualPath = "/Admin/WeixinManager/Payment/MerchantDiagnostics";
            }
            if (definition.Kind == WeixinPlatformKind.Payment &&
                string.Equals(section.Key, "orders", StringComparison.OrdinalIgnoreCase))
            {
                actualPath = "/Admin/WeixinManager/Payment/Orders";
            }
            if (definition.Kind == WeixinPlatformKind.Payment &&
                string.Equals(section.Key, "funds", StringComparison.OrdinalIgnoreCase))
            {
                actualPath = "/Admin/WeixinManager/Payment/Bills";
            }
            if (definition.Kind == WeixinPlatformKind.OpenPlatform &&
                string.Equals(section.Key, "authorization", StringComparison.OrdinalIgnoreCase))
            {
                actualPath = "/Admin/WeixinManager/OpenPlatform/Authorization";
            }
            if (definition.Kind == WeixinPlatformKind.OpenPlatform &&
                string.Equals(section.Key, "apps", StringComparison.OrdinalIgnoreCase))
            {
                actualPath = "/Admin/WeixinManager/OpenPlatform/CodeTemplates";
            }
            if (definition.Kind == WeixinPlatformKind.WorkWeixin &&
                string.Equals(section.Key, "contacts", StringComparison.OrdinalIgnoreCase))
            {
                actualPath = "/Admin/WeixinManager/WorkWeixin/Inventory";
            }
            if (definition.Kind == WeixinPlatformKind.WorkWeixin &&
                string.Equals(section.Key, "messaging", StringComparison.OrdinalIgnoreCase))
            {
                actualPath = "/Admin/WeixinManager/WorkWeixin/Messaging";
            }
            var url = actualPath == null
                ? WeixinPlatformHubCatalog.BuildSectionUrl(definition, section, Uid)
                : GetAreaUrl(actualPath);
            return MenuItem(
                $"weixin-platform-{definition.Key}-{section.Key}",
                url,
                WeixinManagerResource.Get(section.TitleResourceKey, section.Key),
                "fa fa-angle-right");
        }

        private static AreaPageMenuItem MenuItem(string id, string url, string name, string icon)
        {
            return new AreaPageMenuItem(url, name, icon)
            {
                Id = id
            };
        }

        /// <summary>
        /// Configures dynamic API discovery and local-only API exposure for WeixinManager.
        /// </summary>
        /// <param name="builder">The MVC builder being configured.</param>
        /// <param name="env">The current host environment.</param>
        /// <returns>The configured MVC builder.</returns>
        public IMvcBuilder AuthorizeConfig(IMvcBuilder builder, IHostEnvironment env)
        {

            var services = builder.Services;
            //WebApiEngineExtensions.WebApiInitFinished = false;

            services.AddAndInitDynamicApi(builder, options =>
            {
                options.DefaultRequestMethod = CO2NET.WebApi.ApiRequestMethod.Get;
                options.DocXmlPath = ServerUtility.ContentRootMapPath("~/App_Data/ApiDocXml");
                options.BaseApiControllerType = null;
                options.CopyCustomAttributes = true;
                options.TaskCount = Environment.ProcessorCount * 4;
                // Detailed API logging can capture request parameters such as
                // app secrets and access tokens. Restrict it to development.
                options.ShowDetailApiLog = env.IsDevelopment();
                options.AdditionalAttributeFunc = null;
                // The generated SDK endpoints are not a public, authenticated API
                // surface. Keep them local-only unless a deployment explicitly
                // introduces a separate authentication and allow-list boundary.
                options.ForbiddenExternalAccess = true;
                options.UseLowerCaseApiName = Senparc.CO2NET.Config.SenparcSetting.UseLowerCaseApiName ?? false;
            });

            //var apiGroups = ApiBindInfoCollection.Instance.GetGroupedCollection();
            //var apiGouupsCount = apiGroups.Count();
            //Console.WriteLine();
            //Console.WriteLine($"apiGouupsCount:{apiGouupsCount}");
            //Console.WriteLine();
            //Senparc.Weixin.AspNet.WeixinRegister.AddMcpRouter(services);


            return builder;
        }

        #endregion
    }
}

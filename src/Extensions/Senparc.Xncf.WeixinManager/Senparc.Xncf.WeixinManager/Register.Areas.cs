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

namespace Senparc.Xncf.WeixinManager
{
    public partial class Register : IAreaRegister //register the XNCF page interface (optional)
    {
        #region Legacy section

        /// <summary>Gets the WeixinManager administration home URL.</summary>
        public string HomeUrl => "/Admin/WeixinManager/Index";

        /// <summary>Gets the WeixinManager administration menu entries.</summary>
        public List<AreaPageMenuItem> AreaPageMenuItems => new List<AreaPageMenuItem>() {
             new AreaPageMenuItem(GetAreaUrl("/Admin/WeixinManager/Index"), WeixinManagerResource.Get("Area.Home", "首页"),"fa fa-laptop"),
             new AreaPageMenuItem(GetAreaUrl("/swagger"), WeixinManagerResource.Get("Area.ApiDocumentation", "Web API Swagger"),"fa fa-file-code-o"),
             new AreaPageMenuItem(GetAreaUrl("/Admin/WeixinManager/MpAccount"), WeixinManagerResource.Get("Area.WeixinManager.OfficialAccounts", "公众号管理"),"fa fa-comments"),
             new AreaPageMenuItem(GetAreaUrl("/Admin/WeixinManager/Settings"), WeixinManagerResource.Get("Settings.Title", "微信统一配置"),"fa fa-cog"),
             new AreaPageMenuItem(GetAreaUrl("/Admin/WeixinManager/TokenHealth"), WeixinManagerResource.Get("Area.TokenHealth", "Token 健康"),"fa fa-heartbeat"),
             new AreaPageMenuItem(GetAreaUrl("/Admin/WeixinManager/Capabilities"), WeixinManagerResource.Get("Area.Capabilities", "能力矩阵"),"fa fa-th-list"),
             new AreaPageMenuItem(GetAreaUrl("/Admin/WeixinManager/Audit"), WeixinManagerResource.Get("Audit.Title", "操作审计"),"fa fa-history"),
             new AreaPageMenuItem(GetAreaUrl("/Admin/WeixinManager/WeixinClaw"), "个人微信 Bot","fa fa-wechat"),
             new AreaPageMenuItem(GetAreaUrl("/Admin/WeixinManager/WeixinUser"), WeixinManagerResource.Get("Area.WeixinManager.Users", "用户管理"),"fa fa-users"),
             new AreaPageMenuItem(GetAreaUrl("/Admin/WeixinManager/OAuth"), WeixinManagerResource.Get("Area.WeixinManager.OAuth", "网页授权"),"fa fa-sign-in"),
             new AreaPageMenuItem(GetAreaUrl("/Admin/WeixinManager/Menu"), WeixinManagerResource.Get("Area.WeixinManager.Menu", "自定义菜单"),"fa fa-bars"),
             new AreaPageMenuItem(GetAreaUrl("/Admin/WeixinManager/Draft"), WeixinManagerResource.Get("Area.WeixinManager.Draft", "草稿箱"),"fa fa-newspaper-o"),
             new AreaPageMenuItem(GetAreaUrl("/Admin/WeixinManager/Article"), WeixinManagerResource.Get("Area.WeixinManager.Articles", "文章管理"),"fa fa-file-text-o"),
        };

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

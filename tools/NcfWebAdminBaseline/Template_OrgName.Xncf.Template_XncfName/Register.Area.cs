/*----------------------------------------------------------------
    Copyright (C) 2026 Senparc

    File name: Register.Area.cs
    File description: Register.Area related implementation

    Created by: Senparc - 20200819

    Modified by: Senparc - 20261119
    Change description: v1.1.15 Localized XNCF Builder tools and template surfaces

    Modified by: Senparc - 20261124
    Change description: v1.1.15 Integrated localization, tooling, and runtime improvements across the module.

    Modified by: Senparc - 20261127
    Change description: v1.1.16 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261227
    Change description: v1.1.18 Extend Template_OrgName.Xncf.Template_XncfName capabilities and integration behavior.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Senparc.CO2NET.Trace;
using Senparc.Ncf.Core.Areas;
using Senparc.Ncf.Core.Config;
using System;
using Senparc.Ncf.XncfBase;
using System.Collections.Generic;
using System.IO;
using Microsoft.Extensions.Hosting;
using Senparc.Ncf.Shared.Abstractions.Pivot;

namespace Template_OrgName.Xncf.Template_XncfName
{
    public partial class Register : IAreaRegister, //register the XNCF page interface (optional)
                                    IXncfRazorRuntimeCompilation  //enable RazorPage runtime compilation
    {
        #region Legacy section

        public string HomeUrl => "/Admin/Template_XncfName/Index";

        public List<AreaPageMenuItem> AreaPageMenuItems => new List<AreaPageMenuItem>() {
                         new AreaPageMenuItem(GetAreaHomeUrl(), Template_XncfNameResource.Get("Area.Home"), "fa fa-laptop"),

                          new AreaPageMenuItem(GetAreaUrl($"/Admin/Template_XncfName/DatabaseSampleIndex"), Template_XncfNameResource.Get("Area.DatabaseListSample"), "fa fa-bookmark-o"),

                          new AreaPageMenuItem(GetAreaUrl($"/Admin/Template_XncfName/DatabaseSample"), Template_XncfNameResource.Get("Area.DatabaseSample"), "fa fa-bookmark-o")
        };

        /// <summary>
        /// Registers an optional module-owned virtual page. The Admin menu
        /// merges this page below the regular IAreaRegister entries.
        /// </summary>
        public IReadOnlyList<PivotPageRegistration> PivotPageRegistrations =>
            new[]
            {
                new PivotPageRegistration(
                    "overview",
                    Template_XncfNameResource.Get("Area.VirtualOverview", "Overview"),
                    "fa fa-th-large",
                    sortOrder: 100)
            };

        /// <summary>
        /// Registers the template Razor Pages area and emits the localized startup log.
        /// </summary>
        /// <param name="builder">The MVC builder being configured.</param>
        /// <param name="env">The host environment used by the area contract.</param>
        /// <returns>The configured MVC builder.</returns>
        public IMvcBuilder AuthorizeConfig(IMvcBuilder builder, IHostEnvironment env)
        {
            builder.AddRazorPagesOptions(options =>
            {
                //configure page permissions here
            });

            SenparcTrace.SendCustomLog(
                Template_XncfNameResource.Get("Area.StartupLog"),
                Template_XncfNameResource.Get("Area.RegisteredLog"));

            return builder;
        }

        #endregion

        #region Legacy section
        public string LibraryPath => Path.GetFullPath(Path.Combine(SiteConfig.WebRootPath, "..", "..", "Template_OrgName.Xncf.Template_XncfName"));
        #endregion
    }
}

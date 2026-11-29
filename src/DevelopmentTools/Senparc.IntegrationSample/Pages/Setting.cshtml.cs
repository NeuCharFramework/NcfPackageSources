/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: Setting.cshtml.cs
    File description: Setting.cshtml related implementation

    Created by: Senparc - 20240316

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261119
    Change description: v0.0.19 Updated module behavior, localization metadata, and English source comments

    Modified by: Senparc - 20261127
    Change description: v0.0.20 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preivew.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Senparc.Ncf.Core.AssembleScan;
using Senparc.Ncf.Core.Config;
using Senparc.Ncf.Core.Models;

namespace Senparc.IntegrationSample.Pages
{
    public class SettingModel : PageModel
    {
        public SenparcCoreSetting SenparcCoreSetting { get; set; }

        public NcfCoreState NcfCoreState { get; set; }

        public List<Assembly> XncfAssemblies { get; set; }

        /// <summary>
        /// Handles the sample settings page GET request.
        /// </summary>
        public void OnGet()
        {
            SenparcCoreSetting = SiteConfig.SenparcCoreSetting with { };

            NcfCoreState = SiteConfig.NcfCoreState with { };

            XncfAssemblies = AssembleScanHelper.GetAssembiles();
        }
    }
}

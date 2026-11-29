/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: Register.Area.cs
    File description: Senparc.Xncf.NeuChar related implementation

    Created by: Senparc - 20261128

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preivew.1 enhance workspace runtime capabilities in NeuChar

----------------------------------------------------------------*/

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Senparc.Ncf.Core.Areas;
using Senparc.Ncf.Core.Config;
using Senparc.Ncf.XncfBase;
using System.Collections.Generic;
using System.IO;

namespace Senparc.Xncf.NeuChar;

public partial class Register : IAreaRegister, IXncfRazorRuntimeCompilation
{
    public string HomeUrl => "/Admin/NeuChar/Chat";

    public List<AreaPageMenuItem> AreaPageMenuItems =>
        new()
        {
            new AreaPageMenuItem(GetAreaHomeUrl(), "NeuChar", "fa fa-comments")
        };

    public IMvcBuilder AuthorizeConfig(
        IMvcBuilder builder,
        IHostEnvironment env)
    {
        return builder.AddRazorPagesOptions(options =>
        {
            options.Conventions.AuthorizePage("/NeuChar/Chat", "AdminOnly");
        });
    }

    public string LibraryPath => Path.GetFullPath(
        Path.Combine(SiteConfig.WebRootPath, "..", "..", "Senparc.Xncf.NeuChar"));
}

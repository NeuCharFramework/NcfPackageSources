/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: Register.Area.cs
    File description: Senparc.Xncf.NeuCharChat related implementation

    Created by: Senparc - 20261128

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 enhance workspace runtime capabilities in NeuCharChat

    Modified by: Senparc - 20261203
    Change description: v1.0.1-preview.3 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.2-preview.4 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Senparc.Ncf.Core.Areas;
using Senparc.Ncf.Core.Config;
using Senparc.Ncf.XncfBase;
using System.Collections.Generic;
using System.IO;

namespace Senparc.Xncf.NeuCharChat;

public partial class Register : IAreaRegister, IXncfRazorRuntimeCompilation
{
    public string HomeUrl => "/Admin/NeuCharChat/Chat";

    public List<AreaPageMenuItem> AreaPageMenuItems =>
        new()
        {
            new AreaPageMenuItem(GetAreaHomeUrl(), "NeuCharChat", "fa fa-comments")
        };

    public IMvcBuilder AuthorizeConfig(
        IMvcBuilder builder,
        IHostEnvironment env)
    {
        return builder.AddRazorPagesOptions(options =>
        {
            options.Conventions.AuthorizePage("/NeuCharChat/Chat", "AdminOnly");
        });
    }

    public string LibraryPath => Path.GetFullPath(
        Path.Combine(SiteConfig.WebRootPath, "..", "..", "Senparc.Xncf.NeuCharChat"));
}

/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: IAreaRegister.cs
    File description: IAreaRegister related implementation

    Created by: Senparc - 20200724

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261119
    Change description: v0.31.1-preview12 Improved core module metadata, localization support, and source comments

    Modified by: Senparc - 20261127
    Change description: v0.31.1.2-preview13 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261227
    Change description: v1.1.0-preview.3 Extend Senparc.Ncf.Core capabilities and integration behavior.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Senparc.Ncf.Shared.Abstractions.Pivot;
using System;
using System.Collections.Generic;
using System.Text;

namespace Senparc.Ncf.Core.Areas
{
    /// <summary>
    /// Defines the registration contract for an XNCF administration area.
    /// </summary>
    public interface IAreaRegister
    {
        /// <summary>
        /// Applies authorization and Razor Pages configuration for the area.
        /// </summary>
        /// <param name="builder">The MVC builder being configured.</param>
        /// <param name="env">The hosting environment.</param>
        /// <returns>The configured MVC builder.</returns>
        IMvcBuilder AuthorizeConfig(IMvcBuilder builder, Microsoft.Extensions.Hosting.IHostEnvironment/*IWebHostEnvironment*/ env);

        /// <summary>
        /// If a UI interface is provided, a home page must be specified, such as: Admin/
        /// <para>Note: This option only works with XncfRegister use. Otherwise, please ignore</para> it.
        /// </summary>
        string HomeUrl { get; }

        /// <summary>
        /// Gets the navigation items exposed by the area.
        /// </summary>
        List<AreaPageMenuItem> AreaPageMenuItems { get; }

        /// <summary>
        /// Gets the hierarchical navigation tree exposed by the area.
        /// Existing registrations can keep returning <see cref="AreaPageMenuItems"/>;
        /// newer registrations can override this property and use
        /// <see cref="AreaPageMenuItem.Children"/> for nested navigation.
        /// </summary>
        IReadOnlyList<AreaPageMenuItem> AreaPageMenuTree => AreaPageMenuItems;

        /// <summary>
        /// Gets optional module-owned NeuCharPivot virtual pages. These
        /// registrations are merged below the regular area menu at runtime.
        /// </summary>
        IReadOnlyList<PivotPageRegistration> PivotPageRegistrations =>
            Array.Empty<PivotPageRegistration>();
    }
}

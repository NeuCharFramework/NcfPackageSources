/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: ICheckPermission.cs
    File description: ICheckPermission related implementation

    Created by: Senparc - 20211223

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261119
    Change description: v0.31.1-preview12 Improved core module metadata, localization support, and source comments

    Modified by: Senparc - 20261127
    Change description: v0.31.1.2-preview13 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace Senparc.Ncf.Core.Authorization
{
    /// <summary>
    /// Defines the service contract used to evaluate administrator resource permissions.
    /// </summary>
    public interface ICheckPermission
    {
        /// <summary>
        /// Determines whether an administrator has at least one of the requested resources.
        /// </summary>
        /// <param name="resourceCodes">The resource codes to evaluate.</param>
        /// <param name="adminUserInfoId">The administrator account identifier.</param>
        /// <returns>A task containing <see langword="true"/> when permission is granted.</returns>
        Task<bool> HasPermissionAsync(string[] resourceCodes, int adminUserInfoId);
    }
}

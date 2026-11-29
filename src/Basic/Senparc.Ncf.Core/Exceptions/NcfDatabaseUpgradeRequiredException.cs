/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NcfDatabaseUpgradeRequiredException.cs
    File description: Related implementation.

    Created by: Senparc - 20260803

    Modified by: Senparc - 20260804
    Change description: v0.28.0-preview5 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.31.1-preview12 Improved core module metadata, localization support, and source comments

    Modified by: Senparc - 20261127
    Change description: v0.31.1.2-preview13 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preivew.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using System;

namespace Senparc.Ncf.Core.Exceptions
{
    /// <summary>Indicates that database schema upgrade is required before the operation can continue.</summary>
    public sealed class NcfDatabaseUpgradeRequiredException : NcfExceptionBase
    {
        /// <summary>
        /// Initializes a database-upgrade-required exception.
        /// </summary>
        /// <param name="message">The upgrade requirement message.</param>
        /// <param name="inner">The underlying provider exception, when available.</param>
        public NcfDatabaseUpgradeRequiredException(string message, Exception inner = null)
            : base(message, inner)
        {
        }
    }
}

/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: XmlConfig.cs
    File description: XmlConfig related implementation

    Created by: Senparc - 20200724

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261119
    Change description: v0.31.1-preview12 Improved core module metadata, localization support, and source comments

    Modified by: Senparc - 20261127
    Change description: v0.31.1.2-preview13 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preivew.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using Senparc.CO2NET.Utilities;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Core.Utility;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Senparc.Ncf.Core.Config
{
    public partial class XmlConfig
    {

        /// <summary>
        /// Loads an XML document from a path resolved against the application content root.
        /// </summary>
        /// <param name="path">The application-relative XML path.</param>
        /// <returns>The loaded XML root element.</returns>
        public static XElement GetXElement(string path)
        {
            return XElement.Load(ServerUtility.ContentRootMapPath(path));
        }

        /// <summary>
        /// Resolves an application-relative path against the content root.
        /// </summary>
        /// <param name="path">The application-relative path.</param>
        /// <returns>The physical mapped path.</returns>
        public static string GetMapPath(string path)
        {
            return ServerUtility.ContentRootMapPath(path);
        }

    }
}

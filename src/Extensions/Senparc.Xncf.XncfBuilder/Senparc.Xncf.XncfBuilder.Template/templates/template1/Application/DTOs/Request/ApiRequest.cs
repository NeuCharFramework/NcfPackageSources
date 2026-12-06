/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: ApiRequest.cs
    File description: XNCF template sample implementation

    Created by: Senparc - 20211226

    Modified by: Senparc - 20260726
    Change description: v1.1.0 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v1.1.15 Localized XNCF Builder tools and template surfaces

    Modified by: Senparc - 20261124
    Change description: v1.1.15 Integrated localization, tooling, and runtime improvements across the module.

    Modified by: Senparc - 20261206
    Change description: v1.1.17 Integrate localization, tooling, and runtime improvements across the module

----------------------------------------------------------------*/
using System;
using System.Collections.Generic;
using System.Text;

namespace Template_OrgName.Xncf.Template_XncfName.Application.DTOs.Request
{
    public class Api_MyCustomApiRequest
    {
        public string FirstName { get; set; }
        public string LastName { get; set; }
    }
}

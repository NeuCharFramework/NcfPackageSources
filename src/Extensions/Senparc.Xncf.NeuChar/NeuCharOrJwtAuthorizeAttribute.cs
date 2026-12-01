/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharOrJwtAuthorizeAttribute.cs
    File description: Senparc.Xncf.NeuChar related implementation

    Created by: Senparc - 20261128

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 enhance workspace runtime capabilities in NeuChar

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Authorization;
using Senparc.Ncf.Core.Config;

namespace Senparc.Xncf.NeuChar;

public sealed class NeuCharOrJwtAuthorizeAttribute : AuthorizeAttribute
{
    public const string JwtScheme = "Bearer_Backend";

    public NeuCharOrJwtAuthorizeAttribute()
    {
        AuthenticationSchemes = $"{SiteConfig.NcfAdminAuthorizeScheme},{JwtScheme}";
    }

    public NeuCharOrJwtAuthorizeAttribute(string policy) : this()
    {
        Policy = policy;
    }
}

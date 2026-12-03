/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharChatOrJwtAuthorizeAttribute.cs
    File description: Senparc.Xncf.NeuCharChat related implementation

    Created by: Senparc - 20261128

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 enhance workspace runtime capabilities in NeuCharChat

    Modified by: Senparc - 20261203
    Change description: v1.0.1-preview.3 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.2-preview.4 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Authorization;
using Senparc.Ncf.Core.Config;

namespace Senparc.Xncf.NeuCharChat;

public sealed class NeuCharChatOrJwtAuthorizeAttribute : AuthorizeAttribute
{
    public const string JwtScheme = "Bearer_Backend";

    public NeuCharChatOrJwtAuthorizeAttribute()
    {
        AuthenticationSchemes = $"{SiteConfig.NcfAdminAuthorizeScheme},{JwtScheme}";
    }

    public NeuCharChatOrJwtAuthorizeAttribute(string policy) : this()
    {
        Policy = policy;
    }
}

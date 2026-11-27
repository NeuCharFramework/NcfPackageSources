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

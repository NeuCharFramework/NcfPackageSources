/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: TenantMiddleware.cs
    File description: TenantMiddleware related implementation

    Created by: Senparc - 20260704

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261103
    Change description: v0.15.14 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.15.17 Updated module behavior, localization metadata, and English source comments

    Modified by: Senparc - 20261127
    Change description: v0.15.17.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261203
    Change description: v1.0.1-preview.2 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Senparc.CO2NET.Trace;
using Senparc.Ncf.Core;
using Senparc.Ncf.Core.Config;
using Senparc.Ncf.Core.MultiTenant;
using Senparc.Xncf.Tenant.Domain.Services;
using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace Senparc.Xncf.Tenant.OHS.Remote
{
    /// <summary>
    /// Resolves request tenant context before downstream authentication and endpoint processing.
    /// </summary>
    public class TenantMiddleware
    {
        private readonly RequestDelegate _next;
        private static bool AlertedTenantState = false;
        public static bool FirstRunAndInstalling = false;

        static TenantMiddleware()
        {
            FirstRunAndInstalling = !SiteConfig.CheckInstallFinishedFileExisted();
        }

        private string SetLog(string msg)
        {
            return $"[{SystemTime.Now}] {msg}";
        }

        /// <summary>
        /// Initializes tenant middleware with the downstream request delegate.
        /// </summary>
        /// <param name="next">The next middleware component.</param>
        public TenantMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        /// <summary>
        /// Applies tenant-header authorization and resolves the scoped tenant before continuing.
        /// Installation mode and unloaded database modules bypass tenant resolution.
        /// </summary>
        /// <param name="context">The current HTTP context.</param>
        /// <returns>A task that completes after downstream processing.</returns>
        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                //checkwhetherneedusedatabase
                if (!SiteConfig.DatabaseXncfLoaded)
                {
                    //Legacy comment translated to English.
                    await _next(context);
                    return;
                }

                var enableMultiTenant = SiteConfig.SenparcCoreSetting.EnableMultiTenant;

                if (!AlertedTenantState)
                {
                    await Console.Out.WriteLineAsync(SetLog($"自检完成，多租户引擎激活"));
                    await Console.Out.WriteLineAsync(SetLog($"当前多租户状态：{(enableMultiTenant ? "开启" : "关闭")}  /  租户识别规则：{SiteConfig.SenparcCoreSetting.TenantRule}"));
                    AlertedTenantState = true;
                }

                //Legacy comment translated to English.
                var urlPath = context.Request.Path.ToString();
                if (!FirstRunAndInstalling && enableMultiTenant)
                {
                    // Tenant resolution runs before UseAuthentication in the host.
                    // Authenticate the backend bearer when present so LoginInput
                    // and header-less RequestHeader flows can read its TenantKey claim.
                    var schemeProvider = context.RequestServices
                        .GetService<IAuthenticationSchemeProvider>();
                    if (context.Request.Headers.ContainsKey("Authorization")
                        && context.User?.Identity?.IsAuthenticated != true
                        && schemeProvider != null)
                    {
                        var bearerScheme = await schemeProvider
                            .GetSchemeAsync("Bearer_Backend");
                        if (bearerScheme != null)
                        {
                            var bearer = await context.AuthenticateAsync(bearerScheme.Name);
                            if (bearer.Succeeded && bearer.Principal != null)
                            {
                                context.User = bearer.Principal;
                            }
                        }
                    }

                    if (SiteConfig.SenparcCoreSetting.TenantRule == TenantRule.RequestHeader)
                    {
                        var hasTenantHeader = context.Request.Headers.TryGetValue("TenantKey", out var tenantKeys);
                        // This middleware runs before UseAuthentication in the host.
                        var adminScheme = schemeProvider == null
                            ? null
                            : await schemeProvider.GetSchemeAsync(SiteConfig.NcfAdminAuthorizeScheme);
                        var cookie = adminScheme == null
                            ? null
                            : await context.AuthenticateAsync(SiteConfig.NcfAdminAuthorizeScheme);
                        if (hasTenantHeader
                            && !TenantHeaderAccessPolicy.IsHeaderAllowed(
                                tenantKeys.ToArray(),
                                context.Request.Headers.ContainsKey("Authorization"),
                                cookie?.Succeeded == true ? cookie.Principal : null,
                                context.User))
                        {
                            context.Response.StatusCode = StatusCodes.Status403Forbidden;
                            return;
                        }

                        if (cookie?.Succeeded == true)
                        {
                            if (cookie.Principal.FindAll("TenantKey").Skip(1).Any())
                            {
                                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                                return;
                            }

                            context.User = cookie.Principal;
                        }
                    }

                    var serviceProvider = context.RequestServices;
                    var tenantInfoService = serviceProvider.GetRequiredService<TenantInfoService>();
                    var requestTenantInfo = await tenantInfoService.SetScopedRequestTenantInfoAsync(context);//Legacy comment translated to English.
                }
            }
            catch (NcfUninstallException unInstallEx)
            {
                //await Console.Out.WriteLineAsync(unInstallEx.ToString());
                //await Console.Out.WriteLineAsync(unInstallEx.StackTrace?.ToString());
                Console.WriteLine($"\t NcfUninstallException from TenantMiddleware - {unInstallEx.Message}");
                context.Items["NcfUninstallException"] = true;
            }
            catch (Exception ex)
            {
                Console.WriteLine("\t Exception from TenantMiddleware");

                //Legacy comment translated to English.
                SenparcTrace.BaseExceptionLog(ex);
                throw;
            }
            //Console.WriteLine($"\tTenantMiddleware requestTenantInfo({requestTenantInfo.GetHashCode()})：" + requestTenantInfo.ToJson());

            await _next(context);
            //Console.WriteLine("TenantMiddleware finished");
        }
    }

    public static class TenantHeaderAccessPolicy
    {
        /// <summary>
        /// Determines whether a tenant header may be trusted for the current request.
        /// A single non-empty tenant key is required, bearer authorization must be absent,
        /// and any authenticated cookie/request principal must carry the same tenant claim.
        /// </summary>
        /// <param name="tenantKeys">Tenant keys parsed from the request header.</param>
        /// <param name="hasAuthorizationHeader">Whether an Authorization header is present.</param>
        /// <param name="cookiePrincipal">The optional cookie-authenticated principal.</param>
        /// <param name="requestPrincipal">The principal resolved for the current request.</param>
        /// <returns><see langword="true"/> when header-based tenant selection is allowed.</returns>
        public static bool IsHeaderAllowed(
            string[] tenantKeys,
            bool hasAuthorizationHeader,
            ClaimsPrincipal cookiePrincipal,
            ClaimsPrincipal requestPrincipal)
        {
            return tenantKeys?.Length == 1
                && !string.IsNullOrWhiteSpace(tenantKeys[0])
                && !hasAuthorizationHeader
                && (cookiePrincipal == null || HasTenantAccess(cookiePrincipal, tenantKeys[0]))
                && (requestPrincipal?.Identity?.IsAuthenticated != true
                    || HasTenantAccess(requestPrincipal, tenantKeys[0]));
        }

        /// <summary>
        /// Checks that an authenticated principal has exactly one matching TenantKey claim.
        /// </summary>
        /// <param name="principal">The principal to inspect.</param>
        /// <param name="tenantKey">The requested tenant key.</param>
        /// <returns><see langword="true"/> when the principal is authenticated and matches.</returns>
        public static bool HasTenantAccess(ClaimsPrincipal principal, string tenantKey)
        {
            var tenantClaims = principal?.FindAll("TenantKey").ToArray();
            return principal?.Identity?.IsAuthenticated == true
                && tenantClaims?.Length == 1
                && !string.IsNullOrWhiteSpace(tenantKey)
                && string.Equals(tenantClaims[0].Value, tenantKey, StringComparison.OrdinalIgnoreCase);
        }
    }
}

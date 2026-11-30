/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: SwaggerBuilderExtensions.cs
    File description: SwaggerBuilderExtensions related implementation

    Created by: Senparc - 20210614

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261119
    Change description: v0.20.12 Updated module behavior, localization metadata, and English source comments

    Modified by: Senparc - 20261127
    Change description: v0.20.12.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

using Senparc.CO2NET.WebApi;
using Senparc.Ncf.AreaBase.Admin.Filters;
using Senparc.Xncf.Swagger.Models;
using Senparc.Xncf.Swagger.Utils;

using Swashbuckle.AspNetCore.SwaggerUI;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Security.Claims;

namespace Senparc.Xncf.Swagger.Builder
{
    public static class SwaggerBuilderExtensions
    {
        /// <summary>
        /// Adds the configured Swagger JSON endpoints and Swagger UI to the application pipeline.
        /// The method returns immediately without modifying the pipeline when Swagger is disabled.
        /// </summary>
        /// <param name="app">The ASP.NET Core application builder.</param>
        /// <returns>The same application builder after Swagger middleware has been registered.</returns>
        /// <summary>
        /// Adds the configured Swagger JSON endpoints and Swagger UI to the application pipeline.
        /// </summary>
        /// <param name="app">The ASP.NET Core application builder.</param>
        /// <returns>The same application builder after Swagger middleware is registered.</returns>
        public static IApplicationBuilder UseSwaggerCustom(this IApplicationBuilder app)
        {
            var options = ConfigurationHelper.CustsomSwaggerOptions;
            if (!options.Enabled)
            {
                return app;
            }
            app
            //.UseSwaggerCustomAuth(options)
            .UseSwagger(opt =>
            {
                opt.RouteTemplate = $"/{options.RoutePrefix}/{{documentName}}/swagger.json";
                if (options.UseSwaggerAction == null) return;
                options.UseSwaggerAction(opt);
            })
            .UseSwaggerUI(c =>
            {
                #region WebApiEngine

                //c.DocumentTitle = "Senparc Weixin SDK Demo API";
                c.InjectJavascript("/lib/jquery/dist/jquery.min.js");
                c.InjectJavascript("/js/swagger.js");
                //c.InjectJavascript("/js/tongji.js");
                c.DocExpansion(Swashbuckle.AspNetCore.SwaggerUI.DocExpansion.None);

                var sortedAssembly = WebApiEngine.ApiAssemblyCollection.OrderBy(z => z.Key);
                foreach (var co2netApiDocAssembly in sortedAssembly)
                {
                    //Legacy comment translated to English.
                    var verion = WebApiEngine.ApiAssemblyVersions[co2netApiDocAssembly.Key]; //neucharApiDocAssembly.Value.ImageRuntimeVersion;
                    var docName = WebApiEngine.GetDocName(co2netApiDocAssembly.Key);

                    //Console.WriteLine($"\tAdd {docName}");

                    c.SwaggerEndpoint($"/swagger/{docName}/swagger.json", $"{co2netApiDocAssembly.Key}");
                }

                #endregion

                c.RoutePrefix = options.RoutePrefix;
                c.DocumentTitle = options.ProjectName;
                if (options.UseCustomIndex)
                {
                    c.UseCustomSwaggerIndex();
                }
                if (options.CustomAuthList?.Count > 0)
                {
                    //c.ConfigObject["customAuth"] = true;
                    //c.ConfigObject["loginUrl"] = $"/{options.RoutePrefix}/login.html";
                    //c.ConfigObject["logoutUrl"] = $"/{options.RoutePrefix}/logout";
                }
                if (options.ApiVersions == null) options.ApiVersions = new List<string> { "v1" };
                foreach (var item in options.ApiVersions)
                {
                    var subPath = string.IsNullOrEmpty(options.AppPath) ? "" : $"/{options.AppPath}";//Legacy comment translated to English.
                    c.SwaggerEndpoint($"{subPath}/{options.RoutePrefix}/{item}/swagger.json", $"{item}");
                }
                options.UseSwaggerUIAction?.Invoke(c);
            });
            return app;
        }
        /// <summary>
        /// Adds the optional legacy Swagger authentication middleware.
        /// </summary>
        /// <param name="app">The application builder.</param>
        /// <param name="options">The Swagger authentication and route options.</param>
        /// <returns>The same application builder after authentication middleware is registered.</returns>
        private static IApplicationBuilder UseSwaggerCustomAuth(this IApplicationBuilder app, CustsomSwaggerOptions options)
        {
            if (options.AllowAnonymous)
                return app;
            var currentAssembly = typeof(CustsomSwaggerOptions).GetTypeInfo().Assembly;
            app.Use(async (context, next) =>
            {
                var _method = context.Request.Method.ToLower();
                var _path = context.Request.Path.Value;
                var subPath = string.IsNullOrEmpty(options.AppPath) ? "" : $"/{options.AppPath}";//Legacy comment translated to English.
                #region Legacy section
                if (_path.IndexOf($"/{options.RoutePrefix}") != 0)//Legacy comment translated to English.
                {
                    await next();
                    return;
                }
                else if (_path == $"/{options.RoutePrefix}/login.html")
                {
                    //Legacy comment translated to English.
                    if (_method == "get")
                    {
                        var stream = currentAssembly.GetManifestResourceStream($"{currentAssembly.GetName().Name}.login.html");
                        byte[] buffer = new byte[stream.Length];
                        stream.Read(buffer, 0, buffer.Length);
                        context.Response.ContentType = "text/html;charset=utf-8";
                        context.Response.StatusCode = StatusCodes.Status200OK;
                        await context.Response.Body.WriteAsync(buffer, 0, buffer.Length);
                        return;
                    }
                    else if (_method == "post")
                    {
                        var userModel = new CustomSwaggerAuth(context.Request.Form["userName"], context.Request.Form["userPwd"]);
                        if (!options.CustomAuthList.Any(e => e.UserName == userModel.UserName && e.UserPwd == userModel.UserPwd))
                        {
                            await context.Response.WriteAsync("login error!");
                            return;
                        }
                        var claims = new List<Claim>
                        {
                            new Claim(ClaimTypes.Name,userModel.UserName)
                        };
                        var identity = new ClaimsIdentity(ConfigurationHelper.SWAGGER_ATUH_COOKIE);
                        identity.AddClaims(claims);
                        var authProperties = new AuthenticationProperties
                        {
                            AllowRefresh = false,
                            ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(120),
                            IsPersistent = false,
                        };
                        await context.SignOutAsync(ConfigurationHelper.SWAGGER_ATUH_COOKIE);//Legacy comment translated to English.
                        await context.SignInAsync(ConfigurationHelper.SWAGGER_ATUH_COOKIE, new ClaimsPrincipal(identity), authProperties);

                        context.Response.Redirect($"{subPath}/{options.RoutePrefix}");
                        return;
                    }
                }
                else if (_path == $"/{options.RoutePrefix}/logout")
                {
                    //Legacy comment translated to English.
                    context.Response.Cookies.Delete(ConfigurationHelper.SWAGGER_ATUH_COOKIE);
                    context.Response.Redirect($"{subPath}/{options.RoutePrefix}/login.html");
                    return;
                }
                #endregion
                else
                {
                    if (ConfigurationHelper.CustsomSwaggerOptions.UseAdminAuth) {
                        var authentcationResult = await context.AuthenticateAsync(AdminAuthorizeAttribute.AuthenticationScheme);
                        if (!authentcationResult.Succeeded)
                        {
                            context.Response.Redirect("/Admin/Login/");
                            return;
                        }
                    }
                    else
                    {
                        var authentcationResult = await context.AuthenticateAsync(ConfigurationHelper.SWAGGER_ATUH_COOKIE);
                        if (!authentcationResult.Succeeded)
                        {
                            context.Response.Redirect($"{subPath}/{options.RoutePrefix}/login.html");
                            return;
                        }
                    }
                }
                await next();
            });
            return app;
        }
        /// <summary>
        /// Configures Swagger UI to serve the embedded custom index page.
        /// </summary>
        /// <param name="c">The Swagger UI options being configured.</param>
        private static void UseCustomSwaggerIndex(this SwaggerUIOptions c)
        {
            var currentAssembly = typeof(CustsomSwaggerOptions).GetTypeInfo().Assembly;
            c.IndexStream = () => currentAssembly.GetManifestResourceStream($"{currentAssembly.GetName().Name}.index.html");
        }
    }
}

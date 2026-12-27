/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: Register.cs
    File description: Register related implementation

    Created by: Senparc - 20210614

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20260717
    Change description: v0.19.0-preview2 Updated module behavior and related support.

    Modified by: Senparc - 20260729
    Change description: v0.19.1-preview3 Updated module behavior and related support.

    Modified by: Senparc - 20261111
    Change description: v0.20.10 unify XNCF Register display metadata and localization resource keys

    Modified by: Senparc - 20261119
    Change description: v0.20.12 Updated module behavior, localization metadata, and English source comments

    Modified by: Senparc - 20261127
    Change description: v0.20.12.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.1-preview.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261218
    Change description: v1.0.2-preview.3 Sanitize duplicate XML documentation members before Swagger generation.

    Modified by: Senparc - 20261227
    Change description: v1.0.2-preview.3 Extend Senparc.Xncf.Swagger capabilities and integration behavior.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.AspNetCore.Mvc.Versioning;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.OpenApi;
using Senparc.CO2NET;
using Senparc.CO2NET.RegisterServices;
using Senparc.CO2NET.WebApi;
using Senparc.CO2NET.WebApi.WebApiEngines;
using Senparc.Ncf.XncfBase;
using Senparc.Ncf.AreaBase.Admin.Filters;
using Senparc.Xncf.AreaBase.Admin.Filters;
using Senparc.Xncf.Swagger.Builder;
using Senparc.Xncf.Swagger.Models;
using Senparc.Xncf.Swagger.Utils;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.IO;
using System.Xml.Linq;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Text.Json.Serialization;

namespace Senparc.Xncf.Swagger
{
    [XncfOrder(0)]
    [XncfRegister]
    public partial class Register : XncfRegisterBase, IXncfRegister
    {
        private static readonly XncfRegisterText RegisterText = XncfRegisterText.Create<SwaggerResource>(
            "Module.Swagger",
            "接口说明文档",
            "浏览系统 API 接口说明");

        /// <summary>
        /// Gets or sets the function used to resolve generated API XML documentation paths.
        /// </summary>
        public static Func<IWebHostEnvironment, string> ApiDocXmlPathFunc = (env) => Path.Combine(env.ContentRootPath, "App_Data", "ApiDocXml");

        #region Legacy section

        public override string Name => "Senparc.Xncf.Swagger";

        public override string Uid => "712d56f6-989e-4b5f-b769-86a870543e8d";

        public override string Version => "1.0.1-preview.2";//the version number is required

        public override string MenuName => RegisterText.MenuName;

        public override string Icon => "fa fa-file-code-o";

        public override string Description => RegisterText.Description;

        //public override IList<Type> Functions => new Type[] {  /*typeof(BuildXncf)*/ };

        #endregion

        public override IServiceCollection AddXncfModule(IServiceCollection services, IConfiguration configuration, IHostEnvironment env)
        {
            using (var scope = services.BuildServiceProvider().CreateScope())
            {
                var serviceProvider = scope.ServiceProvider;
                //var env = serviceProvider.GetService<IWebHostEnvironment>();
                IWebHostEnvironment webEnv = (env is IWebHostEnvironment webHostEnv)
                                            ? webHostEnv
                                            : serviceProvider.GetService<IWebHostEnvironment>();



                #region Legacy section

                var docXmlPath = ApiDocXmlPathFunc?.Invoke(webEnv);// Path.Combine(env.ContentRootPath, "App_Data", "ApiDocXml");
                var builder = services
                    .AddMvcCore(options =>
                    options.OutputFormatters.RemoveType<XmlSerializerOutputFormatter>()
                )
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
                })
                .AddApiExplorer();

                if (!WebApiEngineExtensions.WebApiInitFinished)
                {
                    //services.AddAndInitDynamicApi(builder, options =>
                    //{
                    //    options.DocXmlPath = docXmlPath;
                    //    options.DefaultRequestMethod = ApiRequestMethod.Get;
                    //    options.BaseApiControllerType = null;
                    //    options.CopyCustomAttributes = true;
                    //    options.TaskCount = Environment.ProcessorCount * 4;
                    //    options.ShowDetailApiLog = true;
                    //    options.AdditionalAttributeFunc = null;
                    //    options.ForbiddenExternalAccess = false;
                    //    options.UseLowerCaseApiName = Senparc.CO2NET.Config.SenparcSetting.UseLowerCaseApiName ?? false;
                    //});
                }


                #endregion

                ConfigurationHelper.Configuration = configuration;
                ConfigurationHelper.HostEnvironment = env;
                ConfigurationHelper.WebHostEnvironment = webEnv;
                ConfigurationHelper.SwaggerConfiguration = new ConfigurationBuilder()
                    .AddJsonFile($"appsettings.json")
                    .AddJsonFile($"appsettings.{env.EnvironmentName}.json", optional: true, reloadOnChange: true).Build();

                services.Configure<CustsomSwaggerOptions>(ConfigurationHelper.SwaggerConfiguration.GetSection("Swagger"));

                ConfigurationHelper.CustsomSwaggerOptions = ConfigurationHelper.SwaggerConfiguration.GetSection("Swagger").Get<CustsomSwaggerOptions>() ?? new CustsomSwaggerOptions();

                services.AddApiVersioning(x =>
                {
                    x.DefaultApiVersion = new ApiVersion(1, 0);
                    x.AssumeDefaultVersionWhenUnspecified = true;
                    x.ReportApiVersions = true;
                    x.ApiVersionReader = new HeaderApiVersionReader("x-api-version");
                });


                #region Swagger

                if (ConfigurationHelper.CustsomSwaggerOptions.Enabled)
                {
                    ConfigurationHelper.CustsomSwaggerOptions.AddSwaggerGenAction = c =>
                               {
                                   // Add JWT Bearer Authentication
                                   c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                                   {
                                       Description = "JWT Authorization header using the Bearer scheme. Example: \"Bearer {token}\"",
                                       Name = "Authorization",
                                       In = ParameterLocation.Header,
                                       Type = SecuritySchemeType.ApiKey,
                                       Scheme = "Bearer"
                                   });

                                   c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
                                    {
                                        {
                                            new OpenApiSecuritySchemeReference("Bearer", document),
                                            new List<string>()
                                        }
                                    });

                                   //c.AddSecurityRequirement(new OpenApiSecurityRequirement()
                                   //{
                                       
                                   //    {
                                   //        new OpenApiSecurityScheme
                                   //        {
                                   //             Reference = new OpenApiReference
                                   //            {
                                   //                Type = ReferenceType.SecurityScheme,
                                   //                Id = "Bearer"
                                   //            },

                                   //            Scheme = "oauth2",
                                   //            Name = "Bearer",
                                   //            In = ParameterLocation.Header,
                                   //        },
                                   //        new List<string>()
                                   //    }
                                   //});

                                   var xmlList = Directory.GetFiles(AppContext.BaseDirectory, "*.xml", SearchOption.AllDirectories);
                                   foreach (var xml in xmlList)
                                   {
                                       IncludeXmlCommentsWithoutDuplicateMembers(c, xml);
                                   }
                               };
                    ConfigurationHelper.CustsomSwaggerOptions.UseSwaggerAction = c => { };
                    ConfigurationHelper.CustsomSwaggerOptions.UseSwaggerUIAction = c =>
                    {
                        c.DefaultModelExpandDepth(2);
                        c.DefaultModelRendering(Swashbuckle.AspNetCore.SwaggerUI.ModelRendering.Model);
                        c.DocExpansion(Swashbuckle.AspNetCore.SwaggerUI.DocExpansion.None);
                        c.EnableDeepLinking();
                        c.DisplayOperationId();

                        // Configure JWT token input
                        c.InjectJavascript("/swagger-custom/swagger-custom-script.js");
                    };

                    services.AddSwaggerCustom(docXmlPath);
                }

                #endregion
            }

            return base.AddXncfModule(services, configuration, env);
        }

        /// <inheritdoc />
        public override IApplicationBuilder UseXncfModule(IApplicationBuilder app, IRegisterService registerService)
        {
            // Add authentication middleware for Swagger UI
            app.UseWhen(context => context.Request.Path.StartsWithSegments("/swagger"), appBuilder =>
            {
                appBuilder.Use(async (context, next) =>
                {
                    var authResult = await context.AuthenticateAsync(AdminAuthorizeAttribute.AuthenticationScheme);
                    if (!authResult.Succeeded)
                    {
                        authResult = await context.AuthenticateAsync(ApiAuthorizeAttribute.JwtBearerScheme);
                    }

                    if (!authResult.Succeeded || authResult.Principal?.Identity?.IsAuthenticated != true)
                    {
                        var returnUrl = Uri.EscapeDataString(context.Request.Path + context.Request.QueryString);
                        context.Response.Redirect($"/Admin/Login?returnUrl={returnUrl}");
                        return;
                    }

                    context.User = authResult.Principal;

                    await next();
                });
            });

            app.UseSwaggerCustom();
            return base.UseXncfModule(app, registerService);
        }

        private static void IncludeXmlCommentsWithoutDuplicateMembers(SwaggerGenOptions options, string xmlPath)
    {
        var document = XDocument.Load(xmlPath, LoadOptions.PreserveWhitespace);
        var members = document.Root?.Element("members");
        if (members == null)
        {
            options.IncludeXmlComments(xmlPath, true);
            return;
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        var memberElements = members.Elements("member").ToList();
        var duplicateMembers = memberElements
            .Where(member => !seen.Add((string)member.Attribute("name")))
            .ToList();
        if (duplicateMembers.Count == 0)
        {
            options.IncludeXmlComments(xmlPath, true);
            return;
        }

        seen.Clear();
        members.ReplaceWith(new XElement(
            members.Name,
            members.Attributes(),
            memberElements.Where(member => seen.Add((string)member.Attribute("name")))));

        var sanitizedPath = Path.Combine(Path.GetTempPath(), $"ncf-swagger-{Guid.NewGuid():N}.xml");
        try
        {
            document.Save(sanitizedPath);
            options.IncludeXmlComments(sanitizedPath, true);
        }
        finally
        {
            File.Delete(sanitizedPath);
        }
    }
}
}

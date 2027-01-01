/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Register.cs
    File description: module registration and initialization logic

    Created by: Senparc - 20200818

    Modified by: Senparc - 20260702
    Change description: v0.11.0-preview2 synchronize changes within the master/main baseline and complete recursive dependency version handling

    Modified by: Senparc - 20260717
    Change description: v0.4.0-preview3 Updated module behavior and related support.

    Modified by: Senparc - 20261004
    Change description: Updated module behavior and related support.

    Modified by: Senparc - 20261103
    Change description: v0.5.10 use compatible icon for MCP module

    Modified by: Senparc - 20261111
    Change description: v0.5.13 unify XNCF Register display metadata and localization resource keys

    Modified by: Senparc - 20261119
    Change description: v0.5.14 Updated module behavior, localization metadata, and English source comments

    Modified by: Senparc - 20261127
    Change description: v0.5.14.2 Expand MCP endpoint gateway, credentials, and tool invocation support.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Expand MCP endpoint gateway, credentials, and tool invocation support.

    Modified by: Senparc - 20261204
    Change description: v1.0.1-preview.2 Merge branch 'Developer' of https://github.com/NeuCharFramework/NcfPackageSources into Developer

    Modified by: Senparc - 20261218
    Change description: Register the request-aware MCP endpoint URL policy without configuration overrides.

    Modified by: Senparc - 20261218
    Change description: v1.1.0-preview.5 Restrict loopback MCP endpoints to direct local requests.

    Modified by: Senparc - 20261227
    Change description: v1.1.0-preview.5 Align shared AI package integration for compatible module builds.

    Modified by: Senparc - 20270102
    Change description: v1.1.1-preview.6 Align the module-reported version with the package version.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.FileProviders;
using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Server;
using Senparc.CO2NET.HttpUtility;
using Senparc.CO2NET.RegisterServices;
using Senparc.CO2NET.Trace;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Database;
using Senparc.Ncf.XncfBase;
using Senparc.Ncf.XncfBase.Database;
using Senparc.Xncf.MCP.Domain.Services;
using Senparc.Xncf.MCP.Models;
using Senparc.Xncf.MCP.OHS.Local.AppService;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.AI;
using Senparc.CO2NET.Extensions;
using Senparc.CO2NET.Helpers;
using ModelContextProtocol.Protocol;
using Senparc.Xncf.MCP.Abstractions;
using ModelContextProtocol.AspNetCore;
using Senparc.Xncf.MCP.OHS.Local;

namespace Senparc.Xncf.MCP
{
    [XncfRegister]
    public partial class Register : XncfRegisterBase, IXncfRegister
    {
        private static readonly XncfRegisterText RegisterText = XncfRegisterText.Create<McpResource>(
            "Module.MCP",
            "MCP 管理器",
            "Model Context Protocol（MCP）管理器");

        #region Legacy section

        public override string Name => "Senparc.Xncf.MCP";

        public override string Uid => "149d8021-1783-4fc9-97a8-f1a1ba60245b";

        public override string Version => "1.1.1-preview.6";//the version number is required

        public override string MenuName => RegisterText.MenuName;

        public override string Icon => "fa fa-plug";

        public override string Description => RegisterText.Description;

        public override bool EnableMcpServer => true;

        public override void AddMcpServer(IServiceCollection services, IXncfRegister xncfRegister)
        {
            var serverName = GetMcpServerName();
            try
            {
                var assembly = xncfRegister.GetType().Assembly;
                var mcpServerBuilder = services.AddMcpServer(opt =>
                {
                    opt.ServerInfo = new Implementation()
                    {
                        Name = serverName,
                        Version = this.Version,
                    };
                })
                .WithHttpTransport(options =>
                {
                    options.ConfigureSessionOptions = (httpContext, mcpOptions, _) =>
                    {
                        mcpOptions.ToolCollection ??= new McpServerPrimitiveCollection<McpServerTool>();
                        if (McpInboundGatewayAccess.IsInboundPath(httpContext.Request.Path.Value))
                        {
                            mcpOptions.ToolCollection.Clear();
                            foreach (var tool in NcfSystemMcpToolCatalog.CreateTools())
                            {
                                mcpOptions.ToolCollection.Add(tool);
                            }
                        }
                        else
                        {
                            foreach (var tool in mcpOptions.ToolCollection
                                .Where(item => item.ProtocolTool.Name.StartsWith("ncf_", StringComparison.OrdinalIgnoreCase))
                                .ToList())
                            {
                                mcpOptions.ToolCollection.Remove(tool);
                            }
                        }

                        return Task.CompletedTask;
                    };
                })
                .WithToolsFromAssembly(assembly);

                XncfRegisterManager.McpServerInfoCollection[serverName] = new Ncf.XncfBase.MCP.McpServerInfo()
                {
                    ServerName = serverName,
                    XncfName = Name,
                    XncfUid = Uid
                };
            }
            catch (Exception ex)
            {
                SenparcTrace.BaseExceptionLog(ex);
                Console.WriteLine($"MCP 服务注册失败（{this.Name}）：{ex.Message}");
            }
        }

        public override void UseMcpServer(IApplicationBuilder app, IRegisterService registerService)
        {
            base.UseMcpServer(app, registerService);
            if (app is not IEndpointRouteBuilder endpoints)
            {
                return;
            }

            try
            {
                endpoints.MapMcp(McpInboundGatewayAccess.Route);
                XncfRegisterManager.McpServerInfoCollection["ncf-mcp-server-system"] = new Ncf.XncfBase.MCP.McpServerInfo()
                {
                    ServerName = "ncf-mcp-server-system",
                    XncfName = Name,
                    XncfUid = Uid,
                    McpRoute = McpInboundGatewayAccess.Route
                };
                Console.WriteLine($"启用 MCP 服务（NCF System）：{McpInboundGatewayAccess.Route}");
            }
            catch (Exception ex)
            {
                SenparcTrace.BaseExceptionLog(ex);
                Console.WriteLine($"NCF 系统 MCP 路由注册失败：{ex.Message}");
            }
        }

    /// <inheritdoc/>
    public override async Task InstallOrUpdateAsync(IServiceProvider serviceProvider, InstallOrUpdate installOrUpdate)
        {
            //update the database when installing or upgrading a version
            await XncfDatabaseDbContext.MigrateOnInstallAsync(serviceProvider, this);

            //execute logic according to the installation or update condition
            switch (installOrUpdate)
            {
                case InstallOrUpdate.Install:
                    //new installation
                    break;
                case InstallOrUpdate.Update:
                    //update
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

    /// <inheritdoc/>
    public override async Task UninstallAsync(IServiceProvider serviceProvider, Func<Task> unsinstallFunc)
        {
            #region Legacy section

            var mySenparcEntitiesType = this.TryGetXncfDatabaseDbContextType;
            MCPSenparcEntities mySenparcEntities = serviceProvider.GetService(mySenparcEntitiesType) as MCPSenparcEntities;

            //specify the data entities to delete


            var dropTableKeys = EntitySetKeys.GetEntitySetInfo(this.TryGetXncfDatabaseDbContextType).Keys.ToArray();
            await base.DropTablesAsync(serviceProvider, mySenparcEntities, dropTableKeys);

            #endregion
            await unsinstallFunc().ConfigureAwait(false);
        }
        #endregion

        //public IMcpClient McpClient { get; set; }

        public List<string> McpFunctionMetaInfo { get; set; }

    /// <inheritdoc/>
    public override IServiceCollection AddXncfModule(IServiceCollection services, IConfiguration configuration, IHostEnvironment env)
        {
            services.AddHttpContextAccessor();
                services.AddDataProtection();
            services.AddScoped<MCPEndpointAppService>();
            services.AddScoped<MCPEndpointService>();
                services.AddScoped<McpEndpointUrlPolicy>(provider =>
                    new McpEndpointUrlPolicy(provider.GetRequiredService<IHttpContextAccessor>()));
            services.AddScoped<McpCapabilityPolicyEvaluator>();
            services.AddScoped<McpConnectionTestService>();
                services.AddScoped<McpEndpointSecretProtector>();
                services.AddScoped<IMcpEndpointGateway, McpEndpointGateway>();
            services.AddScoped<PublishedMcpServerService>(provider => new PublishedMcpServerService(
                XncfRegisterManager.McpServerInfoCollection, provider.GetRequiredService<EndpointDataSource>()));
            services.AddScoped<McpInboundGatewayService>();

            return base.AddXncfModule(services, configuration, env);
        }


    /// <inheritdoc/>
    public override IApplicationBuilder UseXncfModule(IApplicationBuilder app, IRegisterService registerService)
        {
            // var ncfMcpServerService = new McpServerService();
            // ncfMcpServerService.Start();

            app.UseMiddleware<McpInboundGatewayMiddleware>();

            app.UseStaticFiles(new StaticFileOptions
            {
                FileProvider = new ManifestEmbeddedFileProvider(Assembly.GetExecutingAssembly(), "wwwroot")
            });

            if (app is IEndpointRouteBuilder endpoints)
            {

                // var routePattern = "mcp";
                // endpoints.MapMcp(routePattern);

                // The route-group experiment remains disabled until MCP endpoint
                // registration is delegated to the shared XncfRegisterBase hook.
                //var routeGroup = endpoints.MapGroup(routePattern);
                //var routeEndpoints  = endpoints.DataSources.SelectMany(z=>z.Endpoints)
                //    .OfType<RouteEndpoint>()
                //    .Where(z=>z.RoutePattern.RawText == routePattern,)
            }

            //app.UseRouting();
            //app.UseAuthorization();
            //app.UseEndpoints(endpoints =>
            //{
            //    endpoints.MapMcp("", async (context, options, ct) =>
            //    {
            //        var configuredToken = Senparc.Ncf.Core.Config.SiteConfig.SenparcCoreSetting.McpAccessToken;



            //        //if (string.IsNullOrEmpty(configuredToken))
            //        //{
            //        //    context.Response.StatusCode = 500;
            //        //    await context.Response.WriteAsync("MCP access token is not configured");
            //        //    return;
            //        //}

            //        //if (!context.Request.Query.TryGetValue("token", out var requestToken) ||
            //        //    requestToken != configuredToken)
            //        //{
            //        //    Console.WriteLine($"requestToken: {requestToken}");
            //        //    Console.WriteLine($"configuredToken: {configuredToken}");

            //        //    context.Response.StatusCode = 401;
            //        //    await context.Response.WriteAsync("Unauthorized");
            //        //    return;
            //        //}
            //    }, async (context, mcpServer, ct) =>
            //    {
            //    }
            //    );
            //});


            //app.UseEndpoints(endpoints =>
            //{
            //    var serviceProvider = app.ApplicationServices;

            //    IMcpServer? server = null;
            //    SseResponseStreamTransport? transport = null;
            //    var loggerFactory = serviceProvider.GetRequiredService<ILoggerFactory>();
            //    var mcpServerOptions = serviceProvider.GetRequiredService<IOptions<McpServerOptions>>();

            //    var routeGroup = endpoints.MapGroup("");
            //    routeGroup.MapGet("/ncf-mcp-sse", async (HttpContext context, HttpResponse response, CancellationToken requestAborted) =>
            //    {

            //        var configuredToken = Senparc.Ncf.Core.Config.SiteConfig.SenparcCoreSetting.McpAccessToken;



            //        if (string.IsNullOrEmpty(configuredToken))
            //        {
            //            context.Response.StatusCode = 500;
            //            await context.Response.WriteAsync("MCP access token is not configured");
            //            return;
            //        }

            //        if (!context.Request.Query.TryGetValue("token", out var requestToken) ||
            //            requestToken != configuredToken)
            //        {
            //            Console.WriteLine($"requestToken: {requestToken}");
            //            Console.WriteLine($"configuredToken: {configuredToken}");

            //            context.Response.StatusCode = 401;
            //            await context.Response.WriteAsync("Unauthorized");
            //            return;
            //        }

            //        await using var localTransport = transport = new SseResponseStreamTransport(response.Body);
            //        await using var localServer = server = McpServerFactory.Create(transport, mcpServerOptions.Value, loggerFactory, endpoints.ServiceProvider);

            //        await localServer.RunAsync(requestAborted);

            //        response.Headers.ContentType = "text/event-stream";
            //        response.Headers.CacheControl = "no-cache";

            //        try
            //        {
            //            await transport.RunAsync(requestAborted);
            //        }
            //        catch (OperationCanceledException) when (requestAborted.IsCancellationRequested)
            //        {
            //            // RequestAborted always triggers when the client disconnects before a complete response body is written,
            //            // but this is how SSE connections are typically closed.
            //        }
            //    });

            //    routeGroup.MapPost("/message", async context =>
            //    {
            //        if (transport is null)
            //        {
            //            await Results.BadRequest("Connect to the /ncf-mcp-sse endpoint before sending messages.").ExecuteAsync(context);
            //            return;
            //        }

            //        var message = await context.Request.ReadFromJsonAsync<IJsonRpcMessage>(McpJsonUtilities.DefaultOptions, context.RequestAborted);
            //        if (message is null)
            //        {
            //            await Results.BadRequest("No message in request body.").ExecuteAsync(context);
            //            return;
            //        }

            //        await transport.OnMessageReceivedAsync(message, context.RequestAborted);
            //        context.Response.StatusCode = StatusCodes.Status202Accepted;
            //        await context.Response.WriteAsync("Accepted");
            //    });

            //});



            return base.UseXncfModule(app, registerService);
        }

    }



}

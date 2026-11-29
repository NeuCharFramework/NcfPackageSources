/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: McpServerService.cs
    File description: Related implementation.

    Created by: Senparc - 20250327

    Modified by: Senparc - 20260702
    Change description: v0.11.0-preview2 synchronize changes within the master/main baseline and complete recursive dependency version handling

    Modified by: Senparc - 20261119
    Change description: v0.5.14 Updated module behavior, localization metadata, and English source comments

    Modified by: Senparc - 20261127
    Change description: v0.5.14.2 Expand MCP endpoint gateway, credentials, and tool invocation support.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preivew.1 Expand MCP endpoint gateway, credentials, and tool invocation support.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.MCP.Domain.Services
{

    public class McpServerData
    {
        public string Name { get; set; }
        public IHost Host { get; set; }
        public int Port { get; set; }
        public CancellationTokenSource CancellationTokenSource { get; set; }
        public bool IsRunning { get; set; }
        public string accessToken { get; set; }
    }

    /// <summary>
    /// Manages optional in-process MCP server hosts registered by module name.
    /// </summary>
    public class McpServerService(IServiceProvider serviceProvider)
    {
        public static Dictionary<string, McpServerData> McpServerCollection = new Dictionary<string, McpServerData>();


        /// <summary>
        /// Reserved asynchronous startup hook for host-wide MCP server initialization.
        /// The current implementation performs no work.
        /// </summary>
        public async Task Start()
        {


        }


        /// <summary>
        /// Starts a named local MCP server host when it is not already running.
        /// </summary>
        /// <param name="mcpServerName">The registration key used to identify the server.</param>
        /// <param name="version">The advertised server version.</param>
        public void Start(string mcpServerName, string version = "1.0.0")
        {
            McpServerData mcpServerData = null;

            if (McpServerCollection.ContainsKey(mcpServerName))
            {
                mcpServerData = McpServerCollection[mcpServerName];
            }
            else
            {
                mcpServerData = new McpServerData()
                {
                    Name = mcpServerName,
                    Port = 7000,
                };
                McpServerCollection[mcpServerName] = mcpServerData;
            }

            //Legacy comment translated to English.

            IHost? _extraHost = mcpServerData.Host;
            CancellationTokenSource? _cts = mcpServerData.CancellationTokenSource;
            bool _isRunning = mcpServerData.IsRunning;

            if (_isRunning) return;  //Legacy comment translated to English.
            _cts = new CancellationTokenSource();

            _extraHost = Host.CreateDefaultBuilder()
                    .ConfigureWebHostDefaults(webBuilder =>
                    {
                        webBuilder.UseKestrel()
                              .UseUrls($"http://localhost:{mcpServerData.Port}")
                              .ConfigureServices(services =>
                              {
                                  //services.AddMcpServer(opt =>
                                  //{
                                  //    opt.ServerInfo = new Implementation()
                                  //    {
                                  //        Name = mcpServerData.Name,
                                  //        Version = version,
                                  //    };
                                  //})
                                  //        //   .WithStdioServerTransport()
                                  //        .WithToolsFromAssembly();

                                  services.AddMcpServer()
                                          .WithStdioServerTransport()
                                          .WithToolsFromAssembly();

                              })
                              .Configure(app =>
                              {
                                  //Legacy comment translated to English.
                                  app.UseRouting();


                                  //Legacy comment translated to English.
                                  app.UseEndpoints(endpoints =>
                                  {

                                      //endpoints.MapGet("/", async context =>
                                      //{
                                      //    await context.Response.WriteAsync("Hello NCF");
                                      //});

                                      //IMcpServer? server = null;
                                      //SseResponseStreamTransport? transport = null;
                                      //var loggerFactory = endpoints.ServiceProvider.GetRequiredService<ILoggerFactory>();
                                      //var mcpServerOptions = endpoints.ServiceProvider.GetRequiredService<IOptions<McpServerOptions>>();

                                      //var routeGroup = endpoints.MapGroup("");

                                      //routeGroup.MapGet("/ncf-mcp-sse", async (HttpContext context, HttpResponse response, CancellationToken requestAborted) =>
                                      //{
                                      //    // check Token
                                      //    var configuredToken = mcpServerData.accessToken;

                                      //    if (string.IsNullOrEmpty(configuredToken))
                                      //    {
                                      //        context.Response.StatusCode = 500;
                                      //        await context.Response.WriteAsync("MCP access token is not configured");
                                      //        return;
                                      //    }

                                      //    if (!context.Request.Headers.TryGetValue("X-MCP-Token", out var requestToken) ||
                                      //        requestToken != configuredToken)
                                      //    {
                                      //        context.Response.StatusCode = 401;
                                      //        await context.Response.WriteAsync("Unauthorized: Invalid or missing MCP access token");
                                      //        return;
                                      //    }

                                      //    await using var localTransport = transport = new SseResponseStreamTransport(response.Body);
                                      //    await using var localServer = server = McpServerFactory.Create(transport, mcpServerOptions.Value, loggerFactory, endpoints.ServiceProvider);

                                      //    await localServer.RunAsync(requestAborted);

                                      //    response.Headers.ContentType = "text/event-stream";
                                      //    response.Headers.CacheControl = "no-cache";

                                      //    try
                                      //    {
                                      //        await transport.RunAsync(requestAborted);
                                      //    }
                                      //    catch (OperationCanceledException) when (requestAborted.IsCancellationRequested)
                                      //    {
                                      //        // RequestAborted always triggers when the client disconnects before a complete response body is written,
                                      //        // but this is how SSE connections are typically closed.
                                      //    }
                                      //});

                                      // routeGroup.MapPost("/message", async context =>
                                      // {
                                      //     if (transport is null)
                                      //     {
                                      //         await Results.BadRequest("Connect to the /ncf-mcp-sse endpoint before sending messages.").ExecuteAsync(context);
                                      //         return;
                                      //     }
                                      //
                                      //     var message = await context.Request.ReadFromJsonAsync<IJsonRpcMessage>(McpJsonUtilities.DefaultOptions, context.RequestAborted);
                                      //     if (message is null)
                                      //     {
                                      //         await Results.BadRequest("No message in request body.").ExecuteAsync(context);
                                      //         return;
                                      //     }
                                      //
                                      //     await transport.OnMessageReceivedAsync(message, context.RequestAborted);
                                      //     context.Response.StatusCode = StatusCodes.Status202Accepted;
                                      //     await context.Response.WriteAsync("Accepted");
                                      // });
                                  });

                              });
                    }).Build();

            _isRunning = true;
            Task.Run(() => _extraHost!.RunAsync(_cts.Token));
        }

        /// <summary>
        /// Cancels and disposes the named local MCP server host when it exists.
        /// </summary>
        /// <param name="mcpServerName">The registration key used to identify the server.</param>
        /// <returns>A task that completes after host shutdown is requested.</returns>
        public async Task StopAsync(string mcpServerName)
        {
            if (McpServerCollection.ContainsKey(mcpServerName) is false)
            {
                return;
            }

            var mcpServerData = McpServerCollection[mcpServerName];
            var _extraHost = mcpServerData.Host;
            var _cts = mcpServerData.CancellationTokenSource;
            if (mcpServerData.Host != null && _cts != null)
            {
                _cts.Cancel();
                await _extraHost.StopAsync();
                mcpServerData.IsRunning = false;
            }
        }
    }
}

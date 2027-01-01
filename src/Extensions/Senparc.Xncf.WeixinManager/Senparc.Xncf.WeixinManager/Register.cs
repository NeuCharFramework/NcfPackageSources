/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Register.cs
    File description: module registration and initialization logic

    Created by: Senparc - 20250712

    Modified by: Senparc - 20260702
    Change description: v0.11.0-preview2 synchronize changes within the master/main baseline and complete recursive dependency version handling

    Modified by: Senparc - 20260717
    Change description: v0.23.0-preview3 Updated module behavior and related support.

    Modified by: Senparc - 20260731
    Change description: v0.24.0-preview5 Updated module behavior and related support.

    Modified by: Senparc - 20261103
    Change description: v0.24.16 Remove DatabaseSample and related components from MCP extension

    Modified by: Senparc - 20261111
    Change description: v0.24.18 unify XNCF Register display metadata and localization resource keys

    Modified by: Senparc - 20261119
    Change description: v0.25.1 Localized Weixin account and administration surfaces

    Modified by: Senparc - 20261127
    Change description: v0.25.1.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.1-preview.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261216
    Change description: v1.1.0-preview.5 Register Weixin platform account services and administration

    Modified by: Senparc - 20261227
    Change description: Add official-account comment management services.

    Modified by: Senparc - 20261227
    Change description: Register the WeCom customer-service workflow.

    Modified by: Senparc - 20261227
    Change description: Register the legacy WeChat Pay notification workflow.

    Modified by: Senparc - 20261227
    Change description: Register the official-account media inventory workflow.

    Modified by: Senparc - 20261227
    Change description: Register the WeCom permanent-media inventory workflow.

    Modified by: Senparc - 20261231
    Change description: v1.1.2-preview.12 Register commerce, meeting, logistics and cloud workflows.

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Http;
using Microsoft.OpenApi;
using ModelContextProtocol.Protocol;
using Senparc.AI.Interfaces;
using Senparc.AI.AgentKernel;
using Senparc.CO2NET.ApiBind;
using Senparc.CO2NET.RegisterServices;
using Senparc.CO2NET.Trace;
using Senparc.CO2NET.Utilities;
using Senparc.CO2NET.WebApi;
using Senparc.CO2NET.WebApi.WebApiEngines;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Service;
using Senparc.Ncf.XncfBase;
using Senparc.Ncf.XncfBase.Database;
using Senparc.NeuChar;
using Senparc.Weixin.AspNet.MCP;
using Senparc.Weixin.AspNet.RegisterServices;
using Senparc.Weixin.Entities;
using Senparc.Weixin.MP.AdvancedAPIs.UserTag;
using Senparc.Weixin.MP.Containers;
using Senparc.Xncf.PromptRange.Domain.Services;
using Senparc.Xncf.WeixinManager.Domain.Models.AutoMapper;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Services;
using Senparc.Xncf.WeixinManager.Domain.Services.OpenPlatform;
using Senparc.Xncf.Connectors.Abstractions;
using Senparc.Xncf.WeixinManager.Connectors;
using Senparc.Xncf.WeixinManager.WeixinClaw;
using Swashbuckle.AspNetCore.Annotations;
using Swashbuckle.AspNetCore.SwaggerGen;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager
{
    [XncfRegister]
    [XncfOrder(5880)]
    public partial class Register : XncfRegisterBase, IXncfRegister
    {
        private static readonly XncfRegisterText RegisterText = XncfRegisterText.Create<WeixinManagerResource>(
            "Module.WeixinManager",
            "微信管理",
            "盛派官方微信管理后台，可快速集成微信公众号和小程序的基础管理功能。基于 Senparc.Weixin SDK：https://github.com/JeffreySu/WeiXinMPSDK");

        #region Legacy section

        public override string Name => "Senparc.Xncf.WeixinManager";

        public override string Uid => "EB84CB21-AC22-406E-0001-000000000001";


        public override string Version => "1.1.2-preview.17";


        public override string MenuName => RegisterText.MenuName;


        public override string Icon => "fa fa-weixin";


        public override string Description => RegisterText.Description;

        //public override IList<Type> Functions => new Type[] { };

        public override bool EnableMcpServer => true;

        public override IServiceCollection AddXncfModule(IServiceCollection services, IConfiguration configuration, IHostEnvironment env)
        {
            //services.AddScoped<PostModel>(ServiceProvider =>
            //{

            //});
            services.AddScoped<IAiHandler, AgentAiHandler>();
            services.AddScoped<ISenparcAiSetting, SenparcAiSetting>();
            services.AddAutoMapper(z => z.AddProfile<WeixinManagerProfile>());
            services.AddDataProtection();
            services.AddScoped<MpAccountService>();
            services.AddScoped<WeixinArticleService>();
            services.AddScoped<WeixinOfficialAccountGateway>();
            services.AddScoped<IWeixinMediaAccountProvider, MpAccountMediaAccountProvider>();
            services.AddScoped<IWeixinMediaApiClient, SenparcWeixinMediaApiClient>();
            services.AddScoped<IWeixinMediaAuditSink, WeixinMediaAuditLogSink>();
            services.AddScoped<WeixinMediaInventoryService>();
            services.AddScoped<WeixinOfficialMediaStore>();
            services.AddScoped<WeixinMediaSyncService>();
            services.AddScoped<IWeixinAnalyticsAccountProvider, MpAccountAnalyticsAccountProvider>();
            services.AddScoped<IWeixinAnalyticsApiClient, WeixinOfficialAccountGateway>();
            services.AddScoped<IWeixinAnalyticsSnapshotStore, WeixinAnalyticsSnapshotStore>();
            services.AddScoped<IWeixinAnalyticsAuditSink, WeixinAuditLogAnalyticsSink>();
            services.AddScoped<WeixinAnalyticsService>();
            services.AddScoped<WeixinOperationsService>();
            services.AddScoped<WeixinAccountLookupService>();
            services.AddScoped<WeixinPaymentLookupService>();
            services.AddScoped<WeixinCustomerServiceService>();
            services.AddScoped<WeixinUserBlacklistService>();
            services.AddScoped<WeixinOfficialKfService>();
            services.AddScoped<WeixinMiniProgramService>();
            services.AddScoped<IWeixinMiniProgramAccountProvider,
                WeixinMiniProgramAccountProvider>();
            services.AddScoped<IWeixinMiniProgramDataCubeApiClient,
                SenparcWeixinMiniProgramDataCubeApiClient>();
            services.AddScoped<IWeixinMiniProgramAnalyticsAuditSink,
                WeixinMiniProgramAnalyticsAuditLogSink>();
            services.AddScoped<WeixinMiniProgramAnalyticsService>();
            services.AddScoped<WeixinPaymentConfigurationService>();
            services.AddScoped<WeixinPaymentOrderService>();
            services.AddScoped<WeixinTenPayV3Service>();
            services.AddScoped<IWeixinPaymentNotificationVerifier, LegacyTenPayNotificationVerifier>();
            services.AddScoped<WeixinPaymentNotificationService>();
            services.AddScoped<WeixinPaymentBillService>();
            services.AddScoped<WeixinPaymentReadOnlyService>();
            services.AddScoped<WeixinOpenPlatformService>();
            services.AddScoped<WeixinOpenPlatformAuthorizerService>();
            services.AddScoped<WeixinOpenPlatformDiagnosticsService>();
            services.AddScoped<WeixinOpenPlatformCodeTemplateService>();
            services.AddScoped<WeixinMiniProgramReleaseService>();
            services.AddScoped<WeixinMiniProgramTesterService>();
            services.AddScoped<WeixinWorkDiagnosticsService>();
            services.AddScoped<WeixinWorkMessagingService>();
            services.AddScoped<IWeixinWorkMediaAccountProvider,
                WeixinWorkMediaAccountProvider>();
            services.AddScoped<IWeixinWorkMediaApiClient,
                SenparcWeixinWorkMediaApiClient>();
            services.AddScoped<IWeixinWorkMediaAuditSink,
                WeixinWorkMediaAuditLogSink>();
            services.AddScoped<WeixinWorkMediaService>();
            services.AddScoped<WeixinWorkCustomerServiceService>();
            services.AddScoped<IWeixinWorkCustomerTagAccountProvider,
                WeixinWorkCustomerTagAccountProvider>();
            services.AddScoped<IWeixinWorkCustomerTagApiClient,
                SenparcWeixinWorkCustomerTagApiClient>();
            services.AddScoped<IWeixinWorkCustomerTagAuditSink,
                WeixinWorkCustomerTagAuditLogSink>();
            services.AddScoped<WeixinWorkCustomerTagService>();
            services.AddScoped<WeixinMenuService>();
            services.AddScoped<IWeixinCommentAccountProvider, MpAccountCommentAccountProvider>();
            services.AddScoped<IWeixinCommentApiClient, SenparcWeixinCommentApiClient>();
            services.AddScoped<IWeixinCommentAuditSink, WeixinCommentAuditLogSink>();
            services.AddScoped<WeixinCommentService>();
            services.AddScoped<IWeixinSemanticAccountProvider, MpAccountSemanticAccountProvider>();
            services.AddScoped<IWeixinSemanticApiClient, SenparcWeixinSemanticApiClient>();
            services.AddScoped<IWeixinSemanticAuditSink, WeixinSemanticAuditLogSink>();
            services.AddScoped<WeixinSemanticService>();
            services.AddScoped<IWeixinMpCommerceClient, WeixinMpCommerceClient>();
            services.AddScoped<WeixinMpCommerceService>();
            services.AddScoped<WeixinWorkMeetingService>();
            services.AddScoped<IWeixinMiniProgramLogisticsClient, WeixinMiniProgramLogisticsClient>();
            services.AddScoped<WeixinMiniProgramLogisticsService>();
            services.AddScoped<IWeixinOpenPlatformCloudAccountProvider, WeixinOpenPlatformCloudAccountProvider>();
            services.AddScoped<IWeixinOpenPlatformCloudClient, WeixinOpenPlatformCloudClient>();
            services.AddScoped<WeixinOpenPlatformCloudService>();
            services.AddScoped<WeixinPlatformAccountService>();
            services.AddScoped<WeixinTokenHealthService>();
            services.AddScoped<WeixinAccountOperationService>();
            services.AddScoped<WeixinAuditLogService>();
            services.AddScoped<WeixinClawAccountService>();
            services.AddScoped<WeixinClawMessageReceiptService>();
            services.AddScoped<WeixinClawMessageRecordService>();
            services.AddScoped<WeixinClawMediaStorageService>();
            services.AddScoped<WeixinClawMediaPlaybackService>();
            services.Configure<WeixinClawHostedServiceOptions>(
                configuration.GetSection(WeixinClawHostedServiceOptions.SectionName));
            services.AddScoped<WeixinClawFileManagerBridge>();
            services.AddScoped<WeixinClawMediaService>();
            services.AddScoped<WeixinClawBindingProfileService>();
            services.AddScoped<IWeixinClawBindingProfileResolver>(
                serviceProvider => serviceProvider.GetRequiredService<WeixinClawBindingProfileService>());
            services.AddScoped<WeixinClawMessageService>();
            services.AddScoped<IWeixinClawMessageSender>(serviceProvider =>
                serviceProvider.GetRequiredService<WeixinClawMessageService>());
            services.AddScoped<WeixinClawMessageDispatcher>();
            services.AddScoped<IWeixinClawMessageHandler, WeixinClawAiMessageHandler>();
            services.AddSingleton<WeixinClawLoginService>();
            services.AddSingleton<IHttpMessageHandlerBuilderFilter, WeixinClawHttpMessageHandlerBuilderFilter>();
            services.AddHttpClient<WeixinClawApi>();
            services.AddHostedService<WeixinClawHostedService>();
            services.AddScoped<PromptItemService>();
            services.AddSingleton<IConnectorProvider, WeixinWorkCheckinConnector>();

            var autoCreateApi = false;//whetherautomaticgenerateAPI
            services.AddSenparcWeixin(configuration, env, autoCreateApi);

            return base.AddXncfModule(services, configuration, env);
        }

    /// <inheritdoc/>
    public override async Task InstallOrUpdateAsync(IServiceProvider serviceProvider, InstallOrUpdate installOrUpdate)
        {
            //update the database when installing or upgrading a version
            await XncfDatabaseDbContext.MigrateOnInstallAsync(serviceProvider, this);
        }

    /// <inheritdoc/>
    public override async Task UninstallAsync(IServiceProvider serviceProvider, Func<Task> unsinstallFunc)
        {


            #region Legacy section

            var mySenparcEntitiesType = this.TryGetXncfDatabaseDbContextType;
            WeixinSenparcEntities mySenparcEntities = serviceProvider.GetService(mySenparcEntitiesType) as WeixinSenparcEntities;

            //specify the data entities to delete

            //Note: this is a demonstration that deletes all tables created by this module during uninstallation. In production, proceed carefully and order entities by their deletion dependencies.
            var dropTableKeys = EntitySetKeys.GetEntitySetInfo(this.TryGetXncfDatabaseDbContextType).Keys.ToArray();

            var types = new[]
            {
                typeof(WeixinClawMessageReceipt),
                typeof(WeixinClawMessageRecord),
                typeof(WeixinClawBindingProfile),
                typeof(WeixinQrCodeCampaign),
                typeof(WeixinCustomerServiceMessage),
                typeof(WeixinCustomerServiceConversation),
                typeof(WeixinOpenPlatformAuthorizer),
                typeof(WeixinAnalyticsSnapshot),
                typeof(WeixinGroupMessageTask),
                typeof(WeixinTemplateMessageTask),
                typeof(WeixinMessageRecord),
                typeof(WeixinAutoReplyRule),
                typeof(WeixinMenuVersion),
                typeof(WeixinArticlePublishRecord),
                typeof(WeixinArticleVersion),
                typeof(WeixinArticle),
                typeof(WeixinMediaAsset),
                typeof(UserTag_WeixinUser),
                typeof(UserTag),
                typeof(WeixinUser),
                typeof(WeixinClawAccount),
                typeof(MpAccount)
            };
            var dropTypes = dropTableKeys
                .Where(z => !types.Contains(z))
                .ToList();
            dropTypes.AddRange(types);
            types = dropTypes.ToArray();
            //specify the data entities to delete
            await base.DropTablesAsync(serviceProvider, mySenparcEntities, types);

            #endregion

            await base.UninstallAsync(serviceProvider, unsinstallFunc).ConfigureAwait(false);
        }

    /// <inheritdoc/>
    public override IApplicationBuilder UseXncfModule(IApplicationBuilder app, IRegisterService registerService)
        {

            _ = Task.Factory.StartNew(async () =>
            {

                Senparc.Weixin.WeixinRegister.UseSenparcWeixin(null, null, senparcSetting: null);
                

                while (Ncf.Database.Register.UseNcfDatabaseSetted is false)
                {
                    await Task.Delay(1000);
                }
                

                try
                {

                    using (var scope = app.ApplicationServices.CreateScope())
                    {
                        var mpAccountService = scope.ServiceProvider.GetRequiredService<MpAccountService>();
                        await mpAccountService.ProtectLegacyCredentialsAsync().ConfigureAwait(false);
                        var allMpAccount = mpAccountService.GetAllMpAccounts();


                        var registerTasks = allMpAccount.Select(mpAccount =>
                        {
                            var entity = mpAccountService.GetAccount(mpAccount.Id);
                            return entity == null
                                ? Task.CompletedTask
                                : mpAccountService.RegisterAccessTokenAsync(entity);
                        });
                        await Task.WhenAll(registerTasks).ConfigureAwait(false);

                    }
                }
                catch (Exception ex)
                {
                    SenparcTrace.BaseExceptionLog(ex);
                }

            });

            //app.UseSwagger();
            //app.UseSwaggerUI(c =>
            //{
            //    //c.DocumentTitle = "Senparc Weixin SDK Demo API";
            //    c.InjectJavascript("/lib/jquery/dist/jquery.min.js");
            //    c.InjectJavascript("/js/swagger.js");
            //    //c.InjectJavascript("/js/tongji.js");
            //    c.DocExpansion(Swashbuckle.AspNetCore.SwaggerUI.DocExpansion.None);

            //    foreach (var neucharApiDocAssembly in WeixinApiService.WeixinApiAssemblyCollection)
            //    {


            //        var verion = WeixinApiService.WeixinApiAssemblyVersions[neucharApiDocAssembly.Key]; //neucharApiDocAssembly.Value.ImageRuntimeVersion;
            //        var docName = WeixinApiService.GetDocName(neucharApiDocAssembly.Key);

            //        //Console.WriteLine($"\tAdd {docName}");

            //        c.SwaggerEndpoint($"/swagger/{docName}/swagger.json", $"{neucharApiDocAssembly.Key} v{verion}");
            //    }

            //});

            //var apiList = Senparc.CO2NET.WebApi.FindApiService.ApiItemList;

            //app.UseEndpoints(endpoints =>
            //{
            //    endpoints.MapMcp("WeChatMcp");
            //});

            return base.UseXncfModule(app, registerService);
        }
        #endregion

        class RemoveVerbsFilter : IDocumentFilter
        {
            //public void Apply(SwaggerDocument swaggerDoc, SchemaRegistry schemaRegistry, IApiExplorer apiExplorer)
            //{
            //    foreach (PathItem path in swaggerDoc.paths.Values)
            //    {
            //        path.delete = null;
            //        //path.get = null; // leaving GET in
            //        path.head = null;
            //        path.options = null;
            //        path.patch = null;
            //        path.post = null;
            //        path.put = null;
            //    }
            //}

            /// <inheritdoc/>
            /// <remarks>
            /// The current implementation returns before the legacy platform-specific
            /// filtering block; the method is retained to satisfy the Swagger filter contract.
            /// </remarks>
            public void Apply(OpenApiDocument swaggerDoc, DocumentFilterContext context)
            {


                return;
                string platformType;
                var title = swaggerDoc.Info.Title;

                if (title.Contains(PlatformType.WeChat_OfficialAccount.ToString()))
                {
                    platformType = PlatformType.WeChat_OfficialAccount.ToString();
                }
                else if (title.Contains(PlatformType.WeChat_Work.ToString()))
                {
                    platformType = PlatformType.WeChat_Work.ToString();
                }
                else if (title.Contains(PlatformType.WeChat_Open.ToString()))
                {
                    platformType = PlatformType.WeChat_Open.ToString();
                }
                else if (title.Contains(PlatformType.WeChat_MiniProgram.ToString()))
                {
                    platformType = PlatformType.WeChat_MiniProgram.ToString();
                }
                //else if (title.Contains(PlatformType.General.ToString()))
                //{
                //    platformType = PlatformType.General.ToString();
                //}
                else
                {
                    throw new NotImplementedException(WeixinManagerResource.Format("Error.UnsupportedPlatformType", "Unsupported PlatformType. Title: {0}", title));
                }

                var pathList = swaggerDoc.Paths.Keys.ToList();

                foreach (var path in pathList)
                {
                    if (!path.Contains(platformType))
                    {

                        swaggerDoc.Paths.Remove(path);
                    }
                }

                //SwaggerOperationAttribute


                //foreach (var schema in toRemoveSchema)
                //{
                //    context.SchemaRepository.Schemas.Remove(schema.Key);
                //}
            }
        }

    /// <inheritdoc/>
    public override void AddMcpServer(IServiceCollection services, IXncfRegister xncfRegister)
        {
            //base.AddMcpServer(services, xncfRegister);

            var serverName = GetMcpServerName();

            var mcpServerBuilder = services.AddMcpServer(opt =>
            {
                opt.ServerInfo = new Implementation()
                {
                    Name = serverName,
                    Version = this.Version,
                };
            })
            .WithHttpTransport()
            //.WithTools(new[] {typeof(WeChatMcpRouter) })
            .WithToolsFromAssembly(xncfRegister.GetType().Assembly);

            XncfRegisterManager.McpServerInfoCollection[serverName] = new Ncf.XncfBase.MCP.McpServerInfo()
            {
                ServerName = serverName,
                XncfName = Name,
                XncfUid = Uid
            };
        }

    /// <inheritdoc/>
    public override void UseMcpServer(IApplicationBuilder app, IRegisterService registerService)
        {
            base.UseMcpServer(app, registerService);
        }

        //public class AuthResponsesOperationFilter : IOperationFilter
        //{
        //    public void Apply(OpenApiOperation operation, OperationFilterContext context)
        //    {

        //        var authAttributes = context.MethodInfo.DeclaringType.GetCustomAttributes(true)
        //         .Union(context.MethodInfo.GetCustomAttributes(true))
        //         .OfType<AuthorizeAttribute>().Any();

        //        if (authAttributes)
        //        {


        //            operation.Security = new List<OpenApiSecurityRequirement>
        //            {
        //                new OpenApiSecurityRequirement { { new OpenApiSecurityScheme() {  Name= "oauth2" }, new[] { "swagger_api" } }}
        //            };
        //        }
        //    }
        //}

    }
}

/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Register.cs
    File description: Senparc.Xncf.NeuCharChat related implementation

    Created by: Senparc - 20261128

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 enhance workspace runtime capabilities in NeuCharChat

    Modified by: Senparc - 20261203
    Change description: v1.0.1-preview.3 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.2-preview.4 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261227
    Change description: v1.2.0-preview.9 Extend Senparc.Xncf.NeuCharChat capabilities and integration behavior.

    Modified by: Senparc - 20270102
    Change description: v1.2.1-preview.11 Refine responsive chat layout and align user messages.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Senparc.CO2NET.RegisterServices;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.XncfBase;
using Senparc.Ncf.XncfBase.ChatTools;
using Senparc.Ncf.XncfBase.Database;
using Senparc.Xncf.NeuCharChat.ACL;
using Senparc.Xncf.NeuCharChat.Domain.Services;
using Senparc.Xncf.NeuCharChat.Domain.Services.AIPlugins;
using Senparc.Xncf.NeuCharChat.OHS.Local.AppService;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace Senparc.Xncf.NeuCharChat;

[XncfRegister]
[XncfOrder(5985)]
public partial class Register : XncfRegisterBase, IXncfRegister
{
    private static readonly XncfRegisterText RegisterText =
        XncfRegisterText.Create<NeuCharChatResource>(
            "Module.NeuCharChat",
            "NeuCharChat",
            "独立的 AI 对话、记忆、Workspace 和 Agent Harness 模块");

    public override string Name => "Senparc.Xncf.NeuCharChat";
    public override string Uid => "6A9C0A2B-AB1F-4C7D-9B0A-9E0C4A8F1B21";
    public override string Version => "1.2.1-preview.11";
    public override string MenuName => RegisterText.MenuName;
    public override string Icon => "fa fa-comments";
    public override string Description => RegisterText.Description;

    public override async Task InstallOrUpdateAsync(
        IServiceProvider serviceProvider,
        InstallOrUpdate installOrUpdate)
    {
        await XncfDatabaseDbContext.MigrateOnInstallAsync(serviceProvider, this)
            .ConfigureAwait(false);
        var db = serviceProvider.GetService(TryGetXncfDatabaseDbContextType)
            as Microsoft.EntityFrameworkCore.DbContext;
        await NeuCharChatLegacyDataMigration.TryMigrateAsync(
            db,
            serviceProvider.GetService<Microsoft.Extensions.Logging.ILogger<Register>>())
            .ConfigureAwait(false);
        await base.InstallOrUpdateAsync(serviceProvider, installOrUpdate)
            .ConfigureAwait(false);
    }

    public override async Task UninstallAsync(
        IServiceProvider serviceProvider,
        Func<Task> uninstallFunc)
    {
        var dbContext = serviceProvider.GetService(TryGetXncfDatabaseDbContextType)
            as XncfDatabaseDbContext;
        var entitySetKeys = EntitySetKeys.GetEntitySetInfo(TryGetXncfDatabaseDbContextType)
            .Keys
            .ToArray();
        await base.DropTablesAsync(serviceProvider, dbContext, entitySetKeys)
            .ConfigureAwait(false);
        await base.UninstallAsync(serviceProvider, uninstallFunc)
            .ConfigureAwait(false);
    }

    public override IServiceCollection AddXncfModule(
        IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment env)
    {
        services.AddScoped<INeuCharChatSessionRepository, NeuCharChatSessionRepository>();
        services.AddScoped<INeuCharChatMessageRepository, NeuCharChatMessageRepository>();
        services.AddScoped<INeuCharChatSessionModuleRepository, NeuCharChatSessionModuleRepository>();
        services.AddScoped<INeuCharChatSessionWorkflowRepository, NeuCharChatSessionWorkflowRepository>();
        services.AddScoped<INeuCharChatTrajectoryRepository, NeuCharChatTrajectoryRepository>();
        services.AddScoped<INeuCharChatTrajectoryEventRepository, NeuCharChatTrajectoryEventRepository>();

        services.AddScoped<NeuCharChatSessionService>();
        services.AddScoped<NeuCharChatMessageService>();
        services.AddScoped<NeuCharChatSessionModuleService>();
        services.AddScoped<NeuCharChatSessionWorkflowService>();
        services.AddScoped<NeuCharChatTrajectoryService>();
        services.AddScoped<NeuCharChatTrajectoryEventService>();
        services.AddScoped<Senparc.Xncf.AIKernel.Domain.Models.FineTuning.IFineTuningBehaviorEvidenceProvider,
            NeuCharChatFineTuningEvidenceProvider>();
        services.AddScoped<Senparc.Xncf.AIKernel.Abstractions.Training.ITrainingEvidenceSource,
            NeuCharChatFineTuningEvidenceProvider>();
        services.AddScoped<NeuCharChatAiService>();
        services.AddSingleton<OllamaModelCapabilityService>();
        services.AddHttpClient(OllamaModelCapabilityService.HttpClientName, client =>
            client.Timeout = TimeSpan.FromSeconds(5));
        services.AddScoped<INeuBellModuleAvailabilityService, NeuBellModuleAvailabilityService>();
        services.AddSingleton<NeuCharChatRunRegistry>();
        services.AddSingleton<NeuCharChatMemoryStore>();
        services.AddScoped<INeuCharChatMemoryStore>(provider => new NeuCharChatMemoryDatabaseStore(
            provider.GetRequiredService<Senparc.Ncf.Core.Models.INcfDbData>().BaseDataContext,
            provider.GetRequiredService<NeuCharChatMemoryStore>(),
            provider.GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>()));
        services.AddScoped<NeuCharChatMemoryService>();
        services.AddScoped<NeuCharChatWorkspaceAssetService>();
        services.AddSingleton<WorkspaceAssetPreviewBuilder>();
        services.AddSingleton<WorkspaceAssetShareStore>();
        services.AddSingleton<WorkspaceAssetCapabilityStore>();
        services.AddSingleton<WorkspaceDocumentReader>();
        services.AddSingleton<WorkspaceOfficePreviewBuilder>();
        services.AddSingleton<WorkspaceRtfPreviewBuilder>();
        services.AddScoped<NeuCharChatAttachmentService>();
        services.AddScoped<NeuCharChatAppService>();
        services.AddScoped<NeuCharChatPromptReferenceAppService>();
        services.AddScoped<Senparc.Xncf.MCP.Abstractions.INcfSystemMcpBridge, NeuCharChatSystemMcpBridge>();

        return base.AddXncfModule(services, configuration, env);
    }

    public override IApplicationBuilder UseXncfModule(
        IApplicationBuilder app,
        IRegisterService registerService)
    {
        var files = new ManifestEmbeddedFileProvider(
            Assembly.GetExecutingAssembly(),
            "wwwroot");
        var environment = app.ApplicationServices.GetRequiredService<IWebHostEnvironment>();
        // Keep embedded XNCF assets visible to both static serving and asp-append-version hashing.
        environment.WebRootFileProvider = new CompositeFileProvider(
            environment.WebRootFileProvider,
            files);
        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = files
        });
        return base.UseXncfModule(app, registerService);
    }
}

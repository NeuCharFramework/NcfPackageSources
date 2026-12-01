/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: Register.cs
    File description: Senparc.Xncf.NeuChar related implementation

    Created by: Senparc - 20261128

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 enhance workspace runtime capabilities in NeuChar

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Senparc.CO2NET.RegisterServices;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.XncfBase;
using Senparc.Ncf.XncfBase.ChatTools;
using Senparc.Ncf.XncfBase.Database;
using Senparc.Xncf.NeuChar.ACL;
using Senparc.Xncf.NeuChar.Domain.Services;
using Senparc.Xncf.NeuChar.Domain.Services.AIPlugins;
using Senparc.Xncf.NeuChar.OHS.Local.AppService;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace Senparc.Xncf.NeuChar;

[XncfRegister]
[XncfOrder(5985)]
public partial class Register : XncfRegisterBase, IXncfRegister
{
    private static readonly XncfRegisterText RegisterText =
        XncfRegisterText.Create<NeuCharResource>(
            "Module.NeuChar",
            "NeuChar",
            "独立的 AI 对话、记忆、Workspace 和 Agent Harness 模块");

    public override string Name => "Senparc.Xncf.NeuChar";
    public override string Uid => "6A9C0A2B-AB1F-4C7D-9B0A-9E0C4A8F1B21";
    public override string Version => "1.0.0-preview.1";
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
        await NeuCharLegacyDataMigration.TryMigrateAsync(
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
        services.AddScoped<INeuCharSessionRepository, NeuCharSessionRepository>();
        services.AddScoped<INeuCharMessageRepository, NeuCharMessageRepository>();
        services.AddScoped<INeuCharSessionModuleRepository, NeuCharSessionModuleRepository>();
        services.AddScoped<INeuCharSessionWorkflowRepository, NeuCharSessionWorkflowRepository>();
        services.AddScoped<INeuCharTrajectoryRepository, NeuCharTrajectoryRepository>();
        services.AddScoped<INeuCharTrajectoryEventRepository, NeuCharTrajectoryEventRepository>();

        services.AddScoped<NeuCharSessionService>();
        services.AddScoped<NeuCharMessageService>();
        services.AddScoped<NeuCharSessionModuleService>();
        services.AddScoped<NeuCharSessionWorkflowService>();
        services.AddScoped<NeuCharTrajectoryService>();
        services.AddScoped<NeuCharTrajectoryEventService>();
        services.AddScoped<NeuCharAiService>();
        services.AddSingleton<OllamaModelCapabilityService>();
        services.AddHttpClient(OllamaModelCapabilityService.HttpClientName, client =>
            client.Timeout = TimeSpan.FromSeconds(5));
        services.AddScoped<INeuBellModuleAvailabilityService, NeuBellModuleAvailabilityService>();
        services.AddSingleton<NeuCharRunRegistry>();
        services.AddSingleton<NeuCharMemoryStore>();
        services.AddScoped<INeuCharMemoryStore>(provider => new NeuCharMemoryDatabaseStore(
            provider.GetRequiredService<Senparc.Ncf.Core.Models.INcfDbData>().BaseDataContext,
            provider.GetRequiredService<NeuCharMemoryStore>(),
            provider.GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>()));
        services.AddScoped<NeuCharMemoryService>();
        services.AddScoped<NeuCharWorkspaceAssetService>();
        services.AddSingleton<WorkspaceAssetPreviewBuilder>();
        services.AddSingleton<WorkspaceAssetShareStore>();
        services.AddSingleton<WorkspaceAssetCapabilityStore>();
        services.AddSingleton<WorkspaceDocumentReader>();
        services.AddSingleton<WorkspaceOfficePreviewBuilder>();
        services.AddScoped<NeuCharAttachmentService>();
        services.AddScoped<NeuCharAppService>();
        services.AddScoped<NeuCharPromptReferenceAppService>();

        return base.AddXncfModule(services, configuration, env);
    }

    public override IApplicationBuilder UseXncfModule(
        IApplicationBuilder app,
        IRegisterService registerService)
    {
        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new ManifestEmbeddedFileProvider(
                Assembly.GetExecutingAssembly(),
                "wwwroot")
        });
        return base.UseXncfModule(app, registerService);
    }
}

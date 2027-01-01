/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Register.cs
    File description: Senparc.Xncf.WorkBuddy related implementation

    Created by: Senparc - 20261209

    Modified by: Senparc - 20261227
    Change description: v0.1.1-preview.11 Extend WorkBuddy integration and administration capabilities.

    Modified by: Senparc - 20270102
    Change description: v0.2.0-preview.13 Clarify WorkBuddy and CodeBuddy connector identity in administration.

----------------------------------------------------------------*/

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.XncfBase;
using Senparc.Xncf.WorkBuddy.Application.ChatTools;
using Senparc.Xncf.WorkBuddy.Domain.Services;
using Senparc.Xncf.WorkBuddy.OHS.Local;

namespace Senparc.Xncf.WorkBuddy;

[XncfRegister]
[XncfOrder(5867)]
public sealed partial class Register : XncfRegisterBase, IXncfRegister
{
    public override string Name => "Senparc.Xncf.WorkBuddy";
    public override string Uid => "A3E7D0B2-4B4F-4D44-9A2C-7C4A1E6B8F20";
    public override string Version => "0.2.0-preview.13";
    public override string MenuName => "WorkBuddy";
    public override string Icon => "fa fa-terminal";
    public override string Description => "Connect to WorkBuddy Managed Agents and CodeBuddy Code from NCF.";

    public override IServiceCollection AddXncfModule(
        IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment env)
    {
        services.AddHttpClient("WorkBuddy");
        services.AddHttpClient("WorkBuddyEnterprise");
        services.AddSingleton<WorkBuddyRunService>();
        services.AddSingleton<WorkBuddyEnterpriseService>();
        services.AddScoped<WorkBuddyChatToolAppService>();
        services.AddScoped<WorkBuddyTestAppService>();
        services.AddScoped<CodeBuddyConnector>();
        services.AddScoped<WorkBuddyConnector>();
        AddChatToolServices(services);
        return base.AddXncfModule(services, configuration, env);
    }

    public override Task InstallOrUpdateAsync(IServiceProvider serviceProvider, InstallOrUpdate installOrUpdate)
        => Task.CompletedTask;
}

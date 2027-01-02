/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Register.cs
    File description: localized display metadata for XNCF registration

    Created by: Senparc - 20261111

    Modified by: Senparc - 20261111
    Change description: v0.1.0 unify XNCF Register display metadata and localization resource keys

    Modified by: Senparc - 20261119
    Change description: v0.1.1 Updated module behavior, localization metadata, and English source comments

    Modified by: Senparc - 20261127
    Change description: v0.1.1.4 Extend MCP connector management and localization coverage.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Extend MCP connector management and localization coverage.

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.2 Add Microsoft 365 OAuth Connector registration

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261227
    Change description: v1.1.0-preview.5 Extend Senparc.Xncf.Connectors capabilities and integration behavior.

    Modified by: Senparc - 20270102
    Change description: v1.1.1-preview.6 Dependency update from Senparc.Ncf.DatabasePlant to 1.0.2-preview.4

----------------------------------------------------------------*/

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.XncfBase;
using Senparc.Ncf.XncfBase.Database;
using Senparc.Xncf.Connectors.Abstractions;
using Senparc.Xncf.Connectors.Domain.Models.DatabaseModel;
using Senparc.Xncf.Connectors.Domain.Services;
using Senparc.Xncf.Connectors.OHS.Local;
using Senparc.Xncf.WorkBuddy.Domain.Services;

namespace Senparc.Xncf.Connectors;

[XncfRegister]
[XncfOrder(5868)]
public sealed partial class Register : XncfRegisterBase, IXncfRegister
{
    private static readonly XncfRegisterText RegisterText =
        XncfRegisterText.Create<ConnectorsResource>(
            "Module.Connectors",
            "Connectors",
            "Configure external tools as selectable connectors. After an account is configured, Chat, Workflow, and Agent templates can use them according to permissions.");

    public override string Name => "Senparc.Xncf.Connectors";

    public override string Uid => "C4E8A1D2-7B63-4F05-9A18-2D6E0B5C7F41";

    public override string Version => "1.1.1-preview.6";

    public override string MenuName => RegisterText.MenuName;

    public override string Icon => "fa fa-plug";

    public override string Description => RegisterText.Description;

    /// <inheritdoc />
    public override IServiceCollection AddXncfModule(
        IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment env)
    {
        services.AddDataProtection();
        services.AddHttpContextAccessor();
        services.AddScoped<ConnectorsSenparcEntities>(serviceProvider =>
            (ConnectorsSenparcEntities)serviceProvider.GetRequiredService(TryGetXncfDatabaseDbContextType));
        services.AddScoped<ConnectorSecretProtector>();
        services.AddHttpClient();
        services.AddScoped<Microsoft365TokenStore>();
        services.AddScoped<Microsoft365ConnectorService>();
        services.AddScoped<IConnectorProvider, Microsoft365Connector>();
        services.AddScoped<CodeBuddyConnector>();
        services.AddScoped<IConnectorProvider>(provider =>
            provider.GetRequiredService<CodeBuddyConnector>());
        services.AddScoped<WorkBuddyConnector>();
        services.AddScoped<IConnectorProvider>(provider =>
            provider.GetRequiredService<WorkBuddyConnector>());
        services.AddScoped<ConnectorGateway>();
        services.AddScoped<IConnectorGateway>(serviceProvider => serviceProvider.GetRequiredService<ConnectorGateway>());
        services.AddScoped<ConnectorAppService>();
        return base.AddXncfModule(services, configuration, env);
    }

    /// <inheritdoc />
    public override Task InstallOrUpdateAsync(IServiceProvider serviceProvider, InstallOrUpdate installOrUpdate)
        => XncfDatabaseDbContext.MigrateOnInstallAsync(serviceProvider, this);
}

/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: XncfModulesInventoryRequestHandler.cs
    File description: XncfModulesInventoryRequestHandler related implementation

    Created by: Senparc - 20260510

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261119
    Change description: v0.41.10 Localized XNCF Builder tools and template surfaces

    Modified by: Senparc - 20261127
    Change description: v0.42.0.0 add MCP endpoint gateway and tool invocation contracts

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Applied standardized copyright headers, XML documentation, and localization metadata across touch...

    Modified by: Senparc - 20261206
    Change description: v1.0.2-preview.3 refactor inventory item handling and improve error reporting in package generation

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Senparc.Ncf.XncfBase;
using Senparc.Ncf.Shared.Abstractions.Events;
using Senparc.Xncf.XncfBuilder.Abstractions.Events;
using Senparc.Xncf.XncfModuleManager.Domain.Services;
using InventoryItem = Senparc.Xncf.XncfBuilder.Abstractions.Events.XncfModuleInventoryItem;

namespace Senparc.Xncf.XncfBuilder.Application.EventHandlers
{
    /// <summary>
    /// Handles inventory requests by comparing registered module versions with persisted module records.
    /// </summary>
    public class XncfModulesInventoryRequestHandler : IIntegrationEventHandler<XncfModulesInventoryRequestEvent>
    {
        private readonly XncfModuleServiceExtension _xncfModuleServiceExtension;
        private readonly IEventBus _eventBus;
        private readonly ILogger<XncfModulesInventoryRequestHandler> _logger;

        public XncfModulesInventoryRequestHandler(
            XncfModuleServiceExtension xncfModuleServiceExtension,
            IEventBus eventBus,
            ILogger<XncfModulesInventoryRequestHandler> logger)
        {
            _xncfModuleServiceExtension = xncfModuleServiceExtension;
            _eventBus = eventBus;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task Handle(XncfModulesInventoryRequestEvent @event, CancellationToken cancellationToken)
        {
            _logger.LogInformation("XncfModulesInventoryRequestHandler: RequestId={RequestId}", @event.RequestId);

            try
            {
                var dbModules = await _xncfModuleServiceExtension.GetFullListAsync(z => true).ConfigureAwait(false);
                var registers = XncfRegisterManager.RegisterList
                    .Where(z => !z.IgnoreInstall)
                    .OrderBy(z => z.MenuName)
                    .ToList();

                var installed = new List<InventoryItem>();
                var notInstalled = new List<InventoryItem>();

                foreach (var reg in registers)
                {
                    var mod = dbModules.FirstOrDefault(m => m.Uid == reg.Uid);
                    if (mod != null && string.Equals(mod.Version, reg.Version, StringComparison.Ordinal))
                    {
                        installed.Add(new InventoryItem(
                            reg.MenuName,
                            reg.Name,
                            reg.Uid,
                            reg.Version,
                            mod.Version,
                            mod.State.ToString()));
                    }
                    else
                    {
                        var stateDesc = mod == null
                            ? "未安装"
                            : $"未对齐（库版本 {mod.Version}，程序集版本 {reg.Version}）";
                        notInstalled.Add(new InventoryItem(
                            reg.MenuName,
                            reg.Name,
                            reg.Uid,
                            reg.Version,
                            mod?.Version,
                            stateDesc));
                    }
                }

                var response = new XncfModulesInventoryResponseEvent(
                    @event.RequestId,
                    true,
                    $"已扫描 {registers.Count} 个可安装模块：已安装当前版本 {installed.Count} 个，其余 {notInstalled.Count} 个。",
                    installed.ToArray(),
                    notInstalled.ToArray());

                await _eventBus.PublishDerivedAsync(response, @event, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "XncfModulesInventoryRequestHandler failed");
                var response = new XncfModulesInventoryResponseEvent(
                    @event.RequestId,
                    false,
                    ex.Message,
                    Array.Empty<InventoryItem>(),
                    Array.Empty<InventoryItem>());
                await _eventBus.PublishDerivedAsync(response, @event, cancellationToken).ConfigureAwait(false);
            }
        }
    }
}

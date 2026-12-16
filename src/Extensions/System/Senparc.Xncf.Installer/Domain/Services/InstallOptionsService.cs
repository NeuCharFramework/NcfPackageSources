/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: InstallOptionsService.cs
    File description: Related implementation.

    Created by: Senparc - 20240312

    Modified by: Senparc - 20260724
    Change description: v0.4.0 Updated module behavior and related support.

    Modified by: Senparc - 20260729
    Change description: v0.4.1 Updated module behavior and related support.

    Modified by: Senparc - 20261103
    Change description: v0.5.12 Updated module behavior and related support.

    Modified by: Copilot - 20261214
    Change description: Mark and validate host-required modules.

    Modified by: Senparc - 20261215
    Change description: v1.1.0-preview.5 Improve installer module selection and localization.

    Modified by: Copilot - 20261216
    Change description: Remove the unused Admin namespace dependency.

----------------------------------------------------------------*/
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Senparc.CO2NET;
using Senparc.CO2NET.Cache;
using Senparc.CO2NET.Extensions;
using Senparc.Ncf.Core.Cache;
using Senparc.Ncf.Core.Config;
using Senparc.Ncf.Core.Exceptions;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Core.Utility;
using Senparc.Ncf.Log;
using Senparc.Ncf.XncfBase;
using Senparc.Xncf.Installer.Domain.Dto;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

namespace Senparc.Xncf.Installer.Domain.Services
{
    public class InstallOptionsService
    {
        private static readonly HashSet<string> DefaultSelectedModuleUids = new(StringComparer.OrdinalIgnoreCase)
        {
            SiteConfig.SYSTEM_XNCF_MODULE_AREAS_ADMIN_UID,
            "C6175B8E-9F79-4053-9523-F8E4AC0C3E18", // Senparc.Xncf.PromptRange
            "C2E1F87F-2DCE-4921-87CE-36923ED0D6EA", // Senparc.Xncf.XncfBuilder
            "149D8021-1783-4FC9-97A8-F1A1BA60245B", // Senparc.Xncf.MCP
            "796D12D8-580B-40F3-A6E8-A5D9D2EABB69", // Senparc.Xncf.AIKernel
            "D858D7FA-775A-4690-9023-CFB0B3B84994", // Senparc.Xncf.AgentsManager
            "E9A9D870-A285-4BCE-9D4D-26A219C41252", // Senparc.Xncf.DesktopBridge
            "9D0AA0B5-1E76-4BA3-96A0-4BE1A8D6A6E7", // Senparc.Xncf.Workspace
            "5F972F29-A2A5-4A87-B5B8-2FE758AA457B", // Senparc.Xncf.NeuCharWorkflow
            "BC7769FE-E094-4EAF-9B1F-D82670D1D691", // Senparc.Xncf.FileManager
            "C4E8A1D2-7B63-4F05-9A18-2D6E0B5C7F41"  // Senparc.Xncf.Connectors
        };

        private readonly IServiceProvider _serviceProvider;
        private readonly SenparcCoreSetting _senparcCoreSetting;
        private readonly InstallerModuleRequirements _moduleRequirements;
        /// <summary>
        /// Initializes installer defaults and core settings access.
        /// </summary>
        /// <param name="serviceProvider">Dependency-injection provider.</param>
        /// <param name="senparcCoreSetting">Core configuration options.</param>
        public InstallOptionsService(IServiceProvider serviceProvider, IOptions<SenparcCoreSetting> senparcCoreSetting,
            IOptions<InstallerModuleRequirements> moduleRequirements)
        {
            this._serviceProvider = serviceProvider;
            this._senparcCoreSetting = senparcCoreSetting.Value;
            this._moduleRequirements = moduleRequirements.Value;



        }

        /// <summary>
        /// Generates the default administrator username used by first-time installation.
        /// </summary>
        /// <returns>A randomized default administrator username.</returns>
        public string GetDefaultAdminUserName()
        {
            return $"SenparcCoreAdmin{new Random().Next(100).ToString("00")}";
        }

        /// <summary>
        /// Returns the default system display name.
        /// </summary>
        /// <returns>The default NCF system name.</returns>
        public string GetDefaultSystemName()
        {
            return "NCF - Template Project";
        }

        /// <summary>
        /// Resolves the configured client database connection string.
        /// </summary>
        /// <returns>The current client connection string.</returns>
        public string GetDbConnectionString()
        {
            //string dbConfigName = SenparcDatabaseConnectionConfigs.GetFullDatabaseName(_senparcCoreSetting.DatabaseName);
            return SenparcDatabaseConnectionConfigs.GetClientConnectionString();
        }
        /// <summary>
        /// Returns installable XNCF module metadata with default-selection flags.
        /// </summary>
        /// <returns>The available module DTO list.</returns>
        public List<XncfRegisterDto> GetModules()
        {

            Senparc.Xncf.Tenant.Register tenantRegister = new Senparc.Xncf.Tenant.Register();

            Senparc.Xncf.SystemCore.Register systemCoreRegister = new Senparc.Xncf.SystemCore.Register();

            Senparc.Xncf.SystemManager.Register systemManagerRegister = new Senparc.Xncf.SystemManager.Register();

            Senparc.Xncf.SystemPermission.Register systemPermissionRegister = new Senparc.Xncf.SystemPermission.Register();

            Senparc.Xncf.XncfModuleManager.Register xncfModuleManagerRegister = new Senparc.Xncf.XncfModuleManager.Register();

            Senparc.Xncf.AreasBase.Register areasBaseRegister = new Senparc.Xncf.AreasBase.Register();

            Senparc.Xncf.Installer.Register installerRegister = new Senparc.Xncf.Installer.Register();

            Senparc.Xncf.Menu.Register menuRegister = new Senparc.Xncf.Menu.Register();
            var newXncfRegisters = XncfRegisterManager.RegisterList.Where(s => s.Uid!= tenantRegister.Uid && s.Uid!= systemCoreRegister.Uid && s.Uid!= systemManagerRegister.Uid
            && s.Uid!= systemPermissionRegister.Uid && s.Uid!= xncfModuleManagerRegister.Uid && s.Uid!= areasBaseRegister.Uid && s.Uid!= installerRegister.Uid && s.Uid != menuRegister.Uid).ToList();
            var needXncfRegisters = new List<XncfRegisterDto>();
            foreach (var item in newXncfRegisters)
            {
                var needXncfRegister = new XncfRegisterDto()
                {
                    IgnoreInstall = item.IgnoreInstall,
                    IsRequired = _moduleRequirements.RequiredModuleUids.Contains(item.Uid, StringComparer.OrdinalIgnoreCase),
                    SelectedByDefault = DefaultSelectedModuleUids.Contains(item.Uid) ||
                        _moduleRequirements.RequiredModuleUids.Contains(item.Uid, StringComparer.OrdinalIgnoreCase),
                    Uid = item.Uid,
                    Icon = item.Icon,
                    MenuName = item.MenuName,
                    Name = item.Name,
                    Version = item.Version,
                    Description = item.Description
                };
                needXncfRegisters.Add(needXncfRegister);
            }
            return needXncfRegisters;
        }

        public List<string> ResolveModuleSelections(IEnumerable<string> selectedUids)
        {
            return _moduleRequirements.ResolveSelections(
                GetModules().Where(module => !module.IgnoreInstall).Select(module => module.Uid),
                selectedUids);
        }

        /// <summary>
        /// Persists a changed database connection string and clears the cached configuration.
        /// </summary>
        /// <param name="dbConnectionString">The replacement database connection string.</param>
        /// <exception cref="NcfExceptionBase">Thrown when the configured database entry cannot be found.</exception>
        public void ResetDbConnectionString(string dbConnectionString)
        {
            if (dbConnectionString == GetDbConnectionString())
            {
                return;
            }

            string dbConfigName = SenparcDatabaseConnectionConfigs.GetFullDatabaseName(_senparcCoreSetting.DatabaseName);

            try
            {
                XmlDataContext xmlCtx = new XmlDataContext(SiteConfig.SenparcConfigDirctory);
                var list = xmlCtx.GetXmlList<SenparcConfig>();
                var modifyItem = list.FirstOrDefault(z => z.Name == dbConfigName);
                if (modifyItem == null)
                {
                    throw new NcfExceptionBase($"找不到数据库配置：{dbConfigName}");
                }
                modifyItem.ConnectionStringFull = dbConnectionString;

                xmlCtx.Save<SenparcConfig>(list);
            }
            catch (Exception e)
            {
                Console.WriteLine("=== NCF === 修改数据库配置错误：" + e.ToString());
                LogUtility.WebLogger.ErrorFormat("SenparcConfigs.Configs 修改错误：" + e.Message, e);
                throw;
            }


            MethodCache.ClearMethodCache<ConcurrentDictionary<string, SenparcConfig>>(SenparcDatabaseConnectionConfigs.SENPARC_CONFIG_KEY);

            _ = SenparcDatabaseConnectionConfigs.Configs.ToJson();
        }
    }
}

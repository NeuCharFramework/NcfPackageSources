/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: XncfModuleServiceExtension.cs
    File description: XncfModuleServiceExtension related implementation

    Created by: Senparc - 20211128

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261001
    Change description: Updated module behavior and related support.

    Modified by: Senparc - 20261103
    Change description: v0.15.11 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.15.14 Updated module behavior, localization metadata, and English source comments

    Modified by: Senparc - 20261127
    Change description: v0.15.14.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261227
    Change description: v1.1.1-preview.6 Recover existing module menu entries when rebuilding admin navigation.

----------------------------------------------------------------*/


using Senparc.CO2NET.Extensions;
using Senparc.CO2NET.Trace;
using Senparc.Ncf.Core.Config;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Core.Models.DataBaseModel;
using Senparc.Ncf.Repository;
using Senparc.Ncf.Service;
using Senparc.Ncf.XncfBase;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Senparc.Xncf.XncfModuleManager.Models;

namespace Senparc.Xncf.XncfModuleManager.Domain.Services
{
    /// <summary>
    /// Extends XNCF module persistence with installation, menu, and version-state operations.
    /// </summary>
    public class XncfModuleServiceExtension : XncfModuleService
    {
        private readonly Lazy<SysMenuService> _sysMenuService;
        private readonly Lazy<SysRoleService> _sysRoleService;

        /// <summary>
        /// Builds the module-manager start URL for a registration.
        /// </summary>
        /// <param name="register">The registered XNCF module.</param>
        /// <returns>The administration start URL.</returns>
        private string GetStartUrl(IXncfRegister register)
        {
            return $"/Admin/XncfModule/Start/?uid={register.Uid}";
        }

        /// <summary>
        /// Initializes module persistence and lazy menu/role services.
        /// </summary>
        /// <param name="repo">The XNCF module repository.</param>
        /// <param name="sysMenuService">The menu service.</param>
        /// <param name="sysRoleService">The role service.</param>
        /// <param name="serviceProvider">The dependency provider.</param>
        public XncfModuleServiceExtension(IRepositoryBase<XncfModule> repo, Lazy<SysMenuService> sysMenuService, Lazy<SysRoleService> sysRoleService, IServiceProvider serviceProvider) : base(repo, serviceProvider)
        {
            _sysMenuService = sysMenuService;
            this._sysRoleService = sysRoleService;
        }

        /// <summary>
        /// Scans and installs or updates one registered module, optionally creating its
        /// administration menu and permissions.
        /// </summary>
        /// <param name="uid">The registered module UID.</param>
        /// <param name="addMenu">Whether to install or update the module menu.</param>
        /// <returns>The current module list, scan result, and install/update decision.</returns>
        /// <exception cref="Exception">Thrown when the module is missing or already installed at the same version.</exception>
        //public async Task<Tuple<PagedList<XncfModule>, string, InstallOrUpdate?>> InstallModuleAsync(string uid)
        public async Task<(PagedList<XncfModule> XncfModuleList, string scanAndInstallResult, InstallOrUpdate? InstallOrUpdate)> InstallModuleAsync(string uid, bool addMenu = true)
        {
            if (uid.IsNullOrEmpty())
            {
                throw new Exception("模块不存在！");
            }

            var xncfRegister = XncfRegisterManager.RegisterList.FirstOrDefault(z => z.Uid == uid);
            if (xncfRegister == null)
            {
                throw new Exception("模块不存在！");
            }

            var xncfModule = await base.GetObjectAsync(z => z.Uid == xncfRegister.Uid && z.Version == xncfRegister.Version).ConfigureAwait(false);
            if (xncfModule != null)
            {
                throw new Exception("相同版本模块已安装，无需重复安装！");
            }



            PagedList<XncfModule> xncfModules = await base.GetObjectListAsync(1, 999, z => true, z => z.AddTime, Ncf.Core.Enums.OrderingType.Descending).ConfigureAwait(false);

            var xncfModuleDtos = xncfModules.Select(z => base.Mapper.Map<CreateOrUpdate_XncfModuleDto>(z)).ToList();

            //var se = _serviceProvider.GetService(typeof(BasePoolEntities_SqlServer));


            InstallOrUpdate? installOrUpdateValue = null;
            var result = await Senparc.Ncf.XncfBase.Register.ScanAndInstall(xncfModuleDtos, _serviceProvider, async (register, installOrUpdate) =>
            {
                installOrUpdateValue = installOrUpdate;
                if (addMenu)
                {
                    await InstallMenuAsync(register, installOrUpdate);
                }

            }, uid).ConfigureAwait(false);


            var installOrUpdateMsg = installOrUpdateValue.HasValue
                                        ? (installOrUpdateValue.Value == InstallOrUpdate.Install ? "安装" : "更新")
                                        : "失败";
            SenparcTrace.SendCustomLog($"安装或更新模块（{installOrUpdateMsg}）", result.ToString());
            return (xncfModules, result, installOrUpdateValue);
        }

        /// <summary>
        /// Creates or updates the administration menu and administrator permission for a module.
        /// </summary>
        /// <param name="register">The module registration.</param>
        /// <param name="installOrUpdate">Whether this is a first install or an update.</param>
        public async Task InstallMenuAsync(IXncfRegister register, InstallOrUpdate installOrUpdate)
        {
            var topMenu = await _sysMenuService.Value.GetObjectAsync(z => z.MenuName == "扩展模块").ConfigureAwait(false);
            var startUrl = GetStartUrl(register);
            var currentMenu = await _sysMenuService.Value.GetObjectAsync(z => z.ParentId == topMenu.Id && z.Url == startUrl).ConfigureAwait(false);
            if (currentMenu == null)
            {
                var installedModule = await base.GetObjectAsync(z => z.Uid == register.Uid).ConfigureAwait(false);
                if (installedModule != null && !installedModule.MenuId.IsNullOrEmpty())
                {
                    currentMenu = await _sysMenuService.Value
                        .GetObjectAsync(z => z.Id == installedModule.MenuId)
                        .ConfigureAwait(false);
                }
            }

            SysMenuDto menuDto;

            if (installOrUpdate == InstallOrUpdate.Update && currentMenu != null)
            {

                menuDto = _sysMenuService.Value.Mapper.Map<SysMenuDto>(currentMenu);
                menuDto.MenuName = register.MenuName;//updatemenu name
                menuDto.Icon = register.Icon;
                menuDto.Url = startUrl;
            }
            else
            {

                var icon = register.Icon.IsNullOrEmpty() ? "fa fa-bars" : register.Icon;
                var order = 20;
                switch (register.Uid)
                {
                    case SiteConfig.SYSTEM_XNCF_MODULE_SERVICE_MANAGER_UID:
                        order = 160;
                        break;
                    case SiteConfig.SYSTEM_XNCF_MODULE_AREAS_ADMIN_UID:
                        order = 150;
                        break;
                    default:
                        break;
                }
                menuDto = new SysMenuDto(true, null, register.MenuName, topMenu.Id, startUrl, icon, order, true, null);
            }

            var sysMemu = await _sysMenuService.Value.CreateOrUpdateAsync(menuDto).ConfigureAwait(false);

            if (installOrUpdate == InstallOrUpdate.Install)
            {



                var administratorRoleCode = Senparc.Ncf.Service.Config.SYSROLE_ADMINISTRATOR_ROLE_CODE;
                var sysRole = await _sysRoleService.Value.GetObjectAsync(z => z.RoleCode == administratorRoleCode);

                SysPermissionDto sysPermissionDto = new SysPermissionDto()
                {
                    IsMenu = true,
                    ResourceCode = sysMemu.ResourceCode,
                    //RoleId = "1-1",
                    RoleId = sysRole?.Id ?? "1",
                    RoleCode = sysRole?.RoleCode ?? administratorRoleCode,
                    PermissionId = sysMemu.Id
                };
                var permissionService = _serviceProvider.GetRequiredService<SysRolePermissionService>();
                await permissionService.SaveObjectAsync(new SysRolePermission(sysPermissionDto)).ConfigureAwait(false);
                var updateMenuDto = new UpdateMenuId_XncfModuleDto(register.Uid, sysMemu.Id);
                await base.UpdateMenuIdAsync(updateMenuDto).ConfigureAwait(false);
            }

        }


        /// <summary>
        /// Formats the installed and registered versions for module-manager display.
        /// </summary>
        /// <param name="xncfModules">Installed module records.</param>
        /// <param name="xncfRegister">The current registration.</param>
        /// <returns>The current version or an installed-to-available version transition.</returns>
        public string GetVersionDisplayName(List<XncfModule> xncfModules, IXncfRegister xncfRegister)
        {
            var installedXncf = xncfModules.FirstOrDefault(z => z.Uid == xncfRegister.Uid);
            if (installedXncf == null || installedXncf.Version == xncfRegister.Version)
            {
                return xncfRegister.Version;
            }
            return $"{installedXncf.Version} -> {xncfRegister.Version}";
        }

        /// <summary>
        /// Finds registered modules whose exact UID/version is not installed.
        /// </summary>
        /// <param name="xncfModules">Installed module records.</param>
        /// <returns>Registrations that require installation or version reconciliation.</returns>
        public List<IXncfRegister> GetUnInstallXncfModule(List<XncfModule> xncfModules)
        {
            var newXncfRegisters = XncfRegisterManager.RegisterList.Where(z => !z.IgnoreInstall && !xncfModules.Exists(m => m.Uid == z.Uid && m.Version == z.Version)).ToList() ?? new List<IXncfRegister>();
            return newXncfRegisters;
        }

        /// <summary>
        /// Finds registered modules whose UID is not installed at any version.
        /// </summary>
        /// <param name="xncfModules">Installed module records.</param>
        /// <returns>Registrations absent from the installed module set.</returns>
        public List<IXncfRegister> GetOnlyUnInstallXncfModule(List<XncfModule> xncfModules)
        {
            var newXncfRegisters = XncfRegisterManager.RegisterList.Where(z => !z.IgnoreInstall && !xncfModules.Exists(m => m.Uid == z.Uid)).ToList() ?? new List<IXncfRegister>();
            return newXncfRegisters;
        }

        /// <summary>
        /// Finds registered modules whose installed version differs from the current registration.
        /// </summary>
        /// <param name="xncfModules">Installed module records.</param>
        /// <returns>Registrations that require an update.</returns>
        public List<IXncfRegister> GetUpdatedInstallXncfModule(List<XncfModule> xncfModules)
        {

            var newXncfRegisters = XncfRegisterManager.RegisterList.Where(z => !z.IgnoreInstall && xncfModules.Exists(m => m.Uid == z.Uid && m.Version != z.Version)).ToList() ?? new List<IXncfRegister>();
            return newXncfRegisters;
        }
    }
}

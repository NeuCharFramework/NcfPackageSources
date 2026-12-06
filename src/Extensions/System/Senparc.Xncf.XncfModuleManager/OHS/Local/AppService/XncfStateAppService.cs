/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: XncfStateAppService.cs
    File description: XncfStateAppService related implementation

    Created by: Senparc - 20240423

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20260717
    Change description: v0.15.0-preview2 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.15.14 Updated module behavior, localization metadata, and English source comments

    Modified by: Senparc - 20261127
    Change description: v0.15.14.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261205
    Change description: v1.1.0-preview.3 Add AI-compatible batch XNCF module management

    Modified by: Senparc - 20261206
    Change description: v1.1.0-preview.5 refactor inventory item handling and improve error reporting in package generation

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Senparc.CO2NET;
using Senparc.Ncf.Core.AppServices;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.XncfBase;
using Senparc.Ncf.XncfBase.Functions;
using Senparc.Xncf.XncfModuleManager.Domain.Services;
using Senparc.Xncf.XncfModuleManager.OHS.Local.PL;

namespace Senparc.Xncf.XncfModuleManager.OHS.Local.AppService
{
    public class XncfStateAppService : AppServiceBase
    {
        private readonly XncfModuleServiceExtension _xncfModuleServiceExtension;
        private readonly Senparc.Ncf.Service.XncfModuleService _xncfModuleService;
        private readonly XncfModuleOperationService _moduleOperationService;

        /// <summary>
        /// Initializes the XNCF module-state function service.
        /// </summary>
        /// <param name="serviceProvider">Dependency-injection provider.</param>
        /// <param name="xncfModuleServiceExtension">Module installation/state extension.</param>
        /// <param name="xncfModuleService">Module metadata persistence service.</param>
        public XncfStateAppService(
            IServiceProvider serviceProvider,
            XncfModuleServiceExtension xncfModuleServiceExtension,
            Senparc.Ncf.Service.XncfModuleService xncfModuleService,
            XncfModuleOperationService moduleOperationService) : base(serviceProvider)
        {
            _xncfModuleServiceExtension = xncfModuleServiceExtension;
            _xncfModuleService = xncfModuleService;
            _moduleOperationService = moduleOperationService;
        }

        //[ApiBind]
        [FunctionRender(typeof(XncfModuleManagerResource), "Function.XncfManager.ViewFunctionStatus.Name", "Function.XncfManager.ViewFunctionStatus.Description", typeof(Register))]
        /// <summary>
        /// Lists registered function metadata and parameter descriptions for one XNCF module.
        /// </summary>
        /// <param name="request">The module UID selection request.</param>
        public async Task<StringAppResponse> ShowFunctions(XncfState_ShowFunctionsRequest request)
        {
            return await this.GetStringResponseAsync(async (response, logger) =>
            {
                var selectedRegisterUid = request.XncfModule;
                var register = XncfRegisterManager.RegisterList.FirstOrDefault(z => z.Uid == selectedRegisterUid);
                if (register == null)
                {
                    response.Data = logger.Append("未找到指定的 XNCF 模块");
                    return response.Data;
                }

                response.Data = logger.Append($"XNCF 模块：{register.Name}\r\n");

                if (Senparc.Ncf.XncfBase.Register.FunctionRenderCollection.TryGetValue(register.GetType(), out var functionGroup))
                {
                    if (functionGroup == null || functionGroup.Count == 0)
                    {
                        response.Data += logger.Append("当前模块没有注册任何 Function。\r\n");
                        return response.Data;
                    }

                    foreach (var function in functionGroup)
                    {
                        response.Data += logger.Append($"[Function: {function.Value.Key}]\r\n");
                        response.Data += logger.Append($"[内部方法: {function.Key}]\r\n");

                        //response.Data = logger.Append($"name：{function.Value.FunctionRenderAttribute.Name}\r\n");

                        try
                        {
                            var functionParameterInfos = await FunctionHelper.GetFunctionParameterInfoAsync(base.ServiceProvider, function.Value, true);

                            foreach (var functionBag in functionParameterInfos)
                            {
                                response.Data += logger.Append($"参数：{functionBag.Name}（{functionBag.Description}）\r\n");
                                response.Data += logger.Append($"类型：{functionBag.ParameterType}\r\n\r\n");
                            }
                        }
                        catch (Exception ex)
                        {
                            response.Data += logger.Append($"载入出错：{ex.Message}\r\nStackTrace:{ex.StackTrace}\r\nInnerException:{ex.InnerException}");
                        }

                    }
                }
                else
                {
                    response.Data += logger.Append("当前模块没有注册任何 Function。\r\n");
                }
                return response.Data.Replace("\r\n", "<br />");
            });
        }

        [FunctionRender(typeof(XncfModuleManagerResource), "Function.XncfManager.InstallAndEnable.Name", "Function.XncfManager.InstallAndEnable.Description", typeof(Register))]
        /// <summary>
        /// Installs and opens the selected XNCF module by exact UID.
        /// </summary>
        /// <param name="request">The module selection request.</param>
        public async Task<StringAppResponse> InstallAndOpenModule(XncfState_InstallAndOpenModuleRequest request)
        {
            return await this.GetStringResponseAsync(async (response, logger) =>
            {
                var selectedRegisterUid = request.XncfModule;
                if (string.IsNullOrWhiteSpace(selectedRegisterUid))
                {
                    response.Data = logger.Append("请先选择需要安装的 XNCF 模块。");
                    return response.Data;
                }

                var register = XncfRegisterManager.RegisterList.FirstOrDefault(z => z.Uid == selectedRegisterUid);
                if (register == null)
                {
                    response.Data = logger.Append("未找到指定的 XNCF 模块。\r\n");
                    return response.Data;
                }

                response.Data = await InstallAndOpenByRegisterAsync(register).ConfigureAwait(false);
                return response.Data.Replace("\r\n", "<br />");
            });
        }

        [FunctionRender(typeof(XncfModuleManagerResource), "Function.XncfManager.InstallAndEnableAi.Name", "Function.XncfManager.InstallAndEnableAi.Description", typeof(Register))]
        /// <summary>
        /// Resolves an XNCF module by UID/name and installs/opens it for function callers.
        /// Ambiguous fuzzy matches are returned for explicit disambiguation.
        /// </summary>
        /// <param name="moduleUidOrName">The module UID, name, or menu-name fragment.</param>
        public async Task<StringAppResponse> InstallAndOpenModuleForAi(string moduleUidOrName)
        {
            return await this.GetStringResponseAsync(async (response, logger) =>
            {
                if (string.IsNullOrWhiteSpace(moduleUidOrName))
                {
                    response.Data = logger.Append("参数 moduleUidOrName 不能为空。请先调用【获取全部 XNCF 模块信息】查看可用模块 UID。\r\n");
                    return response.Data;
                }

                var registers = XncfRegisterManager.RegisterList.Where(z => !z.IgnoreInstall).ToList();

                var exact = registers.FirstOrDefault(z =>
                    z.Uid.Equals(moduleUidOrName, StringComparison.OrdinalIgnoreCase) ||
                    z.Name.Equals(moduleUidOrName, StringComparison.OrdinalIgnoreCase) ||
                    z.MenuName.Equals(moduleUidOrName, StringComparison.OrdinalIgnoreCase));

                if (exact != null)
                {
                    response.Data = await InstallAndOpenByRegisterAsync(exact).ConfigureAwait(false);
                    return response.Data.Replace("\r\n", "<br />");
                }

                var fuzzy = registers.Where(z =>
                        z.Uid.Contains(moduleUidOrName, StringComparison.OrdinalIgnoreCase) ||
                        z.Name.Contains(moduleUidOrName, StringComparison.OrdinalIgnoreCase) ||
                        z.MenuName.Contains(moduleUidOrName, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (fuzzy.Count == 0)
                {
                    response.Data = logger.Append($"未找到匹配模块：{moduleUidOrName}。请先调用【获取全部 XNCF 模块信息】确认 UID。\r\n");
                    return response.Data;
                }

                if (fuzzy.Count > 1)
                {
                    response.Data = logger.Append($"匹配到多个模块（{fuzzy.Count} 个），请改用 UID 精确安装：\r\n");
                    foreach (var item in fuzzy)
                    {
                        response.Data += logger.Append($"- {item.MenuName} / {item.Name} / {item.Uid}\r\n");
                    }
                    return response.Data;
                }

                response.Data = await InstallAndOpenByRegisterAsync(fuzzy[0]).ConfigureAwait(false);
                return response.Data.Replace("\r\n", "<br />");
            });
        }

        /// <summary>
        /// Installs a registered module, ensures its installation record exists,
        /// and switches the persisted module state to Open.
        /// </summary>
        /// <param name="register">The module registration to install and open.</param>
        /// <returns>A formatted installation/state transition report.</returns>
        private async Task<string> InstallAndOpenByRegisterAsync(IXncfRegister register)
        {
            var sb = new StringBuilder();
            sb.Append($"目标模块：{register.MenuName} ({register.Name})\r\nUID：{register.Uid}\r\n");

            try
            {
                var installResult = await _xncfModuleServiceExtension.InstallModuleAsync(register.Uid, true).ConfigureAwait(false);
                sb.Append("安装完成。\r\n");
                sb.Append($"安装结果：{installResult.scanAndInstallResult}\r\n");
            }
            catch (Exception ex)
            {
                sb.Append($"安装阶段提示：{ex.Message}\r\n");
            }

            var xncfModule = await _xncfModuleService.GetObjectAsync(z => z.Uid == register.Uid).ConfigureAwait(false);
            if (xncfModule == null)
            {
                sb.Append("模块尚未写入系统安装表，请先检查安装日志。\r\n");
                return sb.ToString();
            }

            if (xncfModule.State != XncfModules_State.开放)
            {
                xncfModule.UpdateState(XncfModules_State.开放);
                await _xncfModuleService.SaveObjectAsync(xncfModule).ConfigureAwait(false);
                sb.Append("模块状态已切换为【开放】。\r\n");
            }
            else
            {
                sb.Append("模块当前已是【开放】状态，无需重复切换。\r\n");
            }

            return sb.ToString();
        }

        [FunctionRender(typeof(XncfModuleManagerResource), "Function.XncfManager.GetAllModules.Name", "Function.XncfManager.GetAllModules.Description", typeof(Register))]
        /// <summary>
        /// Lists all discoverable installable XNCF modules and their installed state.
        /// </summary>
        public async Task<StringAppResponse> GetAllXncfModules()
        {
            return await this.GetStringResponseAsync(async (response, logger) =>
            {
                var installedModules = await _xncfModuleServiceExtension.GetFullListAsync(z => true).ConfigureAwait(false);
                var installedMap = installedModules.ToDictionary(z => z.Uid, z => z);

                var registers = XncfRegisterManager.RegisterList
                    .Where(z => !z.IgnoreInstall)
                    .OrderBy(z => z.MenuName)
                    .ToList();

                response.Data = logger.Append($"系统共发现 {registers.Count} 个可安装 XNCF 模块：\r\n");
                foreach (var register in registers)
                {
                    installedMap.TryGetValue(register.Uid, out var installedModule);
                    var stateText = installedModule?.State.ToString() ?? "未安装";
                    response.Data += logger.Append($"- 名称：{register.MenuName} / {register.Name}\r\n");
                    response.Data += logger.Append($"  UID：{register.Uid}\r\n");
                    response.Data += logger.Append($"  描述：{register.Description}\r\n");
                    response.Data += logger.Append($"  状态：{stateText}\r\n\r\n");
                }

                return response.Data.Replace("\r\n", "<br />");
            });
        }

        [FunctionRender(
            typeof(XncfModuleManagerResource),
            "Function.XncfManager.GetAllModulesForAi.Name",
            "Function.XncfManager.GetAllModulesForAi.Description",
            typeof(Register))]
        /// <summary>
        /// Returns the installed-module inventory with separated lifecycle, update,
        /// and runtime-registration status for AI disambiguation.
        /// </summary>
        public async Task<StringAppResponse> GetAllXncfModulesForAi()
        {
            return await this.GetStringResponseAsync(async (response, logger) =>
            {
                var modules = await _moduleOperationService.GetInstalledInventoryAsync().ConfigureAwait(false);
                var builder = new StringBuilder();
                builder.AppendLine($"系统共检测到 {modules.Count} 个已安装模块：");
                foreach (var module in modules)
                {
                    builder.AppendLine($"- {module.MenuName} / {module.Name}");
                    builder.AppendLine($"  UID：{module.Uid}");
                    builder.AppendLine($"  版本：{module.Version}，可用版本：{module.AvailableVersion ?? "运行时不可用"}");
                    builder.AppendLine($"  状态：{module.StatusCode}");
                    if (module.HasUpdate)
                    {
                        builder.AppendLine($"  可更新：{module.Version} -> {module.AvailableVersion}");
                    }
                    if (!string.IsNullOrWhiteSpace(module.RegistrationError))
                    {
                        builder.AppendLine($"  异常：{module.RegistrationError}");
                    }
                }

                response.Data = builder.ToString();
                return response.Data;
            });
        }

        [FunctionRender(
            typeof(XncfModuleManagerResource),
            "Function.XncfManager.ManageModulesForAi.Name",
            "Function.XncfManager.ManageModulesForAi.Description",
            typeof(Register))]
        /// <summary>
        /// Enables, disables, or updates all installed modules or one fuzzily resolved module.
        /// </summary>
        /// <param name="operation">One of enable, disable, or update.</param>
        /// <param name="moduleUidOrName">A UID, name, menu-name, or fuzzy semantic fragment.</param>
        /// <param name="all">Whether the operation targets every installed module.</param>
        public async Task<StringAppResponse> ManageXncfModulesForAi(
            string operation,
            string moduleUidOrName = null,
            bool all = false)
        {
            return await this.GetStringResponseAsync(async (response, logger) =>
            {
                if (!IsCurrentAdminSuperAdmin())
                {
                    response.Data = "仅超级管理员可执行模块操作。";
                    return response.Data;
                }

                var normalizedOperation = operation?.Trim().ToLowerInvariant();
                if (normalizedOperation is not ("enable" or "disable" or "update"))
                {
                    response.Data = "operation 只能是 enable、disable 或 update。";
                    return response.Data;
                }

                var matches = await _moduleOperationService.ResolveAsync(moduleUidOrName, all).ConfigureAwait(false);
                if (!all && matches.Count == 0)
                {
                    var candidates = (await _moduleOperationService.GetInstalledInventoryAsync().ConfigureAwait(false))
                        .Where(item =>
                            string.IsNullOrWhiteSpace(moduleUidOrName)
                            || XncfModuleOperationService.NormalizeForMatch(item.Name)
                                .Contains(XncfModuleOperationService.NormalizeForMatch(moduleUidOrName), StringComparison.Ordinal)
                            || XncfModuleOperationService.NormalizeForMatch(item.MenuName)
                                .Contains(XncfModuleOperationService.NormalizeForMatch(moduleUidOrName), StringComparison.Ordinal))
                        .Take(8)
                        .ToList();
                    response.Data = candidates.Count > 0
                        ? "匹配到多个或不确定的模块，请明确选择：\r\n"
                          + string.Join("\r\n", candidates.Select(item => $"- {item.MenuName} / {item.Name} / {item.Uid}"))
                        : $"未找到匹配模块：{moduleUidOrName}。请先获取全部模块信息。";
                    return response.Data;
                }

                IReadOnlyList<XncfModuleOperationResult> results = normalizedOperation switch
                {
                    "enable" => await _moduleOperationService
                        .SetStateAsync(matches.Select(item => item.Uid), XncfModules_State.开放)
                        .ConfigureAwait(false),
                    "disable" => await _moduleOperationService
                        .SetStateAsync(matches.Select(item => item.Uid), XncfModules_State.关闭)
                        .ConfigureAwait(false),
                    _ => await _moduleOperationService
                        .UpdateAsync(matches.Where(item => item.HasUpdate || !item.IsRegistered).Select(item => item.Uid), false)
                        .ConfigureAwait(false)
                };

                if (normalizedOperation == "update" && results.Count == 0)
                {
                    response.Data = "目标模块当前均已是最新版本，无需更新。";
                    return response.Data;
                }

                var builder = new StringBuilder();
                builder.AppendLine(
                    $"模块{(normalizedOperation == "enable" ? "启用" : normalizedOperation == "disable" ? "关闭" : "更新")}完成：");
                foreach (var result in results)
                {
                    builder.AppendLine($"- {(result.Success ? "成功" : "失败")}：{result.ModuleName ?? result.Uid} - {result.Message}");
                }

                response.Data = builder.ToString();
                return response.Data;
            });
        }

        private bool IsCurrentAdminSuperAdmin()
        {
            var claims = ServiceProvider.GetService<IHttpContextAccessor>()?.HttpContext?.User?.Claims
                ?? Enumerable.Empty<Claim>();
            return claims
                .Where(claim => claim.Type == ClaimTypes.Role)
                .SelectMany(claim => claim.Value?.Split(',', StringSplitOptions.RemoveEmptyEntries) ?? Array.Empty<string>())
                .Select(role => role.Trim())
                .Any(role => string.Equals(
                    role,
                    Senparc.Ncf.Service.Config.SYSROLE_ADMINISTRATOR_ROLE_CODE,
                    StringComparison.OrdinalIgnoreCase));
        }
    }
}

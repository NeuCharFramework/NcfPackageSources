/*----------------------------------------------------------------
    Copyright (C) 2026 Senparc

    File name: Register.ChatTool.cs
    File description: AdminChat command registration for XNCF module management.

    Created by: Senparc - 20261205

    Modified by: Senparc - 20261205
    Change description: v1.1.0-preview.3 Add AI-compatible batch XNCF module management

    Modified by: Senparc - 20261206
    Change description: v1.1.0-preview.5 refactor inventory item handling and improve error reporting in package generation

----------------------------------------------------------------*/

using Microsoft.Extensions.DependencyInjection;
using Senparc.Ncf.XncfBase.ChatTools;
using Senparc.Xncf.XncfModuleManager.OHS.Local.AppService;
using System.Collections.Generic;

namespace Senparc.Xncf.XncfModuleManager;

public partial class Register : IChatTool
{
    public IReadOnlyCollection<ChatToolDefinition> GetChatTools()
    {
        return new[]
        {
            new ChatToolDefinition
            {
                Command = "/manage-modules",
                Label = XncfModuleManagerResource.Get(
                    "AdminChat.Command.ManageModules",
                    "管理 XNCF 模块"),
                Hint = XncfModuleManagerResource.Get(
                    "AdminChat.Command.ManageModulesHint",
                    "开启、关闭或更新全部或指定模块"),
                ModuleName = MenuName,
                ModuleUid = Uid,
                Parameters = new[]
                {
                    new ChatToolParameterDefinition
                    {
                        Name = "request",
                        Label = XncfModuleManagerResource.Get(
                            "AdminChat.Command.ManageModules.Parameter.Request",
                            "模块操作"),
                        Hint = XncfModuleManagerResource.Get(
                            "AdminChat.Command.ManageModules.Parameter.RequestHint",
                            "例如：关闭知识库模块、升级所有模块"),
                        Placeholder = XncfModuleManagerResource.Get(
                            "AdminChat.Command.ManageModules.Parameter.RequestPlaceholder",
                            "用自然语言描述需要执行的模块操作"),
                        IsPositional = true,
                        Required = true,
                        Order = 1
                    }
                },
                Functions = new[]
                {
                    new ChatToolFunctionDefinition
                    {
                        DeclaringType = typeof(XncfStateAppService),
                        MethodName = nameof(XncfStateAppService.GetAllXncfModulesForAi)
                    },
                    new ChatToolFunctionDefinition
                    {
                        DeclaringType = typeof(XncfStateAppService),
                        MethodName = nameof(XncfStateAppService.ManageXncfModulesForAi)
                    }
                },
                Instructions = """

[XNCF Module Management Command]
Interpret the user's natural-language request as enable, disable, or update for all installed modules or one module.
1. Call GetAllXncfModulesForAi first when the target, current state, or available update is uncertain.
2. Resolve names fuzzily from menu name, assembly name, UID, and description. Do not require the user to provide an exact UID.
3. Call ManageXncfModulesForAi once with operation `enable`, `disable`, or `update`.
4. Set all=true only when the user clearly asks for all installed modules. Otherwise pass the best module name or UID.
5. Never silently choose between ambiguous matches. If the function reports ambiguity, present the returned candidates.
6. Treat update as version upgrade only; enable and disable change the persisted module state.
7. Report every success and failure returned by the function. Do not claim an operation succeeded before calling the function.
"""
            }
        };
    }

    private static void AddChatToolServices(IServiceCollection services)
    {
        services.AddScoped<XncfStateAppService>();
    }
}

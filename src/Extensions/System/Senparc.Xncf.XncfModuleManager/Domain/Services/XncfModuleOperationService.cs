/*----------------------------------------------------------------
    Copyright (C) 2026 Senparc

    File name: XncfModuleOperationService.cs
    File description: Provides shared module inventory, state, and update operations.

    Created by: Senparc - 20261205

    Modified by: Senparc - 20261205
    Change description: v1.1.0-preview.3 Add AI-compatible batch XNCF module management

    Modified by: Senparc - 20261206
    Change description: v1.1.0-preview.5 refactor inventory item handling and improve error reporting in package generation

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Core.Models.DataBaseModel;
using Senparc.Ncf.XncfBase;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Senparc.Xncf.XncfModuleManager.Domain.Services;

public sealed class XncfModuleOperationService
{
    private readonly XncfModuleServiceExtension _moduleService;

    public XncfModuleOperationService(XncfModuleServiceExtension moduleService)
    {
        _moduleService = moduleService;
    }

    public async Task<IReadOnlyList<XncfModuleInventoryItem>> GetInstalledInventoryAsync()
    {
        var installedModules = await _moduleService.GetFullListAsync(module => true).ConfigureAwait(false);
        var registerMap = XncfRegisterManager.RegisterList
            .GroupBy(register => register.Uid, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);

        return installedModules
            .OrderByDescending(module => module.AddTime)
            .Select(module => CreateInventoryItem(module, registerMap.GetValueOrDefault(module.Uid)))
            .ToList();
    }

    public async Task<IReadOnlyList<XncfModuleOperationResult>> SetStateAsync(
        IEnumerable<string> uids,
        XncfModules_State targetState)
    {
        var normalizedUids = NormalizeUids(uids);
        var modules = await _moduleService.GetFullListAsync(module => true).ConfigureAwait(false);
        var results = new List<XncfModuleOperationResult>(normalizedUids.Count);

        foreach (var uid in normalizedUids)
        {
            var result = new XncfModuleOperationResult { Uid = uid };
            try
            {
                var module = modules.FirstOrDefault(item =>
                    string.Equals(item.Uid, uid, StringComparison.OrdinalIgnoreCase));
                if (module == null)
                {
                    throw new InvalidOperationException($"未找到已安装模块：{uid}");
                }

                var register = XncfRegisterManager.RegisterList.FirstOrDefault(item =>
                    string.Equals(item.Uid, uid, StringComparison.OrdinalIgnoreCase));
                if (register == null)
                {
                    throw new InvalidOperationException(
                        $"模块 {module.MenuName} 缺少运行时 Register，无法安全启用或关闭。");
                }

                result.ModuleName = register.MenuName;
                result.PreviousState = (int)module.State;
                if (module.State != targetState)
                {
                    module.UpdateState(targetState);
                    await _moduleService.SaveObjectAsync(module).ConfigureAwait(false);
                }

                result.Success = true;
                result.FinalState = (int)targetState;
                result.Message = targetState == XncfModules_State.开放 ? "模块已启用。" : "模块已关闭。";
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = ex.Message;
            }

            results.Add(result);
        }

        return results;
    }

    public async Task<IReadOnlyList<XncfModuleOperationResult>> UpdateAsync(
        IEnumerable<string> uids,
        bool enableAfterUpdate)
    {
        var normalizedUids = NormalizeUids(uids);
        var results = new List<XncfModuleOperationResult>(normalizedUids.Count);

        foreach (var uid in normalizedUids)
        {
            var result = new XncfModuleOperationResult { Uid = uid };
            try
            {
                var register = XncfRegisterManager.RegisterList.FirstOrDefault(item =>
                    string.Equals(item.Uid, uid, StringComparison.OrdinalIgnoreCase)
                    && !item.IgnoreInstall);
                if (register == null)
                {
                    throw new InvalidOperationException($"未找到可更新模块 Register：{uid}");
                }

                result.ModuleName = register.MenuName;
                var installed = await _moduleService.GetObjectAsync(item => item.Uid == uid).ConfigureAwait(false);
                if (installed == null)
                {
                    throw new InvalidOperationException($"模块 {register.MenuName} 尚未安装。");
                }

                result.PreviousState = (int)installed.State;
                var previousState = installed.State;
                if (!string.Equals(installed.Version, register.Version, StringComparison.OrdinalIgnoreCase))
                {
                    await _moduleService.InstallModuleAsync(uid, true).ConfigureAwait(false);
                }

                var updated = await _moduleService.GetObjectAsync(item => item.Uid == uid).ConfigureAwait(false)
                    ?? throw new InvalidOperationException($"模块 {register.MenuName} 更新后记录丢失。");

                if (!string.Equals(updated.Version, register.Version, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(
                        $"模块版本更新未完成：目标 {register.Version}，当前 {updated.Version}。");
                }

                var finalState = enableAfterUpdate ? XncfModules_State.开放 : previousState;
                if (updated.State != finalState)
                {
                    updated.UpdateState(finalState);
                    await _moduleService.SaveObjectAsync(updated).ConfigureAwait(false);
                }

                result.Success = true;
                result.FinalState = (int)finalState;
                result.Message = enableAfterUpdate
                    ? "模块更新并启用成功。"
                    : "模块更新成功，原状态已保留。";
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = ex.Message;
            }

            results.Add(result);
        }

        return results;
    }

    public async Task<IReadOnlyList<XncfModuleOperationResult>> InstallAndEnableAsync(
        IEnumerable<string> uids)
    {
        var normalizedUids = NormalizeUids(uids);
        var results = new List<XncfModuleOperationResult>(normalizedUids.Count);

        foreach (var uid in normalizedUids)
        {
            var result = new XncfModuleOperationResult { Uid = uid };
            try
            {
                var register = XncfRegisterManager.RegisterList.FirstOrDefault(item =>
                    string.Equals(item.Uid, uid, StringComparison.OrdinalIgnoreCase)
                    && !item.IgnoreInstall);
                if (register == null)
                {
                    throw new InvalidOperationException($"未找到可安装模块 Register：{uid}");
                }

                result.ModuleName = register.MenuName;
                var existing = await _moduleService.GetObjectAsync(item => item.Uid == uid).ConfigureAwait(false);
                if (existing != null)
                {
                    result.Success = false;
                    result.PreviousState = (int)existing.State;
                    result.FinalState = (int)existing.State;
                    result.Message = "模块已安装，无需重复安装。";
                    results.Add(result);
                    continue;
                }

                await _moduleService.InstallModuleAsync(uid, true).ConfigureAwait(false);
                var installed = await _moduleService.GetObjectAsync(item => item.Uid == uid).ConfigureAwait(false)
                    ?? throw new InvalidOperationException($"模块 {register.MenuName} 安装后记录丢失。");

                if (installed.State != XncfModules_State.开放)
                {
                    installed.UpdateState(XncfModules_State.开放);
                    await _moduleService.SaveObjectAsync(installed).ConfigureAwait(false);
                }

                result.Success = installed.State == XncfModules_State.开放;
                result.FinalState = (int)installed.State;
                result.Message = result.Success ? "模块安装并启用成功。" : "模块安装成功，但未能启用。";
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = ex.Message;
            }

            results.Add(result);
        }

        return results;
    }

    public async Task<IReadOnlyList<XncfModuleInventoryItem>> ResolveAsync(string query, bool all)
    {
        var inventory = await GetInstalledInventoryAsync().ConfigureAwait(false);
        if (all)
        {
            return inventory;
        }

        var normalizedQuery = NormalizeForMatch(query);
        if (string.IsNullOrWhiteSpace(normalizedQuery))
        {
            return Array.Empty<XncfModuleInventoryItem>();
        }

        var matches = inventory
            .Select(item => new
            {
                Item = item,
                Score = Score(item, normalizedQuery)
            })
            .Where(match => match.Score > 0)
            .OrderByDescending(match => match.Score)
            .ToList();

        if (matches.Count == 0)
        {
            return Array.Empty<XncfModuleInventoryItem>();
        }

        var bestScore = matches[0].Score;
        var bestMatches = matches.Where(match => match.Score == bestScore).Select(match => match.Item).ToList();
        return bestMatches.Count == 1 ? bestMatches : Array.Empty<XncfModuleInventoryItem>();
    }

    public static string NormalizeForMatch(string value)
    {
        var filtered = new StringBuilder();
        foreach (var character in (value ?? string.Empty).ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(character))
            {
                filtered.Append(character);
            }
        }

        var normalized = filtered.ToString();
        foreach (var filler in new[] { "senparcxncf", "xncf", "module", "模块", "插件" })
        {
            normalized = normalized.Replace(filler, string.Empty);
        }

        return normalized;
    }

    private static int Score(XncfModuleInventoryItem item, string query)
    {
        var aliases = new[] { item.Uid, item.Name, item.MenuName }
            .Select(NormalizeForMatch)
            .Where(alias => !string.IsNullOrWhiteSpace(alias))
            .ToList();

        if (aliases.Contains(query))
        {
            return 1000;
        }

        if (aliases.Any(alias => query.Contains(alias, StringComparison.Ordinal)))
        {
            return 600;
        }

        if (aliases.Any(alias => alias.Contains(query, StringComparison.Ordinal)))
        {
            return 400;
        }

        var queryTokens = query.Length >= 2 ? Enumerable.Range(0, query.Length - 1).Select(i => query.Substring(i, 2)) : Array.Empty<string>();
        return aliases.Max(alias => queryTokens.Count(token => alias.Contains(token, StringComparison.Ordinal)));
    }

    private static XncfModuleInventoryItem CreateInventoryItem(XncfModule module, IXncfRegister register)
    {
        var hasUpdate = register != null
            && !string.Equals(module.Version, register.Version, StringComparison.OrdinalIgnoreCase);
        string registrationError = null;
        string homeUrl = null;
        if (register == null)
        {
            registrationError = "运行时未找到对应 Register。";
        }
        else
        {
            try
            {
                homeUrl = register.GetAreaHomeUrl();
            }
            catch (Exception ex)
            {
                registrationError = $"Register 异常：{ex.Message}";
            }
        }

        var statusCode = registrationError != null
            ? "abnormal"
            : module.State switch
            {
                XncfModules_State.开放 => "enabled",
                XncfModules_State.关闭 => "disabled",
                _ => "pending-review"
            };

        return new XncfModuleInventoryItem
        {
            XncfModule = module,
            Uid = module.Uid,
            Name = register?.Name ?? module.Name,
            MenuName = register?.MenuName ?? module.MenuName,
            Version = module.Version,
            AvailableVersion = register?.Version,
            Icon = register?.Icon ?? module.Icon,
            State = (int)module.State,
            HomeUrl = homeUrl,
            IsRegistered = register != null,
            HasUpdate = hasUpdate,
            StatusCode = statusCode,
            RegistrationError = registrationError
        };
    }

    private static List<string> NormalizeUids(IEnumerable<string> uids)
    {
        return (uids ?? Array.Empty<string>())
            .Where(uid => !string.IsNullOrWhiteSpace(uid))
            .Select(uid => uid.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}

public sealed class XncfModuleInventoryItem
{
    public XncfModule XncfModule { get; init; }
    public string Uid { get; init; }
    public string Name { get; init; }
    public string MenuName { get; init; }
    public string Version { get; init; }
    public string AvailableVersion { get; init; }
    public string Icon { get; init; }
    public int State { get; init; }
    public string HomeUrl { get; init; }
    public bool IsRegistered { get; init; }
    public bool HasUpdate { get; init; }
    public string StatusCode { get; init; }
    public string RegistrationError { get; init; }
}

public sealed class XncfModuleOperationResult
{
    public string Uid { get; init; }
    public string ModuleName { get; set; }
    public bool Success { get; set; }
    public int? PreviousState { get; set; }
    public int? FinalState { get; set; }
    public string Message { get; set; }
}

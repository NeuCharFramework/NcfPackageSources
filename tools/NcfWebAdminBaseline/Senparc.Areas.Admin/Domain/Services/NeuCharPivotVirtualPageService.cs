/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharPivotVirtualPageService.cs
    File description: XNCF virtual page registration, menu, and template service

    Created by: Senparc - 20261224

    Modified by: Senparc - 20261227
    Change description: v1.2.1-preview.9 Expand administration workflows and shared admin capabilities.

----------------------------------------------------------------*/

using Senparc.Areas.Admin.Domain.Models.DatabaseModel;
using Senparc.Ncf.Core.Areas;
using Senparc.Ncf.Core.MultiTenant;
using Senparc.Ncf.Shared.Abstractions.Pivot;
using Senparc.Ncf.XncfBase;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Areas.Admin.Domain.Services;

/// <summary>
/// Resolves module-owned virtual page registrations and keeps their menu and
/// portable definition behavior consistent across the editor and runtime.
/// </summary>
public sealed class NeuCharPivotVirtualPageService
{
    private readonly NeuCharPivotPageService _pageService;
    private readonly RequestTenantInfo _tenantInfo;

    public NeuCharPivotVirtualPageService(
        NeuCharPivotPageService pageService,
        RequestTenantInfo tenantInfo)
    {
        _pageService = pageService;
        _tenantInfo = tenantInfo;
    }

    /// <summary>Gets the registration owned by any loaded XNCF module.</summary>
    public PivotPageRegistration GetRegistration(
        string moduleUid,
        string pageKey)
    {
        if (string.IsNullOrWhiteSpace(moduleUid) ||
            string.IsNullOrWhiteSpace(pageKey))
        {
            return null;
        }

        var register = XncfRegisterManager.RegisterList.FirstOrDefault(item =>
            string.Equals(item.Uid, moduleUid.Trim(), StringComparison.OrdinalIgnoreCase));
        if (register == null)
        {
            return null;
        }
        var localKey = pageKey.Trim();
        var prefix = moduleUid.Trim() + ":";
        if (localKey.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            localKey = localKey[prefix.Length..];
        }

        return GetPageRegistrations(register)
            .FirstOrDefault(item =>
                string.Equals(item.PageKey, localKey, StringComparison.OrdinalIgnoreCase))
            ?? new PivotPageRegistration(localKey, localKey);
    }

    /// <summary>
    /// Builds the complete module menu for any XNCF registration. Area menus
    /// are preserved when present; virtual pages are then inserted into the
    /// requested parent or appended at the module root.
    /// </summary>
    public IReadOnlyList<AreaPageMenuItem> BuildAreaMenu(IXncfRegister register)
    {
        return BuildModuleMenu(register);
    }

    /// <summary>Describes one registered or already persisted module page.</summary>
    public sealed record VirtualPageCatalogItem(
        string ModuleUid,
        string ModuleName,
        string PageKey,
        string Title,
        string Icon,
        int CurrentRevision,
        bool IsPublished,
        bool IsRegistered,
        string EditorUrl,
        string RuntimeUrl);

    /// <summary>
    /// Returns the current administrator's page catalog for one module or all
    /// modules. Registered pages are included before a first draft exists.
    /// </summary>
    public async Task<IReadOnlyList<VirtualPageCatalogItem>> GetCatalogAsync(
        int ownerId,
        string moduleUid = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var persisted = await _pageService.GetAllOwnedAsync(ownerId)
            .ConfigureAwait(false);
        var persistedByKey = persisted.ToDictionary(
            page => page.PageKey,
            StringComparer.OrdinalIgnoreCase);
        var modules = XncfRegisterManager.RegisterList
            .Where(register => string.IsNullOrWhiteSpace(moduleUid) ||
                               string.Equals(register.Uid, moduleUid,
                                   StringComparison.OrdinalIgnoreCase))
            .ToArray();
        var result = new List<VirtualPageCatalogItem>();
        foreach (var register in modules)
        {
            foreach (var registration in GetPageRegistrations(register)
                         .OrderBy(page => page.SortOrder)
                         .ThenBy(page => page.Title, StringComparer.OrdinalIgnoreCase))
            {
                var qualifiedKey = registration.GetQualifiedPageKey(register.Uid);
                persistedByKey.TryGetValue(qualifiedKey, out var page);
                result.Add(CreateCatalogItem(
                    register,
                    registration,
                    page));
            }
        }

        foreach (var page in persisted)
        {
            var separator = page.PageKey.IndexOf(':');
            if (separator <= 0)
            {
                continue;
            }
            var persistedModuleUid = page.PageKey[..separator];
            if (!string.IsNullOrWhiteSpace(moduleUid) &&
                !string.Equals(persistedModuleUid, moduleUid,
                    StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            if (result.Any(item => string.Equals(
                    item.PageKey,
                    page.PageKey,
                    StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var register = XncfRegisterManager.RegisterList.FirstOrDefault(
                item => string.Equals(item.Uid, persistedModuleUid,
                    StringComparison.OrdinalIgnoreCase));
            var title = page.Name;
            result.Add(new VirtualPageCatalogItem(
                persistedModuleUid,
                register?.MenuName ?? persistedModuleUid,
                page.PageKey,
                title,
                "fa fa-file-o",
                page.CurrentRevision,
                page.PublishedRevisionId.HasValue,
                false,
                BuildEditorUrl(persistedModuleUid, page.PageKey),
                BuildVirtualPageUrl(persistedModuleUid, page.PageKey)));
        }

        return result
            .OrderBy(item => item.ModuleName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.Title, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    /// <summary>
    /// Builds a menu for all XNCF modules, including modules that do not
    /// implement <see cref="IAreaRegister"/>.
    /// </summary>
    public IReadOnlyList<AreaPageMenuItem> BuildModuleMenu(IXncfRegister register)
    {
        if (register == null)
        {
            return Array.Empty<AreaPageMenuItem>();
        }

        var roots = (register is IAreaRegister areaRegister
                ? areaRegister.AreaPageMenuTree
                : Array.Empty<AreaPageMenuItem>())
            .Select(CloneMenu)
            .ToList();
        var pages = GetPageRegistrations(register)
            .Where(item => item.AppendToAreaMenu)
            .OrderBy(item => item.SortOrder)
            .ThenBy(item => item.Title, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        foreach (var page in pages)
        {
            var item = new AreaPageMenuItem(
                $"pivot-page:{register.Uid}:{page.PageKey}",
                BuildVirtualPageUrl(register.Uid, page.GetQualifiedPageKey(register.Uid)),
                page.Title,
                page.Icon,
                page.ParentMenuId,
                Senparc.Ncf.Core.Models.DataBaseModel.MenuType.菜单);

            if (!string.IsNullOrWhiteSpace(page.ParentMenuId) &&
                TryFindMenu(roots, page.ParentMenuId, out var parent))
            {
                parent.Children ??= new List<AreaPageMenuItem>();
                parent.Children.Add(item);
            }
            else
            {
                roots.Add(item);
            }
        }

        return roots;
    }

    /// <summary>
    /// Builds a module menu including pages created from the global catalog.
    /// Persisted pages do not need to be compiled into module registration code.
    /// </summary>
    public async Task<IReadOnlyList<AreaPageMenuItem>> BuildModuleMenuAsync(
        IXncfRegister register,
        int ownerId,
        CancellationToken cancellationToken = default)
    {
        var roots = BuildModuleMenu(register).ToList();
        if (register == null || ownerId <= 0)
        {
            return roots;
        }

        var registeredKeys = GetPageRegistrations(register)
            .Select(page => page.GetQualifiedPageKey(register.Uid))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var catalog = await GetCatalogAsync(
                ownerId,
                register.Uid,
                cancellationToken)
            .ConfigureAwait(false);
        foreach (var page in catalog.Where(item =>
                     !registeredKeys.Contains(item.PageKey)))
        {
            roots.Add(new AreaPageMenuItem(
                $"pivot-page:{page.ModuleUid}:{page.PageKey}",
                page.RuntimeUrl,
                page.Title,
                page.Icon,
                null,
                Senparc.Ncf.Core.Models.DataBaseModel.MenuType.菜单));
        }

        return roots;
    }

    private static IReadOnlyList<PivotPageRegistration> GetPageRegistrations(
        IXncfRegister register)
    {
        var registrations = (register?.PivotPageRegistrations ??
            Array.Empty<PivotPageRegistration>())
            .Concat(register is IAreaRegister areaRegister
                ? areaRegister.PivotPageRegistrations ??
                  Array.Empty<PivotPageRegistration>()
                : Array.Empty<PivotPageRegistration>())
            .Where(item => item != null)
            .GroupBy(item => item.PageKey, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToArray();
        return registrations;
    }

    /// <summary>Builds the safe Admin route for a qualified virtual page key.</summary>
    public static string BuildVirtualPageUrl(string moduleUid, string pageKey) =>
        $"/Admin/NeuCharPivot/Virtual?moduleUid={Uri.EscapeDataString(moduleUid ?? string.Empty)}" +
        $"&pageKey={Uri.EscapeDataString(pageKey ?? string.Empty)}" +
        $"&uid={Uri.EscapeDataString(moduleUid ?? string.Empty)}";

    /// <summary>Builds the common editor route for a qualified page key.</summary>
    public static string BuildEditorUrl(string moduleUid, string pageKey) =>
        $"/Admin/NeuCharPivot/Editor?moduleUid={Uri.EscapeDataString(moduleUid ?? string.Empty)}" +
        $"&pageKey={Uri.EscapeDataString(pageKey ?? string.Empty)}" +
        $"&uid={Uri.EscapeDataString(moduleUid ?? string.Empty)}";

    /// <summary>
    /// Loads the current administrator-owned draft, or returns the module
    /// template with trusted tenant/owner values injected.
    /// </summary>
    public async Task<string> GetEditableDefinitionJsonAsync(
        string moduleUid,
        string pageKey,
        int adminUserId,
        CancellationToken cancellationToken = default)
    {
        var registration = GetRegistration(moduleUid, pageKey)
            ?? throw new KeyNotFoundException("The virtual page registration does not exist.");
        var qualifiedPageKey = registration.GetQualifiedPageKey(moduleUid);
        var page = await _pageService.GetOwnedByPageKeyAsync(
                qualifiedPageKey,
                adminUserId)
            .ConfigureAwait(false);
        if (page?.CurrentRevision > 0)
        {
            var revision = await _pageService.GetOwnedRevisionAsync(
                    page.Id,
                    page.CurrentRevision,
                    adminUserId,
                    cancellationToken)
                .ConfigureAwait(false);
            if (revision != null)
            {
                return revision.DefinitionJson;
            }
        }

        return CreateDefinitionJson(
            registration,
            moduleUid,
            qualifiedPageKey,
            _tenantInfo?.Id ?? 0,
            adminUserId);
    }

    /// <summary>
    /// Injects server-owned scope values into a module's portable JSON
    /// template. Unknown properties remain available to future schema versions.
    /// </summary>
    public static string CreateDefinitionJson(
        PivotPageRegistration registration,
        string moduleUid,
        string qualifiedPageKey,
        int tenantId,
        int ownerId)
    {
        JsonObject root;
        if (string.IsNullOrWhiteSpace(registration?.DefinitionJson))
        {
            root = new JsonObject
            {
                ["pageKey"] = qualifiedPageKey,
                ["title"] = registration?.Title ?? qualifiedPageKey,
                ["parameters"] = new JsonArray(),
                ["nodes"] = new JsonArray
                {
                    new JsonObject
                    {
                        ["id"] = "welcome",
                        ["type"] = "Text",
                        ["text"] = registration?.Title ?? qualifiedPageKey,
                        ["children"] = new JsonArray()
                    }
                }
            };
        }
        else
        {
            root = JsonNode.Parse(registration.DefinitionJson) as JsonObject
                ?? throw new JsonException("A virtual page template must be a JSON object.");
        }

        root["pageKey"] = qualifiedPageKey;
        root["tenantId"] = tenantId;
        root["ownerId"] = ownerId;
        root["moduleUid"] = moduleUid;
        root["access"] ??= new JsonObject
        {
            ["roleCodes"] = new JsonArray(),
            ["permissionCodes"] = new JsonArray(),
            ["userIds"] = new JsonArray()
        };
        return root.ToJsonString(new JsonSerializerOptions
        {
            WriteIndented = true
        });
    }

    private static AreaPageMenuItem CloneMenu(AreaPageMenuItem source)
    {
        var clone = new AreaPageMenuItem(
            source?.Id,
            source?.Url,
            source?.Name,
            source?.Icon,
            source?.ParentId,
            source?.MenuType ?? Senparc.Ncf.Core.Models.DataBaseModel.MenuType.菜单)
        {
            Children = (source?.Children ?? Array.Empty<AreaPageMenuItem>())
                .Select(CloneMenu)
                .ToList()
        };
        return clone;
    }

    private static VirtualPageCatalogItem CreateCatalogItem(
        IXncfRegister register,
        PivotPageRegistration registration,
        NeuCharPivotPage page) =>
        new(
            register.Uid,
            register.MenuName,
            registration.GetQualifiedPageKey(register.Uid),
            page?.Name ?? registration.Title,
            registration.Icon,
            page?.CurrentRevision ?? 0,
            page?.PublishedRevisionId.HasValue == true,
            true,
            BuildEditorUrl(
                register.Uid,
                registration.GetQualifiedPageKey(register.Uid)),
            BuildVirtualPageUrl(
                register.Uid,
                registration.GetQualifiedPageKey(register.Uid)));

    private static bool TryFindMenu(
        IEnumerable<AreaPageMenuItem> items,
        string id,
        out AreaPageMenuItem match)
    {
        foreach (var item in items ?? Array.Empty<AreaPageMenuItem>())
        {
            if (string.Equals(item.Id, id, StringComparison.OrdinalIgnoreCase))
            {
                match = item;
                return true;
            }
            if (TryFindMenu(item.Children, id, out match))
            {
                return true;
            }
        }

        match = null;
        return false;
    }
}

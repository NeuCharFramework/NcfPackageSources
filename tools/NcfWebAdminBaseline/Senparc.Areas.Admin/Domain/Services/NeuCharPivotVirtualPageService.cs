/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharPivotVirtualPageService.cs
    File description: XNCF virtual page registration, menu, and template service

    Created by: Senparc - 20261224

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

    /// <summary>Gets the registration owned by a loaded XNCF module.</summary>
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
        if (register is not IAreaRegister areaRegister)
        {
            return null;
        }

        var localKey = pageKey.Trim();
        var prefix = moduleUid.Trim() + ":";
        if (localKey.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            localKey = localKey[prefix.Length..];
        }

        return areaRegister.PivotPageRegistrations?
            .FirstOrDefault(item =>
                string.Equals(item.PageKey, localKey, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Merges module virtual pages below the area registration menu. A
    /// registration with a parent menu id is inserted into that menu's child
    /// collection; an unknown parent safely falls back to the module root.
    /// </summary>
    public IReadOnlyList<AreaPageMenuItem> BuildAreaMenu(IXncfRegister register)
    {
        if (register is not IAreaRegister areaRegister)
        {
            return Array.Empty<AreaPageMenuItem>();
        }

        var roots = (areaRegister.AreaPageMenuTree ?? Array.Empty<AreaPageMenuItem>())
            .Select(CloneMenu)
            .ToList();
        var pages = (areaRegister.PivotPageRegistrations ?? Array.Empty<PivotPageRegistration>())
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

    /// <summary>Builds the safe Admin route for a qualified virtual page key.</summary>
    public static string BuildVirtualPageUrl(string moduleUid, string pageKey) =>
        $"/Admin/NeuCharPivot/Virtual?moduleUid={Uri.EscapeDataString(moduleUid ?? string.Empty)}" +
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

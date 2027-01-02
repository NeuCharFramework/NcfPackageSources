/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: PivotPageRegistration.cs
    File description: XNCF virtual page registration contracts

    Created by: Senparc - 20261224

    Modified by: Senparc - 20261227
    Change description: v1.1.0-preview.4 Extend Senparc.Ncf.Shared.Abstractions capabilities and integration behavior.

----------------------------------------------------------------*/

using System;

namespace Senparc.Ncf.Shared.Abstractions.Pivot;

/// <summary>
/// Declares one module-owned virtual page. The definition is portable JSON;
/// tenant and owner values are always supplied by the server at runtime.
/// </summary>
public sealed record PivotPageRegistration
{
    public PivotPageRegistration(
        string pageKey,
        string title,
        string? icon = "fa fa-file-o",
        string? parentMenuId = null,
        int sortOrder = 0,
        bool appendToAreaMenu = true,
        string? definitionJson = null)
    {
        PageKey = NormalizeRequired(pageKey, nameof(pageKey));
        Title = NormalizeRequired(title, nameof(title));
        Icon = string.IsNullOrWhiteSpace(icon) ? "fa fa-file-o" : icon.Trim();
        ParentMenuId = Normalize(parentMenuId);
        SortOrder = sortOrder;
        AppendToAreaMenu = appendToAreaMenu;
        DefinitionJson = string.IsNullOrWhiteSpace(definitionJson)
            ? null
            : definitionJson.Trim();
    }

    /// <summary>Gets the module-local stable page key.</summary>
    public string PageKey { get; }

    /// <summary>Gets the localized page title used by the default menu.</summary>
    public string Title { get; }

    /// <summary>Gets the Font Awesome icon class shown by the Admin menu.</summary>
    public string Icon { get; }

    /// <summary>
    /// Gets the existing <see cref="Senparc.Ncf.Core.Areas.AreaPageMenuItem.Id"/>
    /// beneath which this page should be inserted. Null appends to the module menu.
    /// </summary>
    public string? ParentMenuId { get; }

    /// <summary>Gets the stable ordering within the selected menu level.</summary>
    public int SortOrder { get; }

    /// <summary>Gets a value indicating whether the page is added to the area menu.</summary>
    public bool AppendToAreaMenu { get; }

    /// <summary>
    /// Gets the optional portable JSON template used before an administrator
    /// creates the first saved revision.
    /// </summary>
    public string? DefinitionJson { get; }

    /// <summary>Builds the tenant-local qualified key used for persistence and routing.</summary>
    public string GetQualifiedPageKey(string moduleUid) =>
        $"{NormalizeRequired(moduleUid, nameof(moduleUid))}:{PageKey}";

    private static string NormalizeRequired(string value, string parameterName) =>
        string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("A page registration value is required.", parameterName)
            : value.Trim().Trim('/');

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

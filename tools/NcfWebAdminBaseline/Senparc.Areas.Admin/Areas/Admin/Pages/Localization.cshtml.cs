/*----------------------------------------------------------------
    Copyright (C) 2027 Senparc

    File name: Localization.cshtml.cs
    File description: Cached Admin frontend localization asset endpoint

    Created by: Copilot - 20261229
    Change description: Serve culture-specific Admin translations as a cacheable JavaScript resource.
----------------------------------------------------------------*/

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Senparc.Ncf.Core.Localization;
using Senparc.Ncf.Utility.Helpers;

namespace Senparc.Areas.Admin.Pages;

[Ncf.AreaBase.Admin.Filters.IgnoreAuth]
public sealed class LocalizationModel(
    IStringLocalizer<AdminResource> adminLocalizer,
    IStringLocalizerFactory localizationFactory,
    ILogger<LocalizationModel> logger) : PageModel
{
    private static readonly ConcurrentDictionary<string, LocalizationAsset> Assets =
        new(StringComparer.OrdinalIgnoreCase);

    public IActionResult OnGet(string? culture)
    {
        var cultureName = culture ?? CultureInfo.CurrentUICulture.Name;
        if (!NcfLocalizationOptions.TryNormalizeCulture(cultureName, out var normalizedCulture))
        {
            return BadRequest("Unsupported culture.");
        }

        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            var requestedCulture = CultureInfo.GetCultureInfo(normalizedCulture);
            CultureInfo.CurrentCulture = requestedCulture;
            CultureInfo.CurrentUICulture = requestedCulture;

            var asset = Assets.GetOrAdd(normalizedCulture, _ => CreateAsset());
            Response.Headers.CacheControl = "public, max-age=3600, stale-while-revalidate=86400";
            Response.Headers.ETag = asset.ETag;
            Response.Headers.Vary = "Accept-Encoding";

            if (Request.Headers.IfNoneMatch
                .SelectMany(value => (value ?? string.Empty).Split(','))
                .Any(value => value.Trim() == "*" || value.Trim() == asset.ETag))
            {
                return StatusCode(StatusCodes.Status304NotModified);
            }

            return Content(asset.Script, "application/javascript; charset=utf-8");
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    private LocalizationAsset CreateAsset()
    {
        var translations = adminLocalizer.GetAllStrings(includeParentCultures: true)
            .GroupBy(item => item.Name)
            .ToDictionary(group => group.Key, group => group.First().Value);
        var sourceTranslations = new Dictionary<string, string>(StringComparer.Ordinal);

        void AddSourceTranslations(Type resourceType)
        {
            foreach (var item in FrontendTranslationCatalog.Get(localizationFactory, resourceType))
            {
                if (!sourceTranslations.ContainsKey(item.Key))
                {
                    sourceTranslations[item.Key] = item.Value;
                }
            }
        }

        AddSourceTranslations(typeof(AdminResource));
        var resourceTypes = AppDomain.CurrentDomain.GetAssemblies()
            .Where(assembly => !assembly.IsDynamic)
            .SelectMany(assembly =>
            {
                try
                {
                    return assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException exception)
                {
                    return exception.Types.OfType<Type>();
                }
            })
            .Where(type => type.Name.EndsWith("Resource", StringComparison.Ordinal)
                           && type.Namespace?.StartsWith("Senparc.", StringComparison.Ordinal) == true
                           && type != typeof(AdminResource))
            .OrderBy(type => type.FullName, StringComparer.Ordinal);

        foreach (var resourceType in resourceTypes)
        {
            try
            {
                AddSourceTranslations(resourceType);
            }
            catch (Exception exception)
            {
                logger.LogWarning(
                    exception,
                    "Could not load frontend translations from resource type {ResourceType}.",
                    resourceType.FullName);
            }
        }

        var script = "window.ncfI18n = Object.assign(window.ncfI18n || {}, "
                     + JsonSerializer.Serialize(translations)
                     + ");\nwindow.ncfRegisterSourceTranslations("
                     + JsonSerializer.Serialize(sourceTranslations)
                     + ");";
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(script)));
        return new LocalizationAsset(script, $"W/\"{hash}\"");
    }

    private sealed record LocalizationAsset(string Script, string ETag);
}

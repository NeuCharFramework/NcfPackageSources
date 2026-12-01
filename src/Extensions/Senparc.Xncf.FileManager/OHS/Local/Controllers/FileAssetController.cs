/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: FileAssetController.cs
    File description: HTTP controller and remote interface

    Created by: Senparc - 20260813

    Modified by: Senparc - 20260813
    Change description: v0.6.0-preview1 Updated module behavior and related support.

    Modified by: Senparc - 20260915
    Change description: v0.7.0 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.8.5 Localized file management and upload surfaces

    Modified by: Senparc - 20261127
    Change description: v0.8.5.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Senparc.Xncf.FileManager.Domain.Services;
using System;
using System.Threading.Tasks;

namespace Senparc.Xncf.FileManager.OHS.Local.Controllers;

/// <summary>
/// Anonymous endpoint for explicitly published site assets. It resolves an ID
/// through FileManager metadata instead of exposing an App_Data path, so a URL
/// cannot be turned into arbitrary file-system access.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("assets")]
public sealed class FileAssetController : ControllerBase
{
    private readonly NcfFileService _fileService;

    /// <summary>
    /// Initializes the anonymous published-asset controller.
    /// </summary>
    /// <param name="fileService">The FileManager service used to resolve published assets.</param>
    public FileAssetController(NcfFileService fileService)
    {
        _fileService = fileService;
    }

    /// <summary>
    /// Serves a published site asset after verifying its FileManager scope, optional
    /// content fingerprint, and cache validation headers.
    /// </summary>
    /// <param name="id">The FileManager file identifier.</param>
    /// <param name="fingerprint">Optional hash prefix used for immutable caching.</param>
    /// <returns>The physical asset, HTTP 304, or HTTP 404 when publication/integrity checks fail.</returns>
    [HttpGet("{id:int}/{fingerprint?}")]
    public async Task<IActionResult> Get(int id, string fingerprint = null)
    {
        var located = await _fileService.TryGetPhysicalPathAsync(id, requirePublicSiteAsset: true);
        if (located == null)
        {
            return NotFound();
        }

        var (file, fullPath) = located.Value;
        var contentHash = file.ContentHash;
        if (string.IsNullOrWhiteSpace(contentHash) || contentHash.Length < 16)
        {
            return NotFound();
        }

        var hasFingerprint = !string.IsNullOrWhiteSpace(fingerprint);
        var fingerprintMatches = hasFingerprint && contentHash.StartsWith(fingerprint, StringComparison.OrdinalIgnoreCase);
        if (hasFingerprint && (!fingerprintMatches || fingerprint.Length < 12))
        {
            return NotFound();
        }

        var etag = $"\"{contentHash}\"";
        if (Request.Headers.IfNoneMatch.ToString().Contains(etag, StringComparison.Ordinal))
        {
            return StatusCode(304);
        }

        Response.Headers["ETag"] = etag;
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Cache-Control"] = fingerprintMatches
            ? "public,max-age=31536000,immutable"
            : "no-store";

        var contentType = string.IsNullOrWhiteSpace(file.ContentType)
            ? "application/octet-stream"
            : file.ContentType;

        return PhysicalFile(fullPath, contentType);
    }
}

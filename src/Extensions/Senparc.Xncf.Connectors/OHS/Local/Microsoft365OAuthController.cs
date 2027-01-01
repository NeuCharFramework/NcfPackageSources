/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Microsoft365OAuthController.cs
    File description: Microsoft 365 Web authorization endpoints for the Connectors admin

    Created by: Senparc - 20261203

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261217
    Change description: Open Microsoft 365 authorization in a top-level window and return to a standalone connector page.

    Modified by: Senparc - 20261218
    Change description: Record OAuth callback failures without logging authorization values.

    Modified by: Senparc - 20261218
    Change description: v1.1.0-preview.5 Improve connector action selection and OAuth result handling.

    Modified by: Senparc - 20261227
    Change description: v1.1.0-preview.5 Extend Senparc.Xncf.Connectors capabilities and integration behavior.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using Senparc.Ncf.AreaBase.Admin.Filters;
using Senparc.Ncf.Core.WorkContext.Provider;
using Senparc.Xncf.Connectors;
using Senparc.Xncf.Connectors.Domain.Services;

namespace Senparc.Xncf.Connectors.OHS.Local;

[ApiController]
[Route("Admin/Connectors/Microsoft365")]
public sealed class Microsoft365OAuthController : ControllerBase
{
    private readonly Microsoft365ConnectorService _service;
    private readonly IAdminWorkContextProvider _adminWorkContextProvider;
    private readonly ILogger<Microsoft365OAuthController> _logger;

    public Microsoft365OAuthController(
        Microsoft365ConnectorService service,
        IAdminWorkContextProvider adminWorkContextProvider,
        ILogger<Microsoft365OAuthController> logger)
    {
        _service = service;
        _adminWorkContextProvider = adminWorkContextProvider;
        _logger = logger;
    }

    [HttpGet("Authorize/{instanceId}")]
    [AdminAuthorize("AdminSuperAdmin")]
    public async Task<IActionResult> AuthorizeAsync(
        string instanceId,
        CancellationToken cancellationToken)
    {
        var redirectUri = BuildCallbackUrl();
        try
        {
            var authorizeUrl = await _service.BuildAuthorizeUrlAsync(
                    instanceId,
                    CurrentAdminUserId,
                    redirectUri,
                    cancellationToken)
                .ConfigureAwait(false);
            return Redirect(authorizeUrl);
        }
        catch (Microsoft365ConnectorException ex)
        {
            _logger.LogWarning(ex, "Microsoft 365 OAuth callback failed.");
            return RedirectToConnector("error", ex.Message);
        }
    }

    [HttpGet("OAuthCallback")]
    [AllowAnonymous]
    public async Task<IActionResult> OAuthCallbackAsync(
        [FromQuery] string? code,
        [FromQuery] string? state,
        [FromQuery] string? error,
        [FromQuery(Name = "error_description")] string? errorDescription,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(error))
        {
            return RedirectToConnector("error", errorDescription ?? error);
        }
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(state))
        {
            return RedirectToConnector("error", "Microsoft 365 sign-in did not return an authorization code.");
        }

        try
        {
            var result = await _service.CompleteAuthorizationAsync(
                    state,
                    code,
                    cancellationToken)
                .ConfigureAwait(false);
            return RedirectToConnector(
                "connected",
                $"Microsoft 365 connected as {result.UserPrincipalName}.");
        }
        catch (Microsoft365ConnectorException ex)
        {
            return RedirectToConnector("error", ex.Message);
        }
    }

    [HttpPost("Disconnect/{instanceId}")]
    [AdminAuthorize("AdminSuperAdmin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DisconnectAsync(
        string instanceId,
        CancellationToken cancellationToken)
    {
        try
        {
            await _service.DisconnectAsync(instanceId, CurrentAdminUserId, cancellationToken)
                .ConfigureAwait(false);
            return Ok(new { success = true });
        }
        catch (Microsoft365ConnectorException ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    private int CurrentAdminUserId =>
        _adminWorkContextProvider.GetAdminWorkContext().AdminUserId;

    private string BuildCallbackUrl() =>
        _service.BuildCallbackUrl(
            Request.Scheme,
            Request.Host.Value,
            Request.PathBase.HasValue ? Request.PathBase.Value : null);

    private IActionResult RedirectToConnector(string status, string message)
    {
        var connectorUrl = $"{Request.PathBase}{new Register().GetAreaHomeUrl()}";
        var query = new Dictionary<string, string?>
        {
            ["embedded"] = "1",
            ["m365"] = status,
            ["message"] = message
        };
        return Redirect(QueryHelpers.AddQueryString(connectorUrl, query));
    }
}

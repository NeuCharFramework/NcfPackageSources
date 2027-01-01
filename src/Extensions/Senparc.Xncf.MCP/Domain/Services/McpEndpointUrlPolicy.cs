/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: McpEndpointUrlPolicy.cs
    File description: MCP outbound URL safety policy

    Created by: Senparc - 20261201

    Modified by: Senparc - 20261218
    Change description: Allow loopback MCP endpoints only for direct local requests.

    Modified by: Senparc - 20261218
    Change description: v1.1.0-preview.5 Restrict loopback MCP endpoints to direct local requests.

    Modified by: Senparc - 20261227
    Change description: v1.1.0-preview.5 Align shared AI package integration for compatible module builds.

----------------------------------------------------------------*/

using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Senparc.Xncf.MCP;

namespace Senparc.Xncf.MCP.Domain.Services;

/// <summary>
/// Validates MCP endpoint URLs before any outbound connection is attempted.
/// </summary>
/// <remarks>
/// DNS is resolved immediately before the transport is created. This is a
/// defense-in-depth check; a multi-instance deployment still needs an outbound
/// proxy or connect-time IP pinning to fully prevent DNS rebinding. Loopback
/// endpoints are allowed only for a direct request from the local machine.
/// </remarks>
public sealed class McpEndpointUrlPolicy
{
    private readonly IHttpContextAccessor? _httpContextAccessor;

    public McpEndpointUrlPolicy()
        : this(null)
    {
    }

    public McpEndpointUrlPolicy(IHttpContextAccessor? httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    /// <summary>
    /// Validates syntax and literal host safety without performing DNS resolution.
    /// </summary>
    public McpEndpointUrlValidationResult ValidateSyntax(string? endpointUrl)
    {
        if (!Uri.TryCreate(endpointUrl, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || string.IsNullOrWhiteSpace(uri.Host))
        {
            return Denied("MCP.Endpoint.InvalidAddress", "The MCP endpoint must be a valid HTTP or HTTPS URL.");
        }

        if (!string.IsNullOrWhiteSpace(uri.UserInfo))
        {
            return Denied("MCP.Endpoint.BlockedAddress", "The MCP endpoint URL must not contain embedded credentials.");
        }

        var localRequest = IsLocalRequest();
        if (IsBlockedHostName(uri.Host)
            && !(localRequest && IsLoopbackHostName(uri.Host)))
        {
            return Denied("MCP.Endpoint.BlockedAddress", "The MCP endpoint address is not allowed.");
        }

        if (IPAddress.TryParse(uri.Host, out var address)
            && IsBlockedAddress(address)
            && !(localRequest && IsLoopbackAddress(address)))
        {
            return Denied("MCP.Endpoint.BlockedAddress", "The MCP endpoint address is not allowed.");
        }

        return new McpEndpointUrlValidationResult(true, uri, null);
    }

    /// <summary>
    /// Validates syntax and resolves the host before opening an outbound connection.
    /// </summary>
    public async Task<McpEndpointUrlValidationResult> ValidateAsync(
        string? endpointUrl,
        CancellationToken cancellationToken = default)
    {
        var syntax = ValidateSyntax(endpointUrl);
        if (!syntax.Allowed || syntax.Uri == null)
        {
            return syntax;
        }

        if (IPAddress.TryParse(syntax.Uri.Host, out var address))
        {
            if (IsBlockedAddress(address)
                && !(IsLocalRequest() && IsLoopbackAddress(address)))
            {
                return Denied("MCP.Endpoint.BlockedAddress", "The MCP endpoint address is not allowed.");
            }

            return syntax;
        }

        IPAddress[] addresses;
        try
        {
            addresses = await Dns.GetHostAddressesAsync(
                syntax.Uri.DnsSafeHost,
                cancellationToken).ConfigureAwait(false);
        }
        catch (SocketException)
        {
            return Denied("MCP.Endpoint.BlockedAddress", "The MCP endpoint host could not be resolved safely.");
        }

        if (addresses.Length == 0
            || addresses.Any(address => !IsAllowedResolvedAddress(address)))
        {
            return Denied("MCP.Endpoint.BlockedAddress", "The MCP endpoint address is not allowed.");
        }

        return syntax;
    }

    private static bool IsBlockedHostName(string host) =>
        IsLoopbackHostName(host)
        || host.Equals("metadata.google.internal", StringComparison.OrdinalIgnoreCase)
        || host.Equals("metadata", StringComparison.OrdinalIgnoreCase);

    private static bool IsLoopbackHostName(string host) =>
        string.Equals(host.TrimEnd('.'), "localhost", StringComparison.OrdinalIgnoreCase)
        || host.TrimEnd('.').EndsWith(".localhost", StringComparison.OrdinalIgnoreCase);

    private bool IsAllowedResolvedAddress(IPAddress address)
    {
        if (!IsBlockedAddress(address))
        {
            return true;
        }

        return IsLocalRequest() && IsLoopbackAddress(address);
    }

    private static bool IsBlockedAddress(IPAddress address)
    {
        if (IPAddress.IsLoopback(address)
            || address.IsIPv6LinkLocal
            || address.IsIPv6SiteLocal
            || address.IsIPv6Multicast)
        {
            return true;
        }

        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            var bytes = address.GetAddressBytes();
            return bytes[0] == 0
                || bytes[0] == 10
                || bytes[0] == 127
                || (bytes[0] == 169 && bytes[1] == 254)
                || (bytes[0] == 172 && bytes[1] is >= 16 and <= 31)
                || (bytes[0] == 192 && bytes[1] == 168);
        }

        var ipv6 = address.GetAddressBytes();
        return (ipv6[0] & 0xfe) == 0xfc;
    }

    private static bool IsLoopbackAddress(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        return IPAddress.IsLoopback(address);
    }

    private bool IsLocalRequest()
    {
        var context = _httpContextAccessor?.HttpContext;
        if (context == null)
        {
            return false;
        }

        var requestHost = context.Request.Host.Host;
        if (!IsLoopbackHostName(requestHost)
            && (!IPAddress.TryParse(requestHost, out var requestHostAddress)
                || !IsLoopbackAddress(requestHostAddress)))
        {
            return false;
        }

        var remoteAddress = context.Connection.RemoteIpAddress;
        if (remoteAddress == null)
        {
            return false;
        }

        if (IsLoopbackAddress(remoteAddress))
        {
            return true;
        }

        var localAddress = context.Connection.LocalIpAddress;
        return localAddress != null
            && AddressesEqual(remoteAddress, localAddress);
    }

    private static bool AddressesEqual(IPAddress left, IPAddress right)
    {
        if (left.IsIPv4MappedToIPv6)
        {
            left = left.MapToIPv4();
        }

        if (right.IsIPv4MappedToIPv6)
        {
            right = right.MapToIPv4();
        }

        return left.Equals(right);
    }

    private static McpEndpointUrlValidationResult Denied(string key, string fallback) =>
        new(false, null, McpResource.Get(key, fallback));
}

public sealed record McpEndpointUrlValidationResult(
    bool Allowed,
    Uri? Uri,
    string? ErrorMessage);

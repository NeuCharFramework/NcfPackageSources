/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: Microsoft365TokenStore.cs
    File description: local encrypted Microsoft 365 token persistence

    Created by: Senparc - 20261203

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.2 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Hosting;

namespace Senparc.Xncf.Connectors.Domain.Services;

public sealed class Microsoft365TokenStore
{
    private readonly string _root;
    private readonly IDataProtector _protector;

    public Microsoft365TokenStore(IHostEnvironment environment, IDataProtectionProvider dataProtection)
    {
        _root = Path.Combine(environment.ContentRootPath, "App_Data", "Connectors", "Microsoft365");
        _protector = dataProtection.CreateProtector("Senparc.Xncf.Connectors.Microsoft365.TokenStore.v1");
    }

    public async Task<string?> ReadAsync(string instanceId, CancellationToken cancellationToken)
    {
        var path = GetPath(instanceId);
        if (!File.Exists(path))
        {
            return null;
        }
        var protectedText = await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
        try
        {
            return _protector.Unprotect(protectedText);
        }
        catch (CryptographicException)
        {
            throw new Microsoft365ConnectorException(
                "The locally stored Microsoft 365 authorization can no longer be decrypted. Reconnect Microsoft 365.");
        }
    }

    public async Task WriteAsync(string instanceId, string json, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_root);
        var path = GetPath(instanceId);
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        var protectedText = _protector.Protect(json);
        await File.WriteAllTextAsync(temporary, protectedText, cancellationToken).ConfigureAwait(false);
        File.Move(temporary, path, true);
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }
    }

    public void Delete(string instanceId)
    {
        var path = GetPath(instanceId);
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private string GetPath(string instanceId)
    {
        if (string.IsNullOrWhiteSpace(instanceId)
            || instanceId.Any(character => !char.IsAsciiLetterOrDigit(character)))
        {
            throw new Microsoft365ConnectorException("The connector identifier is invalid.");
        }
        return Path.Combine(_root, instanceId + ".token");
    }
}

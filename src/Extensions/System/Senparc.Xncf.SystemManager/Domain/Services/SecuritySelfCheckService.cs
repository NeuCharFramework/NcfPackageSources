/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: SecuritySelfCheckService.cs
    File description: Senparc.Xncf.SystemManager.Domain.Services related implementation

    Created by: Senparc - 20261203

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Senparc.Ncf.Core.Security;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Senparc.Xncf.SystemManager.Domain.Services;

public sealed class SecuritySelfCheckService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IConfiguration _configuration;
    private readonly IHostEnvironment _environment;

    public SecuritySelfCheckService(
        IServiceProvider serviceProvider,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        _serviceProvider = serviceProvider;
        _configuration = configuration;
        _environment = environment;
    }

    public SecuritySelfCheckReport Run()
    {
        var findings = new List<SecuritySelfCheckFinding>
        {
            CheckPasswordHashing(),
            CheckPostQuantumRuntime(),
            CheckJwtSigningKey(),
            CheckKeyDirectory("DataProtection-Keys", false),
            CheckKeyDirectory("PostQuantum-Keys", MLKem.IsSupported)
        };

        return new SecuritySelfCheckReport(
            DateTimeOffset.UtcNow,
            findings.All(item => item.Status == SecurityCheckStatus.Passed),
            findings);
    }

    private static SecuritySelfCheckFinding CheckPasswordHashing()
    {
        const string probe = "security-self-check-probe";
        var hash = NcfPasswordHasher.HashPassword(probe);
        var success = NcfPasswordHasher.IsCurrentFormat(hash)
                      && NcfPasswordHasher.Verify(probe, hash)
                      && !NcfPasswordHasher.Verify(probe + "-invalid", hash);
        return Finding(
            "password-hashing",
            success ? SecurityCheckStatus.Passed : SecurityCheckStatus.Failed,
            "Password.Hashing.Title",
            success ? "Password.Hashing.Ready" : "Password.Hashing.Problem");
    }

    private SecuritySelfCheckFinding CheckPostQuantumRuntime()
    {
        if (!MLKem.IsSupported)
        {
            return Finding(
                "post-quantum-runtime",
                SecurityCheckStatus.Warning,
                "PostQuantum.Runtime.Title",
                "PostQuantum.Runtime.Unavailable",
                "PostQuantum.Runtime.UnavailableAction");
        }

        var provider = _serviceProvider.GetService<IPostQuantumKeyProvider>();
        return provider == null
            ? Finding(
                "post-quantum-runtime",
                SecurityCheckStatus.Failed,
                "PostQuantum.Runtime.Title",
                "PostQuantum.Runtime.ProviderMissing",
                "PostQuantum.Runtime.ProviderMissingAction")
            : Finding(
                "post-quantum-runtime",
                SecurityCheckStatus.Passed,
                "PostQuantum.Runtime.Title",
                "PostQuantum.Runtime.Ready");
    }

    private SecuritySelfCheckFinding CheckJwtSigningKey()
    {
        var secret = _configuration["BackendJwt:SecretKey"];
        if (string.IsNullOrWhiteSpace(secret))
        {
            return Finding(
                "jwt-signing-key",
                SecurityCheckStatus.Failed,
                "Jwt.Key.Title",
                "Jwt.Key.Missing",
                "Jwt.Key.MissingAction");
        }

        var length = Encoding.UTF8.GetByteCount(secret);
        if (secret.Contains("#{", StringComparison.Ordinal)
            || secret.Contains("change-this", StringComparison.OrdinalIgnoreCase)
            || secret.Contains("placeholder", StringComparison.OrdinalIgnoreCase))
        {
            return Finding(
                "jwt-signing-key",
                SecurityCheckStatus.Failed,
                "Jwt.Key.Title",
                "Jwt.Key.Placeholder",
                "Jwt.Key.MissingAction");
        }

        return length < 32
            ? Finding(
                "jwt-signing-key",
                SecurityCheckStatus.Warning,
                "Jwt.Key.Title",
                "Jwt.Key.Short",
                "Jwt.Key.ShortAction")
            : Finding(
                "jwt-signing-key",
                SecurityCheckStatus.Passed,
                "Jwt.Key.Title",
                "Jwt.Key.Ready");
    }

    private SecuritySelfCheckFinding CheckKeyDirectory(string directoryName, bool required)
    {
        var directoryPath = Path.Combine(_environment.ContentRootPath, "App_Data", directoryName);
        if (!Directory.Exists(directoryPath))
        {
            return Finding(
                $"key-directory-{directoryName}",
                required ? SecurityCheckStatus.Failed : SecurityCheckStatus.Warning,
                "KeyDirectory.Title",
                "KeyDirectory.Missing",
                "KeyDirectory.MissingAction",
                directoryName);
        }

        if (OperatingSystem.IsWindows())
        {
            return Finding(
                $"key-directory-{directoryName}",
                SecurityCheckStatus.Passed,
                "KeyDirectory.Title",
                "KeyDirectory.Windows",
                null,
                directoryName);
        }

        try
        {
            var mode = File.GetUnixFileMode(directoryPath);
            var groupOrOtherAccess =
                (UnixFileMode.GroupRead
                 | UnixFileMode.GroupWrite
                 | UnixFileMode.GroupExecute
                 | UnixFileMode.OtherRead
                 | UnixFileMode.OtherWrite
                 | UnixFileMode.OtherExecute);
            var isRestricted = (mode & groupOrOtherAccess) == 0;
            return Finding(
                $"key-directory-{directoryName}",
                isRestricted ? SecurityCheckStatus.Passed : SecurityCheckStatus.Warning,
                "KeyDirectory.Title",
                isRestricted ? "KeyDirectory.Restricted" : "KeyDirectory.Exposed",
                isRestricted ? null : "KeyDirectory.ExposedAction",
                directoryName);
        }
        catch (Exception exception) when (
            exception is IOException
                or UnauthorizedAccessException
                or NotSupportedException)
        {
            return Finding(
                $"key-directory-{directoryName}",
                SecurityCheckStatus.Warning,
                "KeyDirectory.Title",
                "KeyDirectory.PermissionUnknown",
                "KeyDirectory.PermissionUnknownAction",
                directoryName);
        }
    }

    private static SecuritySelfCheckFinding Finding(
        string code,
        SecurityCheckStatus status,
        string titleKey,
        string detailKey,
        string actionKey = null,
        params object[] arguments)
    {
        return new SecuritySelfCheckFinding(
            code,
            status,
            SystemManagerResource.Get($"Security.Status.{status}"),
            SystemManagerResource.Get(titleKey),
            SystemManagerResource.Format(detailKey, SystemManagerResource.Get(detailKey), arguments),
            actionKey == null ? null : SystemManagerResource.Get(actionKey));
    }
}

public enum SecurityCheckStatus
{
    Passed,
    Warning,
    Failed
}

public sealed record SecuritySelfCheckFinding(
    string Code,
    SecurityCheckStatus Status,
    string StatusText,
    string Title,
    string Detail,
    string Recommendation);

public sealed record SecuritySelfCheckReport(
    DateTimeOffset CheckedAt,
    bool Healthy,
    IReadOnlyList<SecuritySelfCheckFinding> Findings);

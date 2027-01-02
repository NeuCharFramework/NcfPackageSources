/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: IXncfSandboxPreviewService.cs
    File description: Related implementation.

    Created by: Senparc - 20260814

    Modified by: Senparc - 20260815
    Change description: v0.2.0 Updated module behavior and related support.

    Modified by: Senparc - 20260817
    Change description: v0.2.0 Updated module behavior and related support.

    Modified by: Senparc - 20260822
    Change description: v0.2.0 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.3.2 Localized sandbox setup and runtime surfaces

    Modified by: Senparc - 20270102
    Change description: v1.1.0-preview.2 Expose contracts for sandbox migration generation.

----------------------------------------------------------------*/

namespace Senparc.Xncf.Sandbox.Abstractions;

/// <summary>
/// Cross-module contract for a fixed-function NCF preview workload. XncfBuilder references only
/// this assembly, so the builder can fail closed when the optional Sandbox module is not installed.
/// </summary>
public interface IXncfSandboxPreviewService
{
    Task<XncfSandboxPreviewInfo> StartAsync(
        XncfSandboxPreviewRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<XncfSandboxMigrationArtifact>> GenerateMigrationsAsync(
        XncfSandboxMigrationRequest request,
        CancellationToken cancellationToken = default);

    Task StopAsync(string sandboxSessionId, CancellationToken cancellationToken = default);
}

public sealed class XncfSandboxPreviewRequest
{
    /// <summary>Sanitized, isolated source snapshot; never a production checkout.</summary>
    public string SourceWorkspacePath { get; init; } = string.Empty;
    /// <summary>Path to the solution relative to <see cref="SourceWorkspacePath"/>.</summary>
    public string SolutionRelativePath { get; init; } = string.Empty;
    public string ModuleProjectName { get; init; } = string.Empty;
    public int OwnerUserId { get; init; }
    /// <summary>
    /// Disabled by default. A Sandbox administrator must separately configure an approved,
    /// restricted package mirror network before this can ever be enabled.
    /// </summary>
    public bool AllowDependencyRestoreNetwork { get; init; }
}

public sealed class XncfSandboxPreviewInfo
{
    public string SandboxSessionId { get; init; } = string.Empty;
    public SandboxSessionStatus Status { get; init; }
    public string? AccessUrl { get; init; }
    public string? StatusMessage { get; init; }
}

public sealed class XncfSandboxMigrationRequest
{
    public string SandboxSessionId { get; init; } = string.Empty;
    public string SolutionRelativePath { get; init; } = string.Empty;
    public string ModuleProjectName { get; init; } = string.Empty;
    public string MigrationContextBaseName { get; init; } = string.Empty;
    public string MigrationName { get; init; } = string.Empty;
    public IReadOnlyList<string> DatabaseProviders { get; init; } = Array.Empty<string>();
}

public sealed class XncfSandboxMigrationArtifact
{
    public string Provider { get; init; } = string.Empty;
    public string RelativePath { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;
    public string Sha256 { get; init; } = string.Empty;
}

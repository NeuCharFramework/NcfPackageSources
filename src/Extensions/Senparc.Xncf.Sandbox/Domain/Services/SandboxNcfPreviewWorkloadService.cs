/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: SandboxNcfPreviewWorkloadService.cs
    File description: Related implementation.

    Created by: Senparc - 20260814

    Modified by: Senparc - 20260815
    Change description: v0.2.0 add the NCF preview sandbox workload

    Modified by: Senparc - 20260822
    Change description: v0.2.0 enhance sandbox preview, Jupyter workspace, and session lifecycle management

    Modified by: Senparc - 20261119
    Change description: v0.4.4 Localized sandbox setup and runtime surfaces

    Modified by: Senparc - 20261127
    Change description: v0.4.4.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20270102
    Change description: v1.1.0-preview.4 Generate provider-specific migrations in isolated preview sandboxes.

----------------------------------------------------------------*/

using Microsoft.Extensions.Options;
using Senparc.Xncf.Sandbox.Abstractions;
using Senparc.Xncf.Sandbox.Domain.Services.Runtime;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Senparc.Xncf.Sandbox.Domain.Services;

/// <summary>
/// The Builder can only provide a sanitized snapshot and a validated relative solution path. This
/// service makes a second, Sandbox-owned copy before the container starts; no production checkout
/// is mounted into Docker and no arbitrary command is accepted.
/// </summary>
public sealed class SandboxNcfPreviewWorkloadService : IXncfSandboxPreviewService
{
    private const long MaxWorkspaceBytes = 768L * 1024 * 1024;

    private readonly SandboxOrchestrator _orchestrator;
    private readonly ISandboxImageResolver _imageResolver;
    private readonly SandboxNcfPreviewOptions _options;

    public SandboxNcfPreviewWorkloadService(
        SandboxOrchestrator orchestrator,
        ISandboxImageResolver imageResolver,
        IOptions<SandboxNcfPreviewOptions> options)
    {
        _orchestrator = orchestrator;
        _imageResolver = imageResolver;
        _options = options?.Value ?? new SandboxNcfPreviewOptions();
    }

    public async Task<XncfSandboxPreviewInfo> StartAsync(
        XncfSandboxPreviewRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!_options.Enabled)
        {
            throw new InvalidOperationException(
                "Sandbox NCF 预览默认关闭。管理员须先启用 SenparcXncfSandbox:NcfPreview:Enabled，并配置不可变的受信任镜像 digest。");
        }
        if (!Directory.Exists(request.SourceWorkspacePath))
        {
            throw new DirectoryNotFoundException("隔离源码工作区不存在，Sandbox 不会接受目标源码路径。");
        }
        ValidateRelativePath(request.SolutionRelativePath, nameof(request.SolutionRelativePath));
        ValidateModuleName(request.ModuleProjectName);
        if (!File.Exists(Path.Combine(request.SourceWorkspacePath, request.SolutionRelativePath)))
        {
            throw new FileNotFoundException("Sandbox 工作区中未找到指定解决方案。", request.SolutionRelativePath);
        }
        if (!SandboxTemplateCatalog.TryGet(SandboxTemplateKeys.NcfPreview, out var template))
        {
            throw new InvalidOperationException("Sandbox 未注册 NCF 预览模板。");
        }

        var image = _imageResolver.Resolve(template.Key, template.Image);
        if (!image.Contains("@sha256:", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "请在 SenparcXncfSandbox:Images:Overrides:ncf-preview 配置镜像 digest；标签（tag）不能作为不可信代码预览的镜像身份。");
        }

        if (_options.AllowDependencyRestoreNetwork && string.IsNullOrWhiteSpace(_options.RestoreNetworkName))
        {
            throw new InvalidOperationException("已启用依赖还原网络，但未配置专用包镜像 Docker 网络。");
        }

        // If the administrator leaves the option disabled, the workload still runs with
        // --network none and can use only dependencies already embedded in the approved image.
        // This makes the secure default useful while retaining an explicit path for package-mirror
        // based restores in configured deployments.
        var allowRestoreNetwork = request.AllowDependencyRestoreNetwork
                                  && _options.AllowDependencyRestoreNetwork;

        var result = await _orchestrator.CreateAsync(
                request.OwnerUserId,
                SandboxTemplateKeys.NcfPreview,
                SandboxRuntimeKind.Docker,
                initializeWorkspace: (destination, token) => CopyWorkspaceAsync(request.SourceWorkspacePath, destination, token),
                ncfPreview: new SandboxNcfPreviewRuntimeOptions
                {
                    SolutionRelativePath = request.SolutionRelativePath,
                    ModuleProjectName = request.ModuleProjectName,
                    // Docker derives the final path from its server-generated session id.
                    BasePath = string.Empty,
                    AllowDependencyRestoreNetwork = allowRestoreNetwork,
                    RestoreNetworkName = _options.RestoreNetworkName,
                    StartupTimeoutSeconds = Math.Clamp(_options.StartupTimeoutSeconds, 30, 600)
                },
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        // CreateAsync allocates the session id. The runtime options need the exact path-base, so
        // the orchestrator replaces the placeholder after it has generated the id (see below).
        return new XncfSandboxPreviewInfo
        {
            SandboxSessionId = result.SessionId,
            Status = result.Status,
            AccessUrl = result.AccessUrl,
            StatusMessage = result.StatusMessage
        };
    }

    public async Task<IReadOnlyList<XncfSandboxMigrationArtifact>> GenerateMigrationsAsync(
        XncfSandboxMigrationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateRelativePath(request.SolutionRelativePath, nameof(request.SolutionRelativePath));
        ValidateModuleName(request.ModuleProjectName);
        ValidateIdentifier(request.MigrationContextBaseName, nameof(request.MigrationContextBaseName));
        ValidateIdentifier(request.MigrationName, nameof(request.MigrationName));

        var supportedProviders = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Dm", "MySql", "Oracle", "PostgreSQL", "SqlServer", "Sqlite"
        };
        var providers = request.DatabaseProviders
            .Where(provider => !string.IsNullOrWhiteSpace(provider))
            .Select(provider => provider.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(provider => provider, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (providers.Length == 0 || providers.Any(provider => !supportedProviders.Contains(provider)))
        {
            throw new ArgumentException("至少选择一个受支持的 NCF 数据库提供程序。", nameof(request.DatabaseProviders));
        }

        var solutionDirectory = Path.GetDirectoryName(request.SolutionRelativePath.Replace('\\', '/')) ?? string.Empty;
        var workspaceRoot = Path.GetFullPath(Path.Combine("/workspace", solutionDirectory));
        var moduleProjectFullPath = ResolveModuleProjectPath(workspaceRoot, request.ModuleProjectName);
        var moduleProject = Path.GetRelativePath("/workspace", moduleProjectFullPath).Replace('\\', '/');
        var moduleRoot = Path.GetDirectoryName(moduleProject)?.Replace('\\', '/') ?? string.Empty;
        var webProject = CombineRelative(solutionDirectory, "Senparc.Web", "Senparc.Web.csproj");
        var artifacts = new List<XncfSandboxMigrationArtifact>();
        long totalBytes = 0;

        foreach (var provider in providers)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var migrationDirectory = CombineRelative(moduleRoot, "Domain", "Migrations", provider);
            var priorFiles = await CaptureMigrationFilesAsync(
                    request.SandboxSessionId,
                    migrationDirectory,
                    cancellationToken)
                .ConfigureAwait(false);
            var contextName = request.MigrationContextBaseName + "_" + provider;
            var command = BuildMigrationCommand(
                request.MigrationName,
                contextName,
                moduleProject,
                webProject,
                CombineRelative("Domain", "Migrations", provider));
            var result = await _orchestrator.ExecNcfPreviewCommandAsync(
                    request.SandboxSessionId,
                    command,
                    solutionDirectory,
                    timeoutSeconds: 600,
                    cancellationToken)
                .ConfigureAwait(false);
            if (result.ExitCode != 0)
            {
                var details = string.Join(
                    Environment.NewLine,
                    new[] { result.StdErr, result.StdOut }.Where(output => !string.IsNullOrWhiteSpace(output)));
                throw new InvalidOperationException(
                    $"Sandbox dotnet ef migrations add 失败（{provider}，退出码 {result.ExitCode}）：{Truncate(details, 3000)}");
            }

            var currentFiles = await CaptureMigrationFilesAsync(
                    request.SandboxSessionId,
                    migrationDirectory,
                    cancellationToken)
                .ConfigureAwait(false);
            var modulePrefix = moduleRoot.TrimEnd('/') + "/";
            foreach (var file in currentFiles)
            {
                if (priorFiles.TryGetValue(file.Key, out var previousHash)
                    && string.Equals(previousHash.Sha256, file.Value.Sha256, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var relativePath = file.Key.StartsWith(modulePrefix, StringComparison.OrdinalIgnoreCase)
                    ? file.Key[modulePrefix.Length..]
                    : throw new InvalidOperationException("Sandbox 返回的迁移文件超出了目标模块目录。");
                totalBytes += Encoding.UTF8.GetByteCount(file.Value.Content);
                if (totalBytes > 8 * 1024 * 1024 || artifacts.Count >= 24)
                {
                    throw new InvalidOperationException("生成的迁移文件超过 Sandbox 返回大小或文件数上限。");
                }

                artifacts.Add(new XncfSandboxMigrationArtifact
                {
                    Provider = provider,
                    RelativePath = relativePath,
                    Content = file.Value.Content,
                    Sha256 = file.Value.Sha256
                });
            }
        }

        if (artifacts.Count == 0)
        {
            throw new InvalidOperationException("EF Core 命令成功，但没有生成或更新 provider-specific migration 文件。");
        }

        return artifacts;
    }

    /// <summary>
    /// Stops and destroys the Sandbox preview associated with a session.
    /// </summary>
    /// <param name="sandboxSessionId">The Sandbox session identifier.</param>
    /// <param name="cancellationToken">Token used to cancel cleanup.</param>
    /// <returns>A task that completes after destruction is requested.</returns>
    public Task StopAsync(string sandboxSessionId, CancellationToken cancellationToken = default) =>
        _orchestrator.DestroyAsync(sandboxSessionId, cancellationToken);

    /// <summary>
    /// Copies a bounded workspace tree while rejecting symbolic links.
    /// </summary>
    /// <param name="sourceRoot">The source workspace directory.</param>
    /// <param name="destinationRoot">The destination directory.</param>
    /// <param name="cancellationToken">Token used to cancel copying.</param>
    /// <exception cref="UnauthorizedAccessException">Thrown when a symbolic link is encountered.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the copied size exceeds the safety limit.</exception>
    private static async Task CopyWorkspaceAsync(string sourceRoot, string destinationRoot, CancellationToken cancellationToken)
    {
        var source = Path.GetFullPath(sourceRoot);
        var destination = Path.GetFullPath(destinationRoot);
        Directory.CreateDirectory(destination);
        long copiedBytes = 0;
        var pending = new Stack<(string Source, string Relative)>();
        pending.Push((source, string.Empty));

        while (pending.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (current, relative) = pending.Pop();
            var currentInfo = new DirectoryInfo(current);
            if (currentInfo.Attributes.HasFlag(FileAttributes.ReparsePoint))
            {
                throw new UnauthorizedAccessException("Sandbox 拒绝复制符号链接目录。");
            }

            foreach (var directory in Directory.EnumerateDirectories(current))
            {
                var info = new DirectoryInfo(directory);
                if (string.Equals(info.Name, ".git", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                if (info.Attributes.HasFlag(FileAttributes.ReparsePoint))
                {
                    throw new UnauthorizedAccessException("Sandbox 拒绝复制符号链接目录。");
                }
                pending.Push((info.FullName, Path.Combine(relative, info.Name)));
            }

            foreach (var filePath in Directory.EnumerateFiles(current))
            {
                var info = new FileInfo(filePath);
                if (info.Attributes.HasFlag(FileAttributes.ReparsePoint))
                {
                    throw new UnauthorizedAccessException("Sandbox 拒绝复制符号链接文件。");
                }
                copiedBytes += info.Length;
                if (copiedBytes > MaxWorkspaceBytes)
                {
                    throw new InvalidOperationException("Sandbox 工作区超过 768 MB 安全上限。");
                }

                var target = Path.Combine(destination, relative, info.Name);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                await using var input = new FileStream(info.FullName, FileMode.Open, FileAccess.Read, FileShare.Read);
                await using var output = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                await input.CopyToAsync(output, 81920, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    /// <summary>
    /// Validates that a preview path is relative and contains no traversal/control characters.
    /// </summary>
    /// <param name="value">The path value.</param>
    /// <param name="parameterName">The parameter name used in the exception.</param>
    /// <exception cref="ArgumentException">Thrown when the path is unsafe.</exception>
    private static void ValidateRelativePath(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value)
            || Path.IsPathRooted(value)
            || value.Contains("..", StringComparison.Ordinal)
            || value.IndexOfAny(new[] { '\r', '\n', '\0' }) >= 0)
        {
            throw new ArgumentException("只允许 Sandbox 工作区内的相对解决方案路径。", parameterName);
        }
    }

    /// <summary>
    /// Validates an XNCF module project name against the supported identifier characters.
    /// </summary>
    /// <param name="value">The module name.</param>
    /// <exception cref="ArgumentException">Thrown when the module name is invalid.</exception>
    private static void ValidateModuleName(string value)
    {
        if (string.IsNullOrWhiteSpace(value)
            || value.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
            || value.Any(ch => !(char.IsLetterOrDigit(ch) || ch is '.' or '-' or '_')))
        {
            throw new ArgumentException("模块项目名称无效。", nameof(value));
        }
    }

    private static string ResolveModuleProjectPath(string searchRoot, string moduleProjectName)
    {
        var excludedDirectories = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".git", "bin", "obj", "node_modules", ".ncf-preview-publish"
        };
        var pending = new Stack<string>();
        pending.Push(searchRoot);
        var matches = new List<string>(2);
        while (pending.Count > 0)
        {
            var current = pending.Pop();
            foreach (var directory in Directory.EnumerateDirectories(current))
            {
                var info = new DirectoryInfo(directory);
                if (!excludedDirectories.Contains(info.Name)
                    && !info.Attributes.HasFlag(FileAttributes.ReparsePoint))
                {
                    pending.Push(info.FullName);
                }
            }

            var projectFile = Path.Combine(current, moduleProjectName + ".csproj");
            if (File.Exists(projectFile))
            {
                matches.Add(Path.GetFullPath(projectFile));
                if (matches.Count > 1)
                {
                    throw new InvalidOperationException(
                        $"Sandbox 工作区中找到多个 {moduleProjectName}.csproj，无法安全确定迁移目标。");
                }
            }
        }

        return matches.SingleOrDefault()
            ?? throw new FileNotFoundException(
                $"Sandbox 工作区中未找到模块项目 {moduleProjectName}.csproj。");
    }

    private async Task<Dictionary<string, (string Content, string Sha256)>> CaptureMigrationFilesAsync(
            string sandboxSessionId,
            string relativeDirectory,
            CancellationToken cancellationToken)
        {
            IReadOnlyList<SandboxWorkspaceFileInfo> listedFiles;
            try
            {
                listedFiles = await _orchestrator.ListNcfPreviewWorkspaceFilesAsync(
                        sandboxSessionId,
                        relativeDirectory,
                        maxItems: 200,
                        cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (DirectoryNotFoundException)
            {
                return new Dictionary<string, (string Content, string Sha256)>(StringComparer.OrdinalIgnoreCase);
            }
            if (listedFiles.Count >= 200)
            {
                throw new InvalidOperationException("The selected provider migration folder exceeds the bounded file count.");
            }
            var result = new Dictionary<string, (string Content, string Sha256)>(StringComparer.OrdinalIgnoreCase);
            foreach (var file in listedFiles)
            {
                if (!Path.GetExtension(file.RelativePath).Equals(".cs", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var contentBytes = (await _orchestrator.ReadNcfPreviewWorkspaceFileAsync(
                        sandboxSessionId,
                        file.RelativePath,
                        maxBytes: 2 * 1024 * 1024,
                        cancellationToken)
                    .ConfigureAwait(false)).Content;
                var content = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true)
                    .GetString(contentBytes);
                var sha256 = Convert.ToHexString(SHA256.HashData(contentBytes)).ToLowerInvariant();
                result[file.RelativePath.Replace('\\', '/')] = (content, sha256);
            }
            return result;
        }

        internal static string BuildMigrationCommand(
            string migrationName,
            string contextName,
            string moduleProjectRelativePath,
            string startupProjectRelativePath,
            string outputDirectory)
        {
            ValidateIdentifier(migrationName, nameof(migrationName));
            ValidateIdentifier(contextName, nameof(contextName));
            ValidateRelativePath(moduleProjectRelativePath, nameof(moduleProjectRelativePath));
            ValidateRelativePath(startupProjectRelativePath, nameof(startupProjectRelativePath));
            ValidateRelativePath(outputDirectory, nameof(outputDirectory));
            return string.Join(" ", new[]
            {
                "dotnet", "ef", "migrations", "add",
                ShellQuote(migrationName),
                "--context", ShellQuote(contextName),
                "--project", ShellQuote(moduleProjectRelativePath),
                "--startup-project", ShellQuote(startupProjectRelativePath),
                "--output-dir", ShellQuote(outputDirectory)
            });
        }

        private static void ValidateIdentifier(string value, string parameterName)
        {
            if (string.IsNullOrWhiteSpace(value)
                || !Regex.IsMatch(value, "^[A-Za-z_][A-Za-z0-9_]{0,99}$", RegexOptions.CultureInvariant))
            {
                throw new ArgumentException("Only a simple .NET identifier is allowed.", parameterName);
            }
        }

        private static string CombineRelative(params string[] parts) =>
            string.Join("/", parts.Where(part => !string.IsNullOrWhiteSpace(part))
                .Select(part => part.Replace('\\', '/').Trim('/')));

        private static string ShellQuote(string value) =>
            "'" + value.Replace("'", "'\"'\"'", StringComparison.Ordinal) + "'";

        private static string Truncate(string value, int maxLength) =>
            string.IsNullOrEmpty(value) || value.Length <= maxLength
                ? value ?? string.Empty
                : value[..maxLength];
}

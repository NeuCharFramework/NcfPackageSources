/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: XncfWorkspaceFileService.cs
    File description: Related implementation.

    Created by: Senparc - 20260802

    Modified by: Senparc - 20260804
    Change description: v0.39.0-preview8 Updated module behavior and related support.

    Modified by: Senparc - 20260815
    Change description: v0.41.0 Updated module behavior and related support.

    Modified by: Senparc - 20260822
    Change description: v0.41.0 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.41.10 Localized XNCF Builder tools and template surfaces

    Modified by: Senparc - 20261127
    Change description: v0.42.0.0 add MCP endpoint gateway and tool invocation contracts

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Applied standardized copyright headers, XML documentation, and localization metadata across touch...

    Modified by: Senparc - 20270102
    Change description: v1.0.4-preview.5 Align the module-reported version with the package version.

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.XncfBuilder.Domain.Services.Workspace
{
    internal static class XncfWorkspaceFileService
    {
        private const int MaxTextFileBytes = 4 * 1024 * 1024;

        private static readonly HashSet<string> ExcludedDirectoryNames = new(StringComparer.OrdinalIgnoreCase)
        {
            ".git",
            ".idea",
            ".vs",
            ".vscode",
            "bin",
            "node_modules",
            "obj",
            "packages"
        };

        /// <summary>
        /// Resolves a unique module project directory from a solution path and full project name.
        /// </summary>
        /// <param name="solutionFilePath">The solution file path.</param>
        /// <param name="moduleName">The full XNCF project name.</param>
        /// <returns>The module directory.</returns>
        internal static string ResolveModuleDirectory(string solutionFilePath, string moduleName)
        {
            if (string.IsNullOrWhiteSpace(solutionFilePath)
                || !string.Equals(Path.GetExtension(solutionFilePath), ".sln", StringComparison.OrdinalIgnoreCase)
                || !File.Exists(solutionFilePath))
            {
                throw new FileNotFoundException("未找到 XNCF 工作区解决方案文件。", solutionFilePath);
            }

            ValidateModuleName(moduleName);

            var solutionDirectory = Path.GetDirectoryName(Path.GetFullPath(solutionFilePath))
                ?? throw new InvalidOperationException("无法获取 XNCF 工作区解决方案目录。");
            var directModuleDirectory = Path.Combine(solutionDirectory, moduleName);
            var directProjectFile = Path.Combine(directModuleDirectory, $"{moduleName}.csproj");
            if (File.Exists(directProjectFile))
            {
                EnsureNoSymbolicLink(solutionDirectory, directModuleDirectory);
                return Path.GetFullPath(directModuleDirectory);
            }

            var matches = EnumerateModuleDirectories(solutionDirectory, moduleName)
                .Distinct(GetPathComparer())
                .Take(2)
                .ToArray();

            return matches.Length switch
            {
                0 => throw new DirectoryNotFoundException($"未找到模块 {moduleName} 的项目目录；模块名称必须完整匹配，例如 Senparc.Xncf.XncfBuilder。"),
                1 => matches[0],
                _ => throw new InvalidOperationException($"找到多个名为 {moduleName} 的 XNCF 项目，请使用无歧义的解决方案工作区。")
            };
        }

        /// <summary>
        /// Resolves a relative module file path while rejecting traversal, directories, and symbolic links.
        /// </summary>
        /// <param name="moduleDirectory">The trusted module root.</param>
        /// <param name="relativeFilePath">The module-relative file path.</param>
        /// <returns>The validated physical file path.</returns>
        internal static string ResolveFilePath(string moduleDirectory, string relativeFilePath)
        {
            if (string.IsNullOrWhiteSpace(relativeFilePath))
            {
                throw new ArgumentException("必须提供模块内的相对文件路径。", nameof(relativeFilePath));
            }

            var normalizedRelativePath = relativeFilePath
                .Replace('\\', Path.DirectorySeparatorChar)
                .Replace('/', Path.DirectorySeparatorChar);
            if (Path.IsPathRooted(normalizedRelativePath)
                || (normalizedRelativePath.Length >= 2
                    && char.IsLetter(normalizedRelativePath[0])
                    && normalizedRelativePath[1] == ':'))
            {
                throw new ArgumentException("只允许访问模块目录内的相对文件路径。", nameof(relativeFilePath));
            }

            var moduleRoot = Path.GetFullPath(moduleDirectory);
            var fullFilePath = Path.GetFullPath(Path.Combine(moduleRoot, normalizedRelativePath));
            var modulePrefix = moduleRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            if (!fullFilePath.StartsWith(modulePrefix, GetPathComparison()))
            {
                throw new UnauthorizedAccessException("文件路径超出了所选 XNCF 模块目录。");
            }

            EnsureNoSymbolicLink(moduleRoot, fullFilePath);
            if (Directory.Exists(fullFilePath))
            {
                throw new IOException("目标路径是目录，不能作为代码文件读取或写入。");
            }

            return fullFilePath;
        }

        /// <summary>
        /// Reads a bounded UTF-8 text file and returns its SHA-256 fingerprint.
        /// </summary>
        /// <param name="moduleDirectory">The trusted module root.</param>
        /// <param name="relativeFilePath">The module-relative file path.</param>
        /// <param name="cancellationToken">Token used to cancel reading.</param>
        /// <returns>File path, text content, and fingerprint.</returns>
        internal static async Task<XncfWorkspaceReadResult> ReadTextAsync(
            string moduleDirectory,
            string relativeFilePath,
            CancellationToken cancellationToken = default)
        {
            var fullFilePath = ResolveFilePath(moduleDirectory, relativeFilePath);
            if (!File.Exists(fullFilePath))
            {
                throw new FileNotFoundException("模块文件不存在。", relativeFilePath);
            }

            if (new FileInfo(fullFilePath).Length > MaxTextFileBytes)
            {
                throw new InvalidOperationException($"文件超过允许读取的 {MaxTextFileBytes / 1024 / 1024} MB 文本文件上限。");
            }

            var bytes = await File.ReadAllBytesAsync(fullFilePath, cancellationToken).ConfigureAwait(false);
            if (bytes.Length > MaxTextFileBytes)
            {
                throw new InvalidOperationException($"文件超过允许读取的 {MaxTextFileBytes / 1024 / 1024} MB 文本文件上限。");
            }

            await using var contentStream = new MemoryStream(bytes, writable: false);
            using var reader = new StreamReader(
                contentStream,
                Encoding.UTF8,
                detectEncodingFromByteOrderMarks: true);
            var content = await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);

            return new XncfWorkspaceReadResult(fullFilePath, content, ComputeSha256(bytes));
        }

        /// <summary>
        /// Atomically writes an allowed code/resource file with size, NUL, path, symlink,
        /// and optimistic SHA-256 checks.
        /// </summary>
        /// <param name="moduleDirectory">The trusted module root.</param>
        /// <param name="relativeFilePath">The module-relative writable file path.</param>
        /// <param name="content">The replacement text content.</param>
        /// <param name="expectedSha256">Optional fingerprint captured before editing.</param>
        /// <param name="cancellationToken">Token used to cancel writing.</param>
        /// <returns>The write path, creation flag, previous fingerprint, and new fingerprint.</returns>
        internal static async Task<XncfWorkspaceWriteResult> WriteTextAtomicAsync(
            string moduleDirectory,
            string relativeFilePath,
            string content,
            string expectedSha256 = null,
            CancellationToken cancellationToken = default)
        {
            return await WriteTextAtomicCoreAsync(
                    moduleDirectory,
                    relativeFilePath,
                    content,
                    expectedSha256,
                    allowGeneratedMigration: false,
                    cancellationToken)
                .ConfigureAwait(false);
        }

        /// <summary>
        /// Writes migration source returned by the dedicated Sandbox dotnet-ef workflow.
        /// Chat file-write operations must use <see cref="WriteTextAtomicAsync"/> instead.
        /// </summary>
        internal static Task<XncfWorkspaceWriteResult> WriteGeneratedMigrationTextAtomicAsync(
            string moduleDirectory,
            string relativeFilePath,
            string content,
            string expectedSha256,
            CancellationToken cancellationToken = default)
        {
            ValidateGeneratedMigrationFile(relativeFilePath);
            return WriteTextAtomicCoreAsync(
                moduleDirectory,
                relativeFilePath,
                content,
                expectedSha256,
                allowGeneratedMigration: true,
                cancellationToken);
        }

        private static async Task<XncfWorkspaceWriteResult> WriteTextAtomicCoreAsync(
            string moduleDirectory,
            string relativeFilePath,
            string content,
            string expectedSha256,
            bool allowGeneratedMigration,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(content);

            // The isolated workspace is intentionally not a general file system. Keeping project,
            // restore and host configuration files immutable prevents an AI-generated edit from
            // adding packages, MSBuild targets, secrets or a different host execution path.
            if (allowGeneratedMigration)
            {
                ValidateGeneratedMigrationFile(relativeFilePath);
            }
            else
            {
                ValidateWritableCodeFile(relativeFilePath);
            }

            if (content.IndexOf('\0') >= 0)
            {
                throw new ArgumentException("代码文件内容不能包含 NUL 字符。", nameof(content));
            }

            var bytes = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(content);
            if (bytes.Length > MaxTextFileBytes)
            {
                throw new InvalidOperationException($"文件超过允许写入的 {MaxTextFileBytes / 1024 / 1024} MB 文本文件上限。");
            }

            var fullFilePath = ResolveFilePath(moduleDirectory, relativeFilePath);
            var fileExists = File.Exists(fullFilePath);
            var previousSha256 = fileExists ? ComputeFileSha256(fullFilePath) : null;
            if (!string.IsNullOrWhiteSpace(expectedSha256)
                && !string.Equals(expectedSha256.Trim(), previousSha256, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("文件在读取后已被其他操作修改，SHA-256 指纹不匹配；请重新读取后再提交。");
            }

            var directoryPath = Path.GetDirectoryName(fullFilePath)
                ?? throw new InvalidOperationException("无法获取目标文件目录。");
            Directory.CreateDirectory(directoryPath);
            EnsureNoSymbolicLink(Path.GetFullPath(moduleDirectory), directoryPath);

            var temporaryFilePath = Path.Combine(
                directoryPath,
                $".{Path.GetFileName(fullFilePath)}.{Guid.NewGuid():N}.xncfbuilder.tmp");
            try
            {
                await using (var stream = new FileStream(
                    temporaryFilePath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None,
                    bufferSize: 81920,
                    FileOptions.Asynchronous | FileOptions.WriteThrough))
                {
                    await stream.WriteAsync(bytes, cancellationToken).ConfigureAwait(false);
                    await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
                    stream.Flush(flushToDisk: true);
                }

                File.Move(temporaryFilePath, fullFilePath, overwrite: true);
            }
            finally
            {
                if (File.Exists(temporaryFilePath))
                {
                    File.Delete(temporaryFilePath);
                }
            }

            return new XncfWorkspaceWriteResult(
                fullFilePath,
                !fileExists,
                previousSha256,
                ComputeSha256(bytes));
        }

        /// <summary>
        /// Computes a lowercase SHA-256 digest for a file.
        /// </summary>
        /// <param name="filePath">The file to hash.</param>
        /// <returns>The lowercase hexadecimal digest.</returns>
        internal static string ComputeFileSha256(string filePath)
        {
            using var stream = File.OpenRead(filePath);
            return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
        }

        /// <summary>
        /// Validates that a relative path targets an allowed source/resource extension
        /// and is not a project, package, build, or application configuration file.
        /// </summary>
        /// <param name="relativeFilePath">The module-relative path to validate.</param>
        internal static void ValidateWritableCodeFile(string relativeFilePath)
        {
            if (string.IsNullOrWhiteSpace(relativeFilePath))
            {
                throw new ArgumentException("必须提供模块内的相对文件路径。", nameof(relativeFilePath));
            }

            var fileName = Path.GetFileName(relativeFilePath);
            var extension = Path.GetExtension(fileName);
            var normalizedPath = relativeFilePath.Replace('\\', '/');
            if (IsMigrationDirectoryPath(normalizedPath))
            {
                throw new UnauthorizedAccessException("EF migration source must be generated by the isolated dotnet-ef workflow.");
            }

            var allowedExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                ".cs", ".cshtml", ".razor", ".js", ".ts", ".css", ".scss", ".json", ".md", ".resx"
            };
            if (!allowedExtensions.Contains(extension))
            {
                throw new UnauthorizedAccessException("隔离开发工具仅允许写入模块代码、页面、脚本、样式、资源和 JSON/Markdown 文件。");
            }

            if (fileName.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase)
                || fileName.EndsWith(".props", StringComparison.OrdinalIgnoreCase)
                || fileName.EndsWith(".targets", StringComparison.OrdinalIgnoreCase)
                || fileName.Equals("nuget.config", StringComparison.OrdinalIgnoreCase)
                || fileName.StartsWith("appsettings", StringComparison.OrdinalIgnoreCase)
                || fileName.StartsWith("Directory.Build", StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException("隔离开发工具不允许修改项目、包源、MSBuild 或应用配置文件。");
            }
        }

        /// <summary>
        /// Validates a provider-specific migration source path produced by EF Core.
        /// </summary>
        internal static void ValidateGeneratedMigrationFile(string relativeFilePath)
        {
            if (string.IsNullOrWhiteSpace(relativeFilePath))
            {
                throw new ArgumentException("A migration file path is required.", nameof(relativeFilePath));
            }

            var normalizedPath = relativeFilePath.Replace('\\', '/');
            var segments = normalizedPath.Split('/', StringSplitOptions.RemoveEmptyEntries);
            var supportedProviders = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "Dm", "MySql", "Oracle", "PostgreSQL", "SqlServer", "Sqlite"
            };
            if (segments.Length < 4
                || !string.Equals(segments[0], "Domain", StringComparison.OrdinalIgnoreCase)
                || !string.Equals(segments[1], "Migrations", StringComparison.OrdinalIgnoreCase)
                || !supportedProviders.Contains(segments[2])
                || segments.Skip(3).Any(segment => segment is "." or "..")
                || !Path.GetExtension(segments[^1]).Equals(".cs", StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException("Only provider-specific C# files under Domain/Migrations may be imported from the Sandbox EF workflow.");
            }
        }

        private static bool IsMigrationDirectoryPath(string normalizedPath) =>
            normalizedPath.StartsWith("Domain/Migrations/", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalizedPath, "Domain/Migrations", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Computes the lowercase hexadecimal SHA-256 digest of an in-memory file payload.
        /// This digest is used for optimistic concurrency and result reporting.
        /// </summary>
        /// <param name="bytes">The file bytes to hash.</param>
        /// <returns>The lowercase hexadecimal SHA-256 digest.</returns>
        private static string ComputeSha256(byte[] bytes)
        {
            return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        }

        /// <summary>
        /// Finds module directories containing a matching project file while avoiding excluded/reparse paths.
        /// </summary>
        /// <param name="solutionDirectory">The solution directory to search.</param>
        /// <param name="moduleName">The module project name.</param>
        /// <returns>Matching module directories.</returns>
        private static IEnumerable<string> EnumerateModuleDirectories(string solutionDirectory, string moduleName)
        {
            var pending = new Stack<string>();
            pending.Push(solutionDirectory);

            while (pending.Count > 0)
            {
                var currentDirectory = pending.Pop();
                foreach (var directory in Directory.EnumerateDirectories(currentDirectory))
                {
                    var directoryInfo = new DirectoryInfo(directory);
                    if (ExcludedDirectoryNames.Contains(directoryInfo.Name)
                        || directoryInfo.Attributes.HasFlag(FileAttributes.ReparsePoint))
                    {
                        continue;
                    }

                    if (string.Equals(directoryInfo.Name, moduleName, StringComparison.OrdinalIgnoreCase)
                        && File.Exists(Path.Combine(directoryInfo.FullName, $"{moduleName}.csproj")))
                    {
                        yield return directoryInfo.FullName;
                    }

                    pending.Push(directoryInfo.FullName);
                }
            }
        }

        /// <summary>
        /// Validates an XNCF module name as a single safe project-name segment.
        /// </summary>
        /// <param name="moduleName">The module name.</param>
        /// <exception cref="ArgumentException">Thrown when the name is invalid.</exception>
        private static void ValidateModuleName(string moduleName)
        {
            if (string.IsNullOrWhiteSpace(moduleName)
                || moduleName is "." or ".."
                || !string.Equals(moduleName, Path.GetFileName(moduleName), StringComparison.Ordinal)
                || moduleName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
                || moduleName.Any(ch => !(char.IsLetterOrDigit(ch) || ch is '.' or '-' or '_')))
            {
                throw new ArgumentException("XNCF 项目名称无效，必须提供完整项目名称，例如 Senparc.Xncf.Sample。", nameof(moduleName));
            }
        }

        /// <summary>
        /// Rejects a target path whose existing components traverse symbolic links/reparse points.
        /// </summary>
        /// <param name="rootPath">The trusted workspace root.</param>
        /// <param name="targetPath">The target path to inspect.</param>
        /// <exception cref="UnauthorizedAccessException">Thrown when a reparse point is encountered.</exception>
        private static void EnsureNoSymbolicLink(string rootPath, string targetPath)
        {
            var root = Path.GetFullPath(rootPath);
            var target = Path.GetFullPath(targetPath);
            var relativePath = Path.GetRelativePath(root, target);
            var currentPath = root;

            foreach (var segment in relativePath.Split(
                         new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
                         StringSplitOptions.RemoveEmptyEntries))
            {
                currentPath = Path.Combine(currentPath, segment);
                if ((Directory.Exists(currentPath) || File.Exists(currentPath))
                    && File.GetAttributes(currentPath).HasFlag(FileAttributes.ReparsePoint))
                {
                    throw new UnauthorizedAccessException("不允许通过符号链接访问 XNCF 工作区外部文件。");
                }
            }
        }

        /// <summary>
        /// Returns the operating-system-appropriate path comparer.
        /// </summary>
        /// <returns>The path comparer.</returns>
        private static StringComparer GetPathComparer()
        {
            return OperatingSystem.IsWindows() || OperatingSystem.IsMacOS()
                ? StringComparer.OrdinalIgnoreCase
                : StringComparer.Ordinal;
        }

        /// <summary>
        /// Returns the operating-system-appropriate path comparison mode.
        /// </summary>
        /// <returns>The path comparison mode.</returns>
        private static StringComparison GetPathComparison()
        {
            return OperatingSystem.IsWindows() || OperatingSystem.IsMacOS()
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;
        }
    }

    internal sealed record XncfWorkspaceReadResult(
        string FullFilePath,
        string Content,
        string Sha256);

    internal sealed record XncfWorkspaceWriteResult(
        string FullFilePath,
        bool IsNewFile,
        string PreviousSha256,
        string Sha256);
}

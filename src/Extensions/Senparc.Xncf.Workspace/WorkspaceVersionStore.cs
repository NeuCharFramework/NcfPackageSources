/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WorkspaceVersionStore.cs
    File description: bounded workspace file history storage

    Created by: Senparc - 20261202

    Modified by: Senparc - 20261203
    Change description: v1.0.1-preview.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.1-preview.2 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Senparc.Xncf.Workspace.Abstractions;

namespace Senparc.Xncf.Workspace;

/// <summary>
/// Stores bounded, owner-scoped file snapshots outside the live Workspace tree.
/// One file keeps at most the configured number of historical versions.
/// </summary>
public sealed class WorkspaceVersionStore
{
    private readonly WorkspaceOptions _options;
    private readonly string _rootPath;
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new(StringComparer.Ordinal);
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    public WorkspaceVersionStore(
        IOptions<WorkspaceOptions> options,
        IHostEnvironment environment)
    {
        _options = options.Value;
        _rootPath = Path.GetFullPath(Path.IsPathRooted(_options.VersionRootPath)
            ? _options.VersionRootPath
            : Path.Combine(environment.ContentRootPath, _options.VersionRootPath));
        Directory.CreateDirectory(_rootPath);
    }

    public async Task<WorkspaceVersionInfo?> SaveAsync(
        string workspaceId,
        string relativePath,
        byte[] content,
        string changeType,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (content.LongLength > Math.Max(1, _options.MaxVersionFileBytes))
        {
            return null;
        }

        var key = GetKey(workspaceId, relativePath);
        var gate = _locks.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var directory = Path.Combine(_rootPath, key);
            Directory.CreateDirectory(directory);
            var existing = await ReadInfosAsync(directory, relativePath, cancellationToken).ConfigureAwait(false);
            var hash = Convert.ToHexString(SHA256.HashData(content));
            var duplicate = existing.FirstOrDefault(item =>
                string.Equals(item.ContentHash, hash, StringComparison.OrdinalIgnoreCase));
            if (duplicate != null)
            {
                return duplicate;
            }

            var versionNumber = existing.Count == 0 ? 1 : existing.Max(item => item.VersionNumber) + 1;
            var versionId = $"{DateTimeOffset.UtcNow:yyyyMMddHHmmssfff}-{Guid.NewGuid():N}";
            var info = new WorkspaceVersionInfo(
                versionId,
                relativePath,
                versionNumber,
                DateTimeOffset.UtcNow,
                content.LongLength,
                $"\"{hash}\"",
                hash,
                changeType,
                contentType ?? "application/octet-stream",
                IsDeleted: string.Equals(changeType, "deleted", StringComparison.OrdinalIgnoreCase));

            await File.WriteAllBytesAsync(
                Path.Combine(directory, versionId + ".bin"),
                content,
                cancellationToken).ConfigureAwait(false);
            await File.WriteAllTextAsync(
                Path.Combine(directory, versionId + ".json"),
                JsonSerializer.Serialize(info, _jsonOptions),
                cancellationToken).ConfigureAwait(false);

            var keep = Math.Clamp(_options.MaxFileVersions, 1, 100);
            foreach (var old in existing
                         .Append(info)
                         .OrderByDescending(item => item.CreatedAt)
                         .Skip(keep))
            {
                File.Delete(Path.Combine(directory, old.VersionId + ".bin"));
                File.Delete(Path.Combine(directory, old.VersionId + ".json"));
            }

            return info;
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<IReadOnlyList<WorkspaceVersionInfo>> ListAsync(
        string workspaceId,
        string relativePath,
        CancellationToken cancellationToken = default)
    {
        var directory = Path.Combine(_rootPath, GetKey(workspaceId, relativePath));
        return await ReadInfosAsync(directory, relativePath, cancellationToken).ConfigureAwait(false);
    }

    public async Task<WorkspaceVersionContent> ReadAsync(
        string workspaceId,
        string relativePath,
        string versionId,
        CancellationToken cancellationToken = default)
    {
        if (!IsSafeVersionId(versionId))
        {
            throw new ArgumentException("版本标识无效。", nameof(versionId));
        }

        var directory = Path.Combine(_rootPath, GetKey(workspaceId, relativePath));
        var infos = await ReadInfosAsync(directory, relativePath, cancellationToken).ConfigureAwait(false);
        var info = infos.FirstOrDefault(item => string.Equals(item.VersionId, versionId, StringComparison.Ordinal));
        if (info == null)
        {
            throw new FileNotFoundException("历史版本不存在。", versionId);
        }

        var bytes = await File.ReadAllBytesAsync(
            Path.Combine(directory, versionId + ".bin"),
            cancellationToken).ConfigureAwait(false);
        return new WorkspaceVersionContent(info, bytes);
    }

    private async Task<IReadOnlyList<WorkspaceVersionInfo>> ReadInfosAsync(
        string directory,
        string relativePath,
        CancellationToken cancellationToken)
    {
        if (!Directory.Exists(directory))
        {
            return Array.Empty<WorkspaceVersionInfo>();
        }

        var result = new List<WorkspaceVersionInfo>();
        foreach (var file in Directory.EnumerateFiles(directory, "*.json")
                     .OrderByDescending(path => path, StringComparer.Ordinal))
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var info = JsonSerializer.Deserialize<WorkspaceVersionInfo>(
                    await File.ReadAllTextAsync(file, cancellationToken).ConfigureAwait(false),
                    _jsonOptions);
                if (info != null && string.Equals(info.RelativePath, relativePath, StringComparison.Ordinal))
                {
                    result.Add(info);
                }
            }
            catch (JsonException)
            {
                // Ignore one incomplete metadata file and keep the remaining history readable.
            }
        }

        return result.OrderByDescending(item => item.CreatedAt).ToArray();
    }

    private static string GetKey(string workspaceId, string relativePath)
    {
        var input = $"{workspaceId}\n{relativePath}";
        return Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(input)));
    }

    private static bool IsSafeVersionId(string versionId) =>
        !string.IsNullOrWhiteSpace(versionId)
        && versionId.Length <= 100
        && versionId.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;
}

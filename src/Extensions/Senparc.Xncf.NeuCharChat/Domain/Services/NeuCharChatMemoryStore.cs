/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharChatMemoryStore.cs
    File description: NeuCharChatMemoryStore related definitions and implementation

    Created by: Senparc - 20261103

    Modified by: Senparc - 20261103
    Change description: v0.12.15 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.12.29 Localized administration, chat, and workflow surfaces

    Modified by: Senparc - 20261127
    Change description: v0.12.30 Added StartChatToolTask for admin-driven chat-tool runs with async task monitoring

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 enhance workspace runtime capabilities in NeuCharChat

    Modified by: Senparc - 20261203
    Change description: v1.0.1-preview.3 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.2-preview.4 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261218
    Change description: Support legacy AdminChat Memory payload migration.

    Modified by: Senparc - 20261218
    Change description: v1.2.0-preview.9 Add FunctionRender and Connector selections to Chat sessions.

    Modified by: Senparc - 20261227
    Change description: v1.2.0-preview.9 Extend Senparc.Xncf.NeuCharChat capabilities and integration behavior.

----------------------------------------------------------------*/

using System;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Senparc.Ncf.Core.Exceptions;

namespace Senparc.Xncf.NeuCharChat.Domain.Services;

public interface INeuCharChatMemoryStore
{
    Task<NeuCharChatMemoryProfile> ReadAsync(int tenantId, int userId, CancellationToken cancellationToken = default);
    Task<NeuCharChatMemoryProfile> UpdateAsync(int tenantId, int userId, string revision,
        Action<NeuCharChatMemoryProfile> update, CancellationToken cancellationToken = default);
}

// Retained only as the migration reader for installations using the original private file store.
public sealed class NeuCharChatMemoryStore : INeuCharChatMemoryStore
{
    private const string CurrentProtectionPurpose = "NCF.NeuCharChat.Memory.v1";
    private const string LegacyProtectionPurpose = "NCF.NeuChar.Memory.v1";
    private const string AdminChatProtectionPurpose = "NCF.AdminChat.Memory.v1";

    private readonly string _root;
    private readonly IDataProtectionProvider _protection;

    public NeuCharChatMemoryStore(IWebHostEnvironment environment, IDataProtectionProvider protection)
    {
        _root = Path.GetFullPath(Path.Combine(environment.ContentRootPath, "App_Data", "NeuCharChatMemory"));
        if (!string.IsNullOrEmpty(environment.WebRootPath)
            && (_root + Path.DirectorySeparatorChar).StartsWith(
                Path.GetFullPath(environment.WebRootPath).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Memory storage must be outside wwwroot.");
        _protection = protection;
    }

    /// <summary>
    /// Reads and decrypts the tenant/user memory profile, returning an empty profile
    /// when no legacy file exists.
    /// </summary>
    /// <param name="tenantId">The tenant scope.</param>
    /// <param name="userId">The administrator scope.</param>
    /// <param name="cancellationToken">Token used to cancel file access.</param>
    /// <returns>The memory profile.</returns>
    public Task<NeuCharChatMemoryProfile> ReadAsync(int tenantId, int userId, CancellationToken cancellationToken = default) =>
        AccessAsync(tenantId, userId, null, null, cancellationToken);

    /// <summary>
    /// Applies an owner-scoped memory mutation using optimistic revision checking
    /// and atomically rewrites the protected profile.
    /// </summary>
    /// <param name="tenantId">The tenant scope.</param>
    /// <param name="userId">The administrator scope.</param>
    /// <param name="revision">The revision read by the caller.</param>
    /// <param name="update">The mutation applied to the loaded profile.</param>
    /// <param name="cancellationToken">Token used to cancel locking or persistence.</param>
    /// <returns>The updated memory profile.</returns>
    /// <exception cref="NcfExceptionBase">Thrown when storage is invalid, oversized, or stale.</exception>
    public Task<NeuCharChatMemoryProfile> UpdateAsync(int tenantId, int userId, string revision,
        Action<NeuCharChatMemoryProfile> update, CancellationToken cancellationToken = default) =>
        AccessAsync(tenantId, userId, revision, update, cancellationToken);

    private async Task<NeuCharChatMemoryProfile> AccessAsync(int tenantId, int userId, string revision,
        Action<NeuCharChatMemoryProfile> update, CancellationToken cancellationToken)
    {
        if (tenantId < 0 || userId < 0) throw new ArgumentOutOfRangeException(nameof(userId));
        var directory = Path.Combine(_root, tenantId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (update == null && !Directory.Exists(directory)) return new NeuCharChatMemoryProfile();
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, userId.ToString(System.Globalization.CultureInfo.InvariantCulture) + ".protected");
        var protector = _protection.CreateProtector(CurrentProtectionPurpose, tenantId.ToString(), userId.ToString());
        await using var lease = await AcquireAsync(path + ".lock", cancellationToken);
        if (File.Exists(path) && new FileInfo(path).Length > 512 * 1024)
            throw new NcfExceptionBase("Memory storage exceeds its size limit.");
        var profile = new NeuCharChatMemoryProfile();
        if (File.Exists(path))
        {
            var protectedPayload = await File.ReadAllBytesAsync(path, cancellationToken);
            byte[] payload;
            try
            {
                payload = protector.Unprotect(protectedPayload);
            }
            catch (CryptographicException)
            {
                try
                {
                    payload = _protection
                        .CreateProtector(LegacyProtectionPurpose, tenantId.ToString(), userId.ToString())
                        .Unprotect(protectedPayload);
                }
                catch (CryptographicException)
                {
                    payload = _protection
                        .CreateProtector(AdminChatProtectionPurpose, tenantId.ToString(), userId.ToString())
                        .Unprotect(protectedPayload);
                }
            }

            profile = JsonSerializer.Deserialize<NeuCharChatMemoryProfile>(payload)
                ?? throw new NcfExceptionBase("Invalid Memory storage.");
        }
        if (update == null) return profile;
        if (revision == null || profile.Revision != revision)
            throw new NcfExceptionBase("Memory changed. Reload before saving; the newer version was preserved.");
        update(profile);
        if (profile.Sessions.Count > 2000) throw new NcfExceptionBase("Disable Memory in an older chat before enabling more sessions.");
        profile.Revision = Guid.NewGuid().ToString("N");
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            var encrypted = protector.Protect(JsonSerializer.SerializeToUtf8Bytes(profile));
            await using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                             4096, FileOptions.Asynchronous | FileOptions.WriteThrough))
            {
                await stream.WriteAsync(encrypted, cancellationToken);
                await stream.FlushAsync(cancellationToken);
            }
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporary, path, overwrite: true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
        return profile;
    }

    /// <summary>
    /// Acquires an exclusive lock file, retrying transient sharing failures with
    /// bounded cancellation-aware delays.
    /// </summary>
    /// <param name="path">The lock-file path.</param>
    /// <param name="cancellationToken">Token used to cancel retries.</param>
    /// <returns>The open exclusive lock stream.</returns>
    private static async Task<FileStream> AcquireAsync(string path, CancellationToken cancellationToken)
    {
        for (var attempt = 0; ; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try { return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
            catch (IOException) when (attempt < 40)
            {
                await Task.Delay(50, cancellationToken);
            }
        }
    }
}

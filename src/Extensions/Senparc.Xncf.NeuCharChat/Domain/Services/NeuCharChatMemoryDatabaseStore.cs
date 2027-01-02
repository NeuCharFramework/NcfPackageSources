/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: NeuCharChatMemoryDatabaseStore.cs
    File description: NeuCharChatMemoryDatabaseStore related definitions and implementation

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
    Change description: Migrate legacy AdminChat Memory payloads to the NeuCharChat protection purpose.

    Modified by: Senparc - 20261218
    Change description: v1.2.0-preview.9 Add FunctionRender and Connector selections to Chat sessions.

    Modified by: Senparc - 20261227
    Change description: v1.2.0-preview.9 Extend Senparc.Xncf.NeuCharChat capabilities and integration behavior.

----------------------------------------------------------------*/

using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Senparc.Xncf.NeuCharChat.Domain.Models.DatabaseModel;
using Senparc.Ncf.Core.Exceptions;

namespace Senparc.Xncf.NeuCharChat.Domain.Services;

public sealed class NeuCharChatMemoryDatabaseStore : INeuCharChatMemoryStore
{
    private const string CurrentProtectionPurpose = "NCF.NeuCharChat.Memory.Database.v1";
    private const string LegacyProtectionPurpose = "NCF.NeuChar.Memory.Database.v1";
    private const string AdminChatProtectionPurpose = "NCF.AdminChat.Memory.Database.v1";

    private readonly DbContext _db;
    private readonly NeuCharChatMemoryStore _legacy;
    private readonly IDataProtectionProvider _protection;

    /// <summary>
    /// Initializes the database-backed memory store and its legacy-file fallback.
    /// </summary>
    /// <param name="db">The database context containing memory state rows.</param>
    /// <param name="legacy">The legacy memory store used during migration.</param>
    /// <param name="protection">The data-protection provider for memory payloads.</param>
    public NeuCharChatMemoryDatabaseStore(DbContext db, NeuCharChatMemoryStore legacy, IDataProtectionProvider protection)
    {
        _db = db;
        _legacy = legacy;
        _protection = protection;
    }

    /// <summary>
    /// Builds a tenant- and user-scoped query for the memory row.
    /// </summary>
    /// <param name="tenantId">The tenant identifier.</param>
    /// <param name="userId">The administrator identifier.</param>
    /// <returns>The unmaterialized memory-state query.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when either identifier is negative.</exception>
    private IQueryable<NeuCharChatMemoryState> Query(int tenantId, int userId)
    {
        if (tenantId < 0 || userId < 0) throw new ArgumentOutOfRangeException(nameof(userId));
        return _db.Set<NeuCharChatMemoryState>().Where(row => row.TenantId == tenantId && row.UserId == userId);
    }

    /// <summary>
    /// Creates the versioned data protector scoped to one tenant and administrator.
    /// </summary>
    /// <param name="tenantId">The tenant identifier.</param>
    /// <param name="userId">The administrator identifier.</param>
    /// <returns>The scoped data protector.</returns>
    private IDataProtector Protector(int tenantId, int userId, string purpose = CurrentProtectionPurpose) =>
        _protection.CreateProtector(purpose, tenantId.ToString(), userId.ToString());

    /// <summary>
    /// Reads protected database memory, migrating the legacy profile when no row exists.
    /// </summary>
    /// <param name="tenantId">The tenant identifier.</param>
    /// <param name="userId">The administrator identifier.</param>
    /// <param name="cancellationToken">The database-operation cancellation token.</param>
    /// <returns>The current memory profile.</returns>
    /// <exception cref="NcfExceptionBase">Thrown when stored memory payload data is invalid.</exception>
    public async Task<NeuCharChatMemoryProfile> ReadAsync(int tenantId, int userId, CancellationToken cancellationToken = default)
    {
        var row = await Query(tenantId, userId).AsNoTracking().SingleOrDefaultAsync(cancellationToken);
        if (row != null)
        {
            var currentProtector = Protector(tenantId, userId);
            byte[] payload;
            var usedLegacyPurpose = false;
            try
            {
                payload = currentProtector.Unprotect(row.Payload);
            }
            catch (CryptographicException)
            {
                try
                {
                    payload = Protector(tenantId, userId, LegacyProtectionPurpose).Unprotect(row.Payload);
                    usedLegacyPurpose = true;
                }
                catch (CryptographicException)
                {
                    // NeuCharChat migration copies the old AdminChat payload
                    // unchanged; re-protect it under the new module purpose.
                    payload = Protector(tenantId, userId, AdminChatProtectionPurpose)
                        .Unprotect(row.Payload);
                    usedLegacyPurpose = true;
                }
            }

            var decodedProfile = JsonSerializer.Deserialize<NeuCharChatMemoryProfile>(payload)
                ?? throw new NcfExceptionBase("Invalid Memory data.");
            if (usedLegacyPurpose)
            {
                await Query(tenantId, userId)
                    .Where(item => item.Id == row.Id)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(item => item.Payload, Protect(tenantId, userId, decodedProfile)),
                        cancellationToken);
            }

            return decodedProfile;
        }
        var profile = await _legacy.ReadAsync(tenantId, userId, cancellationToken);
        if (profile.Revision.Length == 0) return profile;
        // A database row, including an empty/deleted profile, always wins over a legacy file.
        await InsertAsync(tenantId, userId, profile, cancellationToken);
        return await ReadAsync(tenantId, userId, cancellationToken);
    }

    /// <summary>
    /// Applies an optimistic-concurrency update to one memory profile and persists a new revision.
    /// </summary>
    /// <param name="tenantId">The tenant identifier.</param>
    /// <param name="userId">The administrator identifier.</param>
    /// <param name="revision">The revision read by the caller.</param>
    /// <param name="update">The mutation applied to the current profile.</param>
    /// <param name="cancellationToken">The database-operation cancellation token.</param>
    /// <returns>The updated memory profile.</returns>
    /// <exception cref="NcfExceptionBase">Thrown when the profile exceeds the payload limit.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the revision no longer matches the stored profile.</exception>
    public async Task<NeuCharChatMemoryProfile> UpdateAsync(int tenantId, int userId, string revision,
        Action<NeuCharChatMemoryProfile> update, CancellationToken cancellationToken = default)
    {
        var profile = await ReadAsync(tenantId, userId, cancellationToken);
        if (revision == null || revision != profile.Revision) throw Conflict();
        update(profile);
        if (profile.Sessions.Count + profile.SessionModes.Count > 2000)
            throw new NcfExceptionBase("Memory session limit exceeded.");
        profile.Revision = Guid.NewGuid().ToString("N");
        var payload = Protect(tenantId, userId, profile);
        var count = await Query(tenantId, userId).Where(row => row.Revision == revision)
            .ExecuteUpdateAsync(setters => setters.SetProperty(row => row.Revision, profile.Revision)
                .SetProperty(row => row.Payload, payload).SetProperty(row => row.LastUpdateTime, DateTime.Now), cancellationToken);
        if (count == 0 && (revision.Length != 0 || !await InsertAsync(tenantId, userId, profile, cancellationToken)))
            throw Conflict();
        return profile;
    }

    /// <summary>
    /// Serializes and protects a memory profile, enforcing the one-megabyte payload limit.
    /// </summary>
    /// <param name="tenantId">The tenant identifier.</param>
    /// <param name="userId">The administrator identifier.</param>
    /// <param name="profile">The profile to serialize.</param>
    /// <returns>The protected payload bytes.</returns>
    /// <exception cref="NcfExceptionBase">Thrown when the serialized profile exceeds one MiB.</exception>
    private byte[] Protect(int tenantId, int userId, NeuCharChatMemoryProfile profile)
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(profile);
        if (json.Length > 1024 * 1024) throw new NcfExceptionBase("Memory data exceeds 1 MiB.");
        return Protector(tenantId, userId).Protect(json);
    }

    /// <summary>
    /// Inserts a new protected memory row and reports whether the insert won a concurrent race.
    /// </summary>
    /// <param name="tenantId">The tenant identifier.</param>
    /// <param name="userId">The administrator identifier.</param>
    /// <param name="profile">The profile to insert.</param>
    /// <param name="ct">The database-operation cancellation token.</param>
    /// <returns><see langword="true"/> when the row is inserted; otherwise <see langword="false"/> when it already exists.</returns>
    private async Task<bool> InsertAsync(int tenantId, int userId, NeuCharChatMemoryProfile profile, CancellationToken ct)
    {
        var row = new NeuCharChatMemoryState
        {
            TenantId = tenantId, UserId = userId, Revision = profile.Revision, Payload = Protect(tenantId, userId, profile)
        };
        _db.Add(row);
        try { await _db.SaveChangesAsync(ct); return true; }
        catch (DbUpdateException)
        {
            _db.Entry(row).State = EntityState.Detached;
            if (await Query(tenantId, userId).AnyAsync(ct)) return false;
            throw;
        }
        finally { _db.Entry(row).State = EntityState.Detached; }
    }

    /// <summary>
    /// Creates the standardized optimistic-concurrency conflict exception.
    /// </summary>
    /// <returns>The conflict exception describing the required reload.</returns>
    private static NcfExceptionBase Conflict() =>
        new("Memory changed. Reload before saving; the newer version was preserved.");
}

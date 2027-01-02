/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: NeuCharChatSessionService.cs
    File description: NeuCharChatSessionService.cs implementation and project behavior.

    Created by: Senparc - 20260325

    Modified by: Senparc - 20261005
    Change description: v0.10.1 0.10.1 Enhanced Senparc.Xncf.NeuCharChat functionality and compatibility

    Modified by: Senparc - 20261021
    Change description: v0.11.1 Updated module behavior and related support.

    Modified by: Senparc - 20261103
    Change description: validationUpdated module behavior and related support.

    Modified by: Senparc - 20261103
    Change description: v0.12.15 Updated module behavior and related support.

    Modified by: Senparc - 20261106
    Change description: Updated module behavior and related support.

    Modified by: Senparc - 20261106
    Change description: Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.12.29 Localized administration, chat, and workflow surfaces

    Modified by: Senparc - 20261127
    Change description: v0.12.30 Added StartChatToolTask for admin-driven chat-tool runs with async task monitoring

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 enhance workspace runtime capabilities in NeuCharChat

    Modified by: Senparc - 20261203
    Change description: v1.0.1-preview.3 persist Workspace capability changes for existing chats

    Modified by: Senparc - 20261204
    Change description: v1.0.2-preview.4 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261218
    Change description: Update owner-scoped Chat Connector selections.

    Modified by: Senparc - 20261218
    Change description: v1.2.0-preview.9 Add FunctionRender and Connector selections to Chat sessions.

    Modified by: Senparc - 20261227
    Change description: v1.2.0-preview.9 Extend Senparc.Xncf.NeuCharChat capabilities and integration behavior.

----------------------------------------------------------------*/

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Senparc.Xncf.NeuCharChat.ACL;
using Senparc.Xncf.NeuCharChat.Domain.Models.DatabaseModel;
using Senparc.Ncf.Service;
using Senparc.Xncf.Workspace.Abstractions;
using Senparc.Ncf.Core.Exceptions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.NeuCharChat.Domain.Services
{
    /// <summary>
    /// Represents the Neu Char Chat Session Service.
    /// </summary>
    public class NeuCharChatSessionService : BaseClientService<NeuCharChatSession>
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<NeuCharChatSessionService> _logger;

        /// <summary>
        /// constructor
        /// </summary>
        public NeuCharChatSessionService(
            INeuCharChatSessionRepository repository,
            IServiceProvider serviceProvider,
            ILogger<NeuCharChatSessionService> logger)
            : base(repository, serviceProvider)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        /// <summary>
        /// Compatibility constructor for direct callers that do not use dependency injection.
        /// </summary>
        public NeuCharChatSessionService(
            INeuCharChatSessionRepository repository,
            IServiceProvider serviceProvider)
            : this(
                repository,
                serviceProvider,
                serviceProvider.GetService<ILogger<NeuCharChatSessionService>>()
                    ?? NullLogger<NeuCharChatSessionService>.Instance)
        {
        }

        /// <summary>
        /// Stores the get user active sessions.
        /// </summary>
        /// <param name="userId">userID</param>

        /// Stores the get user active sessions.
        public async Task<(List<NeuCharChatSession> sessions, int totalCount)> GetUserActiveSessionsAsync(int userId, int pageIndex = 1, int pageSize = 20)
        {
            var result = await base.GetObjectListAsync(
                pageIndex, 
                pageSize, 
                s => s.UserId == userId && s.Status == ChatSessionStatus.Active, 
                s => s.LastMessageTime, 
                Ncf.Core.Enums.OrderingType.Descending);

            return (result.ToList(), result.TotalCount);
        }

        /// <summary>
        /// Stores the get user archived sessions.
        /// </summary>
        public async Task<(List<NeuCharChatSession> sessions, int totalCount)> GetUserArchivedSessionsAsync(int userId, int pageIndex = 1, int pageSize = 20)
        {
            var result = await base.GetObjectListAsync(
                pageIndex,
                pageSize,
                s => s.UserId == userId && s.Status == ChatSessionStatus.Archived,
                s => s.LastMessageTime,
                Ncf.Core.Enums.OrderingType.Descending);

            return (result.ToList(), result.TotalCount);
        }

        /// <summary>
        /// Stores the get session by id.
        /// </summary>
        public async Task<NeuCharChatSession> GetSessionByIdAsync(int sessionId, int userId)
        {
            var session = await base.GetObjectAsync(s => s.Id == sessionId && s.UserId == userId);
            return session;
        }

        /// <summary>
        /// Moves one active session before or after another active session owned by
        /// the same user, tenant, and workspace, then rewrites the complete sibling
        /// ordering in one persistence operation.
        /// </summary>
        /// <param name="userId">The administrator who owns both sessions.</param>
        /// <param name="sessionId">The session being moved.</param>
        /// <param name="targetSessionId">The existing session used as the insertion anchor.</param>
        /// <param name="insertAfter">Whether the moved session is inserted after the anchor.</param>
        /// <returns>The reordered active sessions in their new order.</returns>
        /// <exception cref="NcfExceptionBase">
        /// Thrown when identifiers are invalid or the sessions are not reorderable
        /// within the same user, tenant, and workspace boundary.
        /// </exception>
        public async Task<List<NeuCharChatSession>> ReorderSessionAsync(
            int userId, int sessionId, int targetSessionId, bool insertAfter)
        {
            if (userId <= 0 || sessionId <= 0 || targetSessionId <= 0 || sessionId == targetSessionId)
                throw new NcfExceptionBase("Invalid session order request.");

            var source = await GetSessionByIdAsync(sessionId, userId);
            var target = await GetSessionByIdAsync(targetSessionId, userId);
            if (source == null || target == null || source.Status != ChatSessionStatus.Active
                || target.Status != ChatSessionStatus.Active
                || source.TenantId != target.TenantId
                || (source.WorkspaceId ?? "") != (target.WorkspaceId ?? ""))
                throw new NcfExceptionBase("Only your active sessions in the same Workspace can be reordered.");

            var db = BaseData.BaseDB.BaseDataContext;
            var sessions = await db.Set<NeuCharChatSession>()
                .Where(s => s.TenantId == source.TenantId && s.UserId == userId && !s.Flag
                    && s.Status == ChatSessionStatus.Active && s.WorkspaceId == source.WorkspaceId)
                .OrderBy(s => s.SortOrder ?? int.MaxValue)
                .ThenByDescending(s => s.LastMessageTime)
                .ThenByDescending(s => s.Id)
                .ToListAsync();
            var moved = sessions.Single(s => s.Id == sessionId);
            sessions.Remove(moved);
            sessions.Insert(sessions.FindIndex(s => s.Id == targetSessionId) + (insertAfter ? 1 : 0), moved);
            for (var index = 0; index < sessions.Count; index++)
            {
                sessions[index].SetSortOrder(index);
                // Concurrent reorder requests must replace the whole order, not merge changed ranks.
                db.Entry(sessions[index]).Property(s => s.SortOrder).IsModified = true;
            }
            await db.SaveChangesAsync();
            return sessions;
        }

        /// <summary>
        /// Stores the create session.
        /// </summary>
        /// <summary>
        /// Creates and persists a new administrator chat session with optional
        /// workspace association and workspace capability flags.
        /// </summary>
        /// <param name="title">The initial session title.</param>
        /// <param name="userId">The owning administrator identifier.</param>
        /// <param name="workspaceId">Optional workspace identifier.</param>
        /// <param name="workspaceWriteEnabled">Whether workspace writes are enabled.</param>
        /// <param name="workspaceCliEnabled">Whether workspace CLI operations are enabled.</param>
        /// <returns>The persisted session entity.</returns>
        public async Task<NeuCharChatSession> CreateSessionAsync(
            string title,
            int userId,
            string workspaceId = null,
            bool workspaceWriteEnabled = false,
            bool workspaceCliEnabled = false)
        {
            var session = new NeuCharChatSession(
                title,
                userId,
                workspaceId,
                workspaceWriteEnabled,
                workspaceCliEnabled);
            await base.SaveObjectAsync(session);
            return session;
        }

        /// <summary>
        /// Stores the update session title.
        /// </summary>
        /// <summary>
        /// Updates the title of an owner-scoped session.
        /// </summary>
        /// <param name="sessionId">The session identifier.</param>
        /// <param name="userId">The owning administrator identifier.</param>
        /// <param name="newTitle">The replacement title.</param>
        /// <returns><see langword="true"/> when the session was found and saved.</returns>
        public async Task<bool> UpdateSessionTitleAsync(int sessionId, int userId, string newTitle)
        {
            var session = await GetSessionByIdAsync(sessionId, userId);
            if (session == null) return false;

            session.UpdateTitle(newTitle);
            await base.SaveObjectAsync(session);
            return true;
        }

        /// <summary>
        /// Updates the Workspace capability flags for an owner-scoped session.
        /// </summary>
        /// <param name="sessionId">The session identifier.</param>
        /// <param name="userId">The owning administrator identifier.</param>
        /// <param name="workspaceWriteEnabled">Whether AI file writes are allowed.</param>
        /// <param name="workspaceCliEnabled">Whether AI Python execution is allowed.</param>
        /// <returns>The updated session, or <see langword="null"/> when inaccessible.</returns>
        public async Task<NeuCharChatSession> UpdateWorkspaceCapabilitiesAsync(
            int sessionId,
            int userId,
            bool workspaceWriteEnabled,
            bool workspaceCliEnabled)
        {
            var session = await GetSessionByIdAsync(sessionId, userId);
            if (session == null)
            {
                return null;
            }

            session.UpdateWorkspaceCapabilities(workspaceWriteEnabled, workspaceCliEnabled);
            await base.SaveObjectAsync(session);
            return session;
        }

        /// <summary>
        /// Updates the Connector instance restriction for an owner-scoped session.
        /// </summary>
        /// <param name="sessionId">The session identifier.</param>
        /// <param name="userId">The owning administrator identifier.</param>
        /// <param name="instanceIds">Enabled Connector IDs, or null for no restriction.</param>
        /// <returns>The updated session, or null when inaccessible.</returns>
        public async Task<NeuCharChatSession> UpdateConnectorInstanceIdsAsync(
            int sessionId,
            int userId,
            IEnumerable<string> instanceIds)
        {
            var session = await GetSessionByIdAsync(sessionId, userId);
            if (session == null)
            {
                return null;
            }

            session.SetConnectorInstanceIds(instanceIds);
            await base.SaveObjectAsync(session);
            return session;
        }

        /// <summary>
        /// Stores the update last message time.
        /// </summary>
        /// <summary>
        /// Updates the last-message timestamp for an existing session.
        /// Missing sessions are ignored.
        /// </summary>
        /// <param name="sessionId">The session identifier.</param>
        /// <returns>A task that completes after the update is persisted.</returns>
        public async Task UpdateLastMessageTimeAsync(int sessionId)
        {
            var session = await base.GetObjectAsync(s => s.Id == sessionId);
            if (session != null)
            {
                session.UpdateLastMessageTime();
                await base.SaveObjectAsync(session);
            }
        }

        /// <summary>
        /// Stores the archive session.
        /// </summary>
        /// <summary>
        /// Archives an owner-scoped session unless it is missing or already deleted.
        /// Re-archiving an already archived session is idempotent.
        /// </summary>
        /// <param name="sessionId">The session identifier.</param>
        /// <param name="userId">The owning administrator identifier.</param>
        /// <returns><see langword="true"/> when the requested state is achieved.</returns>
        public async Task<bool> ArchiveSessionAsync(int sessionId, int userId)
        {
            var session = await GetSessionByIdAsync(sessionId, userId);
            if (session == null || session.Status == ChatSessionStatus.Deleted) return false;
            if (session.Status == ChatSessionStatus.Archived) return true;

            session.Archive();
            await base.SaveObjectAsync(session);
            return true;
        }

        /// <summary>
        /// Stores the set session unread.
        /// </summary>
        /// <summary>
        /// Sets the unread marker for an owner-scoped session.
        /// </summary>
        /// <param name="sessionId">The session identifier.</param>
        /// <param name="userId">The owning administrator identifier.</param>
        /// <param name="unread">The desired unread state.</param>
        /// <returns><see langword="true"/> when the state is applied or already matches.</returns>
        public async Task<bool> SetSessionUnreadAsync(int sessionId, int userId, bool unread)
        {
            var session = await GetSessionByIdAsync(sessionId, userId);
            if (session == null || session.Status == ChatSessionStatus.Deleted) return false;
            if (session.HasUnread == unread) return true;

            session.SetUnread(unread);
            await base.SaveObjectAsync(session);
            return true;
        }

        /// <summary>
        /// Stores the delete session.
        /// </summary>
        /// <summary>
        /// Marks an owner-scoped session as deleted and persists the terminal state.
        /// </summary>
        /// <param name="sessionId">The session identifier.</param>
        /// <param name="userId">The owning administrator identifier.</param>
        /// <returns><see langword="true"/> when the session was found and marked deleted.</returns>
        public async Task<bool> DeleteSessionAsync(int sessionId, int userId)
        {
            var session = await GetSessionByIdAsync(sessionId, userId);
            if (session == null) return false;

            var temporaryWorkspaceId = await GetTemporaryWorkspaceIdAsync(session).ConfigureAwait(false);
            session.Delete();
            await base.SaveObjectAsync(session);
            if (!string.IsNullOrWhiteSpace(temporaryWorkspaceId))
            {
                try
                {
                    var storage = _serviceProvider.GetService<IWorkspaceStorage>();
                    if (storage != null)
                    {
                        await storage.DeleteAsync(temporaryWorkspaceId).ConfigureAwait(false);
                    }
                }
                catch (Exception exception)
                {
                    _logger.LogError(
                        exception,
                        "NeuCharChat temporary Workspace cleanup failed after session deletion. SessionId={SessionId}, WorkspaceId={WorkspaceId}",
                        sessionId,
                        temporaryWorkspaceId);
                }
            }
            return true;
        }

        private async Task<string> GetTemporaryWorkspaceIdAsync(NeuCharChatSession session)
        {
            if (string.IsNullOrWhiteSpace(session.WorkspaceId))
            {
                return string.Empty;
            }

            var storage = _serviceProvider.GetService<IWorkspaceStorage>();
            if (storage == null)
            {
                return string.Empty;
            }

            try
            {
                var workspace = await storage.GetAsync(session.WorkspaceId).ConfigureAwait(false);
                return workspace != null
                    && workspace.OwnerId == session.UserId
                    && string.Equals(workspace.OwnerType, "NeuCharChatSession", StringComparison.Ordinal)
                    ? workspace.Id
                    : string.Empty;
            }
            catch (Exception exception)
            {
                _logger.LogWarning(
                    exception,
                    "NeuCharChat temporary Workspace lookup failed; preserving session deletion. SessionId={SessionId}, WorkspaceId={WorkspaceId}",
                    session.Id,
                    session.WorkspaceId);
                return string.Empty;
            }
        }

        /// <summary>
        /// Stores the restore session.
        /// </summary>
        /// <summary>
        /// Restores an owner-scoped archived session to the active state.
        /// Missing, deleted, or already active sessions are handled idempotently.
        /// </summary>
        /// <param name="sessionId">The session identifier.</param>
        /// <param name="userId">The owning administrator identifier.</param>
        /// <returns><see langword="true"/> when the session is active after the call.</returns>
        public async Task<bool> RestoreSessionAsync(int sessionId, int userId)
        {
            var session = await GetSessionByIdAsync(sessionId, userId);
            if (session == null || session.Status == ChatSessionStatus.Deleted) return false;
            if (session.Status == ChatSessionStatus.Active) return true;

            session.Restore();
            await base.SaveObjectAsync(session);
            return true;
        }

        /// <summary>
        /// Stores the get session count by status.
        /// </summary>
        /// <summary>
        /// Counts the sessions owned by an administrator that have the specified status.
        /// </summary>
        /// <param name="userId">The administrator identifier.</param>
        /// <param name="status">The session status to count.</param>
        /// <returns>The number of matching sessions.</returns>
        public async Task<int> GetSessionCountByStatusAsync(int userId, ChatSessionStatus status)
        {
            var sessions = await base.GetFullListAsync(s => s.UserId == userId && s.Status == status);
            return sessions.Count();
        }

        /// <summary>
        /// Stores the get user session stats.
        /// </summary>
        /// <summary>
        /// Aggregates session totals by administrator, including active, archived,
        /// deleted, and most-recent activity counts.
        /// </summary>
        /// <returns>One aggregate record per administrator represented in persistence.</returns>
        public async Task<List<NeuCharChatUserSessionStat>> GetUserSessionStatsAsync()
        {
            var db = base.BaseData.BaseDB.BaseDataContext;
            var stats = await db.Set<NeuCharChatSession>()
                .AsNoTracking()
                .GroupBy(s => s.UserId)
                .Select(g => new NeuCharChatUserSessionStat
                {
                    UserId = g.Key,
                    TotalSessionCount = g.Count(),
                    ActiveSessionCount = g.Count(s => s.Status == ChatSessionStatus.Active),
                    ArchivedSessionCount = g.Count(s => s.Status == ChatSessionStatus.Archived),
                    DeletedSessionCount = g.Count(s => s.Status == ChatSessionStatus.Deleted),
                    LastActiveTime = g.Max(s => s.LastMessageTime)
                })
                .ToListAsync();
            return stats;
        }
    }

    /// <summary>
    /// Represents the Neu Char Chat User Session Stat.
    /// </summary>
    public class NeuCharChatUserSessionStat
    {
        public int UserId { get; set; }
        public int TotalSessionCount { get; set; }
        public int ActiveSessionCount { get; set; }
        public int ArchivedSessionCount { get; set; }
        public int DeletedSessionCount { get; set; }
        public DateTime LastActiveTime { get; set; }
    }
}

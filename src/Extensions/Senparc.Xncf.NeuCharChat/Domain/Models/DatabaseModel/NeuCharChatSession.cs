/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: NeuCharChatSession.cs
    File description: Related implementation.

    Created by: Senparc - 20260325

    Modified by: Senparc - 20261021
    Change description: v0.11.1 Updated module behavior and related support.

    Modified by: Senparc - 20261103
    Change description: Updated module behavior and related support.

    Modified by: Senparc - 20261103
    Change description: v0.12.15 Updated module behavior and related support.

    Modified by: Senparc - 20261106
    Change description: Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.12.29 Localized administration, chat, and workflow surfaces

    Modified by: Senparc - 20261127
    Change description: v0.12.30 Added StartChatToolTask for admin-driven chat-tool runs with async task monitoring

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 enhance workspace runtime capabilities in NeuCharChat

    Modified by: Senparc - 20261203
    Change description: v1.0.1-preview.3 allow updating Workspace capabilities for existing chats

    Modified by: Senparc - 20261204
    Change description: v1.0.2-preview.4 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261218
    Change description: Persist selected Connector instance IDs for Chat sessions.

    Modified by: Senparc - 20261218
    Change description: v1.2.0-preview.9 Add FunctionRender and Connector selections to Chat sessions.

    Modified by: Senparc - 20261227
    Change description: v1.2.0-preview.9 Extend Senparc.Xncf.NeuCharChat capabilities and integration behavior.

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text.Json;

namespace Senparc.Xncf.NeuCharChat.Domain.Models.DatabaseModel
{
    /// <summary>
    /// Represents the Neu Char Chat Session.
    /// </summary>
    [Table(Register.DATABASE_PREFIX + nameof(NeuCharChatSession))] //a prefix is required to prevent system-wide conflicts
    [Serializable]
    public class NeuCharChatSession : EntityBase<int>
    {
        /// <summary>
        /// Gets or sets the title.
        /// </summary>
        [Required, MaxLength(150)]
        public string Title { get; private set; }

        /// <summary>
        /// Gets or sets the user id.
        /// </summary>
        [Required]
        public int UserId { get; private set; }

        /// <summary>
        /// Gets or sets the status.
        /// </summary>
        [Required]
        public ChatSessionStatus Status { get; private set; }

        /// <summary>
        /// Gets or sets the last message time.
        /// </summary>
        public DateTime LastMessageTime { get; private set; }

        [MaxLength(64)]
        public string WorkspaceId { get; private set; }

        public bool WorkspaceWriteEnabled { get; private set; }

        public bool WorkspaceCliEnabled { get; private set; }

        /// <summary>
        /// Gets the explicitly selected enabled Connector instance identifiers as JSON.
        /// A null value means no Connector-level restriction was requested.
        /// </summary>
        public string ConnectorInstanceIdsJson { get; private set; }

        public int? SortOrder { get; private set; }

        /// <summary>
        /// Gets or sets the has unread.
        /// </summary>
        public bool HasUnread { get; private set; }

        /// <summary>
        /// Sets the non-negative display order used when sorting sessions.
        /// </summary>
        /// <param name="sortOrder">The display order to store.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="sortOrder"/> is negative.</exception>
        public void SetSortOrder(int sortOrder)
        {
            if (sortOrder < 0) throw new ArgumentOutOfRangeException(nameof(sortOrder));
            SortOrder = sortOrder;
        }

        /// <summary>
        /// Initializes an empty chat session for persistence.
        /// </summary>
        private NeuCharChatSession() { }

        /// <summary>
        /// Initializes an active chat session with optional workspace capabilities.
        /// </summary>
        /// <param name="title">The session title, truncated to the entity limit when needed.</param>
        /// <param name="userId">The administrator owning the session.</param>
        /// <param name="workspaceId">The optional workspace identifier.</param>
        /// <param name="workspaceWriteEnabled">Whether workspace writes are enabled when a workspace is present.</param>
        /// <param name="workspaceCliEnabled">Whether workspace CLI access is enabled when a workspace is present.</param>
        public NeuCharChatSession(
            string title,
            int userId,
            string workspaceId = null,
            bool workspaceWriteEnabled = false,
            bool workspaceCliEnabled = false)
        {
            Title = title?.Length > 150 ? title.Substring(0, 150) : title ?? "新对话";
            UserId = userId;
            Status = ChatSessionStatus.Active;
            LastMessageTime = DateTime.Now;
            WorkspaceId = string.IsNullOrWhiteSpace(workspaceId) ? null : workspaceId.Trim();
            WorkspaceWriteEnabled = WorkspaceId != null && workspaceWriteEnabled;
            WorkspaceCliEnabled = WorkspaceId != null && workspaceCliEnabled;
        }

        /// <summary>
        /// Replaces the session title and records the update time when non-empty input is supplied.
        /// </summary>
        /// <param name="title">The replacement title.</param>
        public void UpdateTitle(string title)
        {
            if (!string.IsNullOrEmpty(title))
            {
                Title = title.Length > 150 ? title.Substring(0, 150) : title;
                base.SetUpdateTime();
            }
        }

        /// <summary>
        /// Sets the last-message timestamp to the current local time and records the update time.
        /// </summary>
        public void UpdateLastMessageTime()
        {
            LastMessageTime = DateTime.Now;
            base.SetUpdateTime();
        }

        /// <summary>
        /// Updates the Workspace capabilities for this session.
        /// </summary>
        /// <param name="workspaceWriteEnabled">Whether AI file writes are allowed.</param>
        /// <param name="workspaceCliEnabled">Whether AI Python execution is allowed.</param>
        public void UpdateWorkspaceCapabilities(
            bool workspaceWriteEnabled,
            bool workspaceCliEnabled)
        {
            if (WorkspaceId == null)
            {
                throw new InvalidOperationException("Workspace is not linked to this session.");
            }

            WorkspaceWriteEnabled = workspaceWriteEnabled;
            WorkspaceCliEnabled = workspaceCliEnabled;
            base.SetUpdateTime();
        }

        /// <summary>
        /// Replaces the Connector instances available to this Chat session.
        /// </summary>
        /// <param name="instanceIds">Connector instance IDs, or null to remove the restriction.</param>
        public void SetConnectorInstanceIds(IEnumerable<string> instanceIds)
        {
            ConnectorInstanceIdsJson = instanceIds == null
                ? null
                : JsonSerializer.Serialize(instanceIds
                    .Where(id => !string.IsNullOrWhiteSpace(id))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList());
            base.SetUpdateTime();
        }

        /// <summary>
        /// Gets the explicitly selected Connector instance IDs.
        /// </summary>
        /// <returns>The selected IDs, or null when no Connector restriction exists.</returns>
        public IReadOnlySet<string> GetConnectorInstanceIds()
        {
            if (string.IsNullOrWhiteSpace(ConnectorInstanceIdsJson))
            {
                return null;
            }

            var ids = JsonSerializer.Deserialize<List<string>>(ConnectorInstanceIdsJson)
                ?? new List<string>();
            return new HashSet<string>(ids, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Stores the set unread.
        /// </summary>
        public void SetUnread(bool unread)
        {
            if (HasUnread == unread) return;
            HasUnread = unread;
            base.SetUpdateTime();
        }

        /// <summary>
        /// Stores the archive.
        /// </summary>
        public void Archive()
        {
            Status = ChatSessionStatus.Archived;
            HasUnread = false;
            base.SetUpdateTime();
        }

        /// <summary>
        /// Stores the delete.
        /// </summary>
        public void Delete()
        {
            Status = ChatSessionStatus.Deleted;
            HasUnread = false;
            base.SetUpdateTime();
        }

        /// <summary>
        /// Stores the restore.
        /// </summary>
        public void Restore()
        {
            Status = ChatSessionStatus.Active;
            base.SetUpdateTime();
        }
    }

    /// <summary>
    /// Defines the available Chat Session Status values.
    /// </summary>
    public enum ChatSessionStatus
    {
        /// <summary>
        /// Represents the Active value.
        /// </summary>
        Active = 0,
        /// <summary>
        /// Represents the Archived value.
        /// </summary>
        Archived = 1,
        /// <summary>
        /// Represents the Deleted value.
        /// </summary>
        Deleted = 2
    }
}

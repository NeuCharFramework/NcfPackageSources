/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: NeuCharChatSessionDto.cs
    File description: NeuCharChatSessionDto.cs related implementation

    Created by: Senparc - 20260325

    Modified by: Senparc - 20260822
    Change description: v0.6.0 Updated module behavior and related support.

    Modified by: Senparc - 20260915
    Change description: v0.8.0 Updated module behavior and related support.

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
    Change description: v1.0.1-preview.3 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.2-preview.4 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261218
    Change description: Expose selected Connector instance IDs to Chat clients.

    Modified by: Senparc - 20261217
    Change description: Add module-level FunctionRender selection to new Chat sessions.

    Modified by: Senparc - 20261218
    Change description: v1.2.0-preview.9 Add FunctionRender and Connector selections to Chat sessions.

    Modified by: Senparc - 20261227
    Change description: v1.2.0-preview.9 Extend Senparc.Xncf.NeuCharChat capabilities and integration behavior.

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using Senparc.Xncf.NeuCharChat.Domain.Services;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Senparc.Xncf.NeuCharChat.Domain.Models.DatabaseModel.Dto
{
    /// <summary>
    /// Represents an administrator chat session and its client-visible message,
    /// module, and workflow collections.
    /// </summary>
    public class NeuCharChatSessionDto : DtoBase<int>
    {
        /// <summary>
        /// Gets or sets the user-visible title of the session.
        /// </summary>
        public string Title { get; set; }

        /// <summary>
        /// userID
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Gets or sets the current lifecycle status of the session.
        /// </summary>
        public ChatSessionStatus Status { get; set; }

        /// <summary>
        /// Gets or sets the timestamp of the most recent message.
        /// </summary>
        public DateTime LastMessageTime { get; set; }

        public string WorkspaceId { get; set; }

        public string WorkspaceName { get; set; }

        /// <summary>
        /// Gets or sets whether the Workspace was created automatically for this
        /// session and should be grouped with sessions without a user-selected Workspace.
        /// </summary>
        public bool IsTemporaryWorkspace { get; set; }

        public bool WorkspaceWriteEnabled { get; set; }

        public bool WorkspaceCliEnabled { get; set; }

        /// <summary>
        /// Gets or sets the explicitly selected Connector instance IDs.
        /// Null means no Connector-level restriction was requested.
        /// </summary>
        public List<string> ConnectorInstanceIds { get; set; }

        /// <summary>
        /// Gets or sets whether the configured Workspace runtime can execute
        /// Python for this session.
        /// </summary>
        public bool WorkspaceRuntimeExecutionEnabled { get; set; }

        /// <summary>
        /// Gets or sets the configured Workspace runtime provider.
        /// </summary>
        public string WorkspaceRuntimeProvider { get; set; }

        /// <summary>
        /// Gets or sets the configured Workspace runtime isolation level.
        /// </summary>
        public string WorkspaceRuntimeIsolationLevel { get; set; }

        public int? SortOrder { get; set; }

        public bool HasUnread { get; set; }

        /// <summary>
        /// Gets or sets the messages belonging to the session.
        /// </summary>
        public List<NeuCharChatMessageDto> Messages { get; set; }

        /// <summary>
        /// Gets or sets the modules attached to the session.
        /// </summary>
        public List<NeuCharChatSessionModuleDto> Modules { get; set; }

        /// <summary>
        /// Gets or sets the workflows attached to the session.
        /// </summary>
        public List<NeuCharChatSessionWorkflowDto> Workflows { get; set; }

        /// <summary>
        /// Initializes a session DTO with non-null message, module, and workflow collections.
        /// </summary>
        public NeuCharChatSessionDto()
        {
            Messages = new List<NeuCharChatMessageDto>();
            Modules = new List<NeuCharChatSessionModuleDto>();
            Workflows = new List<NeuCharChatSessionWorkflowDto>();
        }

        /// <summary>
        /// Creates a session DTO from a persisted <see cref="NeuCharChatSession"/> entity.
        /// </summary>
        /// <param name="entity">The persisted session; <see langword="null"/> returns <see langword="null"/>.</param>
        /// <returns>A populated session DTO, or <see langword="null"/> when <paramref name="entity"/> is null.</returns>
        public static NeuCharChatSessionDto CreateFromEntity(NeuCharChatSession entity)
        {
            if (entity == null) return null;

            return new NeuCharChatSessionDto
            {

                Id = entity.Id,
                AddTime = entity.AddTime,
                LastUpdateTime = entity.LastUpdateTime,
                TenantId = entity.TenantId,
                Flag = entity.Flag,


                Title = entity.Title,
                UserId = entity.UserId,
                Status = entity.Status,
                LastMessageTime = entity.LastMessageTime,
                WorkspaceId = entity.WorkspaceId,
                WorkspaceWriteEnabled = entity.WorkspaceWriteEnabled,
                WorkspaceCliEnabled = entity.WorkspaceCliEnabled,
                ConnectorInstanceIds = entity.GetConnectorInstanceIds()?.ToList(),
                SortOrder = entity.SortOrder,
                HasUnread = entity.HasUnread
            };
        }
    }

    /// <summary>
    /// Carries the values required to create an administrator chat session.
    /// </summary>
    public class CreateChatSessionInputDto
    {
        public bool UseMemory { get; set; }
        public Senparc.Xncf.NeuCharChat.Domain.Services.NeuCharChatMemoryMode? MemoryMode { get; set; }
        /// <summary>
        /// Gets or sets the first user message, when the session is created with one.
        /// </summary>
        public string InitialMessage { get; set; }

        /// <summary>
        /// Gets or sets the optional session title.
        /// </summary>
        public string Title { get; set; }

        /// <summary>
        /// Gets or sets the optional AI model identifier.
        /// </summary>
        public int AiModelId { get; set; }

        /// <summary>
        /// Gets or sets the module UIDs to attach to the new session.
        /// </summary>
        public List<string> ModuleUids { get; set; }

        /// <summary>
        /// Gets or sets the explicitly selected enabled Connector instance IDs.
        /// Null preserves the existing module-level Connector behavior.
        /// </summary>
        public List<string> ConnectorInstanceIds { get; set; }

        /// <summary>
        /// Gets or sets explicit FunctionRender keys grouped by module UID.
        /// A missing module entry keeps the default all-functions behavior.
        /// </summary>
        public Dictionary<string, List<string>> ModuleFunctionKeys { get; set; }

        /// <summary>
        /// Gets or sets the workflow identifiers to attach to the new session.
        /// </summary>
        public List<int> WorkflowIds { get; set; }

        /// <summary>
        /// Gets or sets the execution mode used by the new session.
        /// </summary>
        public NeuCharChatMode Mode { get; set; } = NeuCharChatMode.Simple;
        public int MaxOutputTokens { get; set; } = 2000;
        public NeuCharChatHarnessOptions HarnessOptions { get; set; } = new();

        public string WorkspaceId { get; set; }

        public bool WorkspaceWriteEnabled { get; set; }

        public bool WorkspaceCliEnabled { get; set; }

        /// <summary>
        /// Initializes a session input DTO with empty module and workflow collections.
        /// </summary>
        public CreateChatSessionInputDto()
        {
            ModuleUids = new List<string>();
            ModuleFunctionKeys = new Dictionary<string, List<string>>();
            WorkflowIds = new List<int>();
        }
    }
}

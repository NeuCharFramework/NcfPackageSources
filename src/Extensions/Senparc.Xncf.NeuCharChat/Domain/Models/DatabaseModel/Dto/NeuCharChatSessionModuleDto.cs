/*----------------------------------------------------------------
    Copyright (C) 2027 Senparc

    File name: NeuCharChatSessionModuleDto.cs
    File description: NeuCharChatSessionModuleDto related implementation

    Created by: Senparc - 20260325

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

    Modified by: Senparc - 20261217
    Change description: Expose selected XNCF FunctionRender keys to Chat settings.

    Modified by: Senparc - 20261218
    Change description: v1.2.0-preview.9 Add FunctionRender and Connector selections to Chat sessions.

    Modified by: Senparc - 20261227
    Change description: v1.2.0-preview.9 Extend Senparc.Xncf.NeuCharChat capabilities and integration behavior.

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Senparc.Xncf.NeuCharChat.Domain.Models.DatabaseModel.Dto
{
    /// <summary>
    /// Represents a module attached to an administrator chat session.
    /// </summary>
    public class NeuCharChatSessionModuleDto : DtoBase<int>
    {
        /// <summary>
        /// Gets or sets the chat session identifier.
        /// </summary>
        public int SessionId { get; set; }

        /// <summary>
        /// Gets or sets the registered XNCF module UID.
        /// </summary>
        public string XncfModuleUid { get; set; }

        /// <summary>
        /// Gets or sets the module's internal name.
        /// </summary>
        public string ModuleName { get; set; }

        /// <summary>
        /// Gets or sets the module version recorded when it was attached.
        /// </summary>
        public string ModuleVersion { get; set; }

        /// <summary>
        /// Gets or sets the localized display name exposed to the client.
        /// </summary>
        public string DisplayName { get; set; }

        /// <summary>
        /// menu name
        /// </summary>
        public string MenuName { get; set; }

        /// <summary>
        /// Gets or sets the localized module description.
        /// </summary>
        public string ModuleDescription { get; set; }

        /// <summary>
        /// Gets or sets the timestamp at which the module was attached.
        /// </summary>
        public DateTime AddedTime { get; set; }

        /// <summary>
        /// Gets or sets the explicitly selected FunctionRender keys.
        /// Null means all AI-callable functions are selected.
        /// </summary>
        public List<string> SelectedFunctionKeys { get; set; }

        /// <summary>
        /// Creates a session-module DTO from a persisted <see cref="NeuCharChatSessionModule"/> entity.
        /// </summary>
        /// <param name="entity">The persisted association; <see langword="null"/> returns <see langword="null"/>.</param>
        /// <returns>A populated DTO, or <see langword="null"/> when <paramref name="entity"/> is null.</returns>
        public static NeuCharChatSessionModuleDto CreateFromEntity(NeuCharChatSessionModule entity)
        {
            if (entity == null) return null;

            return new NeuCharChatSessionModuleDto
            {

                Id = entity.Id,
                AddTime = entity.AddTime,
                LastUpdateTime = entity.LastUpdateTime,
                TenantId = entity.TenantId,
                Flag = entity.Flag,


                SessionId = entity.SessionId,
                XncfModuleUid = entity.XncfModuleUid,
                ModuleName = entity.ModuleName,
                ModuleVersion = entity.ModuleVersion,
                DisplayName = entity.ModuleName,
                AddedTime = entity.AddedTime,
                SelectedFunctionKeys = entity.GetSelectedFunctionKeys()?.ToList()
            };
        }
    }
}

/*----------------------------------------------------------------
    Copyright (C) 2027 Senparc

    File name: NeuCharChatSessionModule.cs
    File description: NeuCharChatSessionModule related implementation

    Created by: Senparc - 20260325

    Modified by: Senparc - 20261119
    Change description: v0.12.29 Localized administration, chat, and workflow surfaces

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 enhance workspace runtime capabilities in NeuCharChat

    Modified by: Senparc - 20261203
    Change description: v1.0.1-preview.3 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.2-preview.4 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261217
    Change description: Allow chat sessions to persist selected XNCF FunctionRender keys.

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
    /// Represents the Neu Char Chat Session Module.
    /// </summary>
    [Table(Register.DATABASE_PREFIX + nameof(NeuCharChatSessionModule))]
    [Serializable]
    public class NeuCharChatSessionModule : EntityBase<int>
    {
        /// <summary>
        /// Gets or sets the session id.
        /// </summary>
        [Required]
        public int SessionId { get; private set; }

        /// <summary>
        /// Gets or sets the xncf module uid.
        /// </summary>
        [Required, MaxLength(200)]
        public string XncfModuleUid { get; private set; }

        /// <summary>
        /// Gets or sets the module name.
        /// </summary>
        [Required, MaxLength(200)]
        public string ModuleName { get; private set; }

        /// <summary>
        /// Gets or sets the module version.
        /// </summary>
        [MaxLength(50)]
        public string ModuleVersion { get; private set; }

        /// <summary>
        /// Gets the explicitly selected FunctionRender keys as JSON.
        /// A null value means that all AI-callable functions are enabled.
        /// </summary>
        public string SelectedFunctionKeysJson { get; private set; }

        /// <summary>
        /// Gets or sets the added time.
        /// </summary>
        [Required]
        public DateTime AddedTime { get; private set; }

        /// <summary>
        /// Gets or sets the session.
        /// </summary>
        [ForeignKey(nameof(SessionId))]
        public virtual NeuCharChatSession Session { get; private set; }

        /// <summary>
        /// Initializes an empty session-module association for persistence.
        /// </summary>
        private NeuCharChatSessionModule() { }

        /// <summary>
        /// Initializes the module association for a chat session.
        /// </summary>
        public NeuCharChatSessionModule(
            int sessionId,
            string xncfModuleUid,
            string moduleName,
            string moduleVersion,
            IEnumerable<string> selectedFunctionKeys = null)
        {
            SessionId = sessionId;
            XncfModuleUid = xncfModuleUid ?? throw new ArgumentNullException(nameof(xncfModuleUid));
            ModuleName = moduleName ?? "未知模块";
            ModuleVersion = moduleVersion;
            SetSelectedFunctionKeys(selectedFunctionKeys, updateTime: false);
            AddedTime = DateTime.Now;
        }

        /// <summary>
        /// Gets the explicitly selected FunctionRender keys, or null when all
        /// AI-callable functions should be exposed.
        /// </summary>
        public IReadOnlySet<string> GetSelectedFunctionKeys()
        {
            if (string.IsNullOrWhiteSpace(SelectedFunctionKeysJson))
            {
                return null;
            }

            var keys = JsonSerializer.Deserialize<List<string>>(SelectedFunctionKeysJson)
                ?? new List<string>();
            return new HashSet<string>(keys, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Replaces the selected FunctionRender keys for this module.
        /// Passing null restores the default all-functions behavior.
        /// </summary>
        /// <param name="selectedFunctionKeys">The explicit keys, or null for all.</param>
        /// <param name="updateTime">Whether to update the entity timestamp.</param>
        public void SetSelectedFunctionKeys(
            IEnumerable<string> selectedFunctionKeys,
            bool updateTime = true)
        {
            if (selectedFunctionKeys == null)
            {
                SelectedFunctionKeysJson = null;
            }
            else
            {
                var normalizedKeys = selectedFunctionKeys
                    .Where(key => !string.IsNullOrWhiteSpace(key))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
                SelectedFunctionKeysJson = JsonSerializer.Serialize(normalizedKeys);
            }

            if (updateTime)
            {
                base.SetUpdateTime();
            }
        }
    }
}

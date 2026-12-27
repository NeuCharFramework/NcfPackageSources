/*----------------------------------------------------------------
    Copyright (C) 2026 Senparc

    File name: NeuCharChatSessionModuleService.cs
    File description: NeuCharChatSessionModuleService related implementation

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
    Change description: Persist explicit FunctionRender selections for Chat modules.

    Modified by: Senparc - 20261218
    Change description: v1.2.0-preview.9 Add FunctionRender and Connector selections to Chat sessions.

    Modified by: Senparc - 20261227
    Change description: v1.2.0-preview.9 Extend Senparc.Xncf.NeuCharChat capabilities and integration behavior.

----------------------------------------------------------------*/

using Microsoft.EntityFrameworkCore;
using Senparc.Xncf.NeuCharChat.ACL;
using Senparc.Xncf.NeuCharChat.Domain.Models.DatabaseModel;
using Senparc.Ncf.Service;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.NeuCharChat.Domain.Services
{
    /// <summary>
    /// Provides persistence operations for the XNCF modules attached to administrator chat sessions.
    /// </summary>
    public class NeuCharChatSessionModuleService : BaseClientService<NeuCharChatSessionModule>
    {
        public NeuCharChatSessionModuleService(INeuCharChatSessionModuleRepository repository, IServiceProvider serviceProvider)
            : base(repository, serviceProvider)
        {
        }

        /// <summary>
        /// Returns the modules attached to a session in attachment order.
        /// </summary>
        /// <param name="sessionId">The chat session identifier to query.</param>
        /// <returns>A materialized list of session-module associations.</returns>
        public async Task<List<NeuCharChatSessionModule>> GetSessionModulesAsync(int sessionId)
        {
            var modules = await base.GetFullListAsync(m => m.SessionId == sessionId, "AddedTime ASC");
            return modules.ToList();
        }

        /// <summary>
        /// Adds a module association when the same module is not already attached to the session.
        /// Existing associations are returned unchanged, making the operation idempotent.
        /// </summary>
        /// <param name="sessionId">The target chat session identifier.</param>
        /// <param name="xncfModuleUid">The stable XNCF module UID.</param>
        /// <param name="moduleName">The module name stored with the association.</param>
        /// <param name="moduleVersion">The module version stored with the association.</param>
        /// <returns>The existing or newly persisted session-module association.</returns>
        public async Task<NeuCharChatSessionModule> AddModuleToSessionAsync(int sessionId, string xncfModuleUid, string moduleName, string moduleVersion)
        {
            return await AddModuleToSessionAsync(
                sessionId,
                xncfModuleUid,
                moduleName,
                moduleVersion,
                selectedFunctionKeys: null,
                applyFunctionSelection: false);
        }

        /// <summary>
        /// Adds or updates a module association and optionally applies its explicit
        /// FunctionRender selection.
        /// </summary>
        /// <param name="sessionId">The target chat session identifier.</param>
        /// <param name="xncfModuleUid">The stable XNCF module UID.</param>
        /// <param name="moduleName">The module name stored with the association.</param>
        /// <param name="moduleVersion">The module version stored with the association.</param>
        /// <param name="selectedFunctionKeys">The explicit FunctionRender keys, or null for all.</param>
        /// <param name="applyFunctionSelection">Whether null should clear a prior explicit selection.</param>
        /// <returns>The existing or newly persisted session-module association.</returns>
        public async Task<NeuCharChatSessionModule> AddModuleToSessionAsync(
            int sessionId,
            string xncfModuleUid,
            string moduleName,
            string moduleVersion,
            IEnumerable<string> selectedFunctionKeys,
            bool applyFunctionSelection)
        {
            var existing = await base.GetObjectAsync(m => 
                m.SessionId == sessionId && m.XncfModuleUid == xncfModuleUid);

            if (existing != null)
            {
                if (applyFunctionSelection)
                {
                    existing.SetSelectedFunctionKeys(selectedFunctionKeys);
                    await base.SaveObjectAsync(existing);
                }
                return existing;
            }

            var module = new NeuCharChatSessionModule(
                sessionId,
                xncfModuleUid,
                moduleName,
                moduleVersion,
                applyFunctionSelection ? selectedFunctionKeys : null);
            await base.SaveObjectAsync(module);
            return module;
        }

        /// <summary>
        /// Adds each supplied module to a session through the idempotent single-module operation.
        /// </summary>
        /// <param name="sessionId">The target chat session identifier.</param>
        /// <param name="modules">The module UID, name, and version tuples to attach.</param>
        /// <returns>The existing or newly created associations in input order.</returns>
        public async Task<List<NeuCharChatSessionModule>> AddModulesToSessionAsync(
            int sessionId, 
            List<(string uid, string name, string version)> modules)
        {
            var result = new List<NeuCharChatSessionModule>();

            foreach (var (uid, name, version) in modules)
            {
                var module = await AddModuleToSessionAsync(sessionId, uid, name, version);
                result.Add(module);
            }

            return result;
        }

        /// <summary>
        /// Adds or updates module associations with explicit FunctionRender selections.
        /// </summary>
        /// <param name="sessionId">The target chat session identifier.</param>
        /// <param name="modules">The module metadata and optional FunctionRender keys.</param>
        /// <returns>The persisted associations in input order.</returns>
        public async Task<List<NeuCharChatSessionModule>> AddModulesToSessionWithFunctionSelectionsAsync(
            int sessionId,
            List<(string uid, string name, string version, IEnumerable<string> selectedFunctionKeys)> modules)
        {
            var result = new List<NeuCharChatSessionModule>();

            foreach (var (uid, name, version, selectedFunctionKeys) in modules)
            {
                var module = await AddModuleToSessionAsync(
                    sessionId,
                    uid,
                    name,
                    version,
                    selectedFunctionKeys,
                    applyFunctionSelection: true);
                result.Add(module);
            }

            return result;
        }

        /// <summary>
        /// Removes one module association from a session when it exists.
        /// </summary>
        /// <param name="sessionId">The chat session identifier.</param>
        /// <param name="xncfModuleUid">The XNCF module UID to remove.</param>
        /// <returns><see langword="true"/> when an association was deleted; otherwise <see langword="false"/>.</returns>
        public async Task<bool> RemoveModuleFromSessionAsync(int sessionId, string xncfModuleUid)
        {
            var module = await base.GetObjectAsync(m => 
                m.SessionId == sessionId && m.XncfModuleUid == xncfModuleUid);

            if (module == null) return false;

            await base.DeleteObjectAsync(module);
            return true;
        }

        /// <summary>
        /// Deletes every module association belonging to a session.
        /// </summary>
        /// <param name="sessionId">The chat session identifier to clear.</param>
        /// <returns>The number of associations found and deleted.</returns>
        public async Task<int> ClearSessionModulesAsync(int sessionId)
        {
            var modules = await base.GetFullListAsync(m => m.SessionId == sessionId);

            foreach (var module in modules)
            {
                await base.DeleteObjectAsync(module);
            }

            return modules.Count();
        }

        /// <summary>
        /// Determines whether a specific module is attached to a session.
        /// </summary>
        /// <param name="sessionId">The chat session identifier.</param>
        /// <param name="xncfModuleUid">The XNCF module UID to find.</param>
        /// <returns><see langword="true"/> when the association exists.</returns>
        public async Task<bool> IsModuleInSessionAsync(int sessionId, string xncfModuleUid)
        {
            var module = await base.GetObjectAsync(m => m.SessionId == sessionId && m.XncfModuleUid == xncfModuleUid);
            return module != null;
        }

        /// <summary>
        /// Counts the module associations attached to a session.
        /// </summary>
        /// <param name="sessionId">The chat session identifier.</param>
        /// <returns>The number of attached module associations.</returns>
        public async Task<int> GetSessionModuleCountAsync(int sessionId)
        {
            var modules = await base.GetFullListAsync(m => m.SessionId == sessionId);
            return modules.Count();
        }

        /// <summary>
        /// Counts distinct chat sessions that use a module UID.
        /// </summary>
        /// <param name="xncfModuleUid">The XNCF module UID to count.</param>
        /// <returns>The number of distinct sessions containing the module.</returns>
        public async Task<int> GetModuleUsageCountAsync(string xncfModuleUid)
        {
            var modules = await base.GetFullListAsync(m => m.XncfModuleUid == xncfModuleUid);
            return modules.Select(m => m.SessionId).Distinct().Count();
        }
    }
}

/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharChatSessionModuleRepository.cs
    File description: Senparc.Xncf.NeuCharChat.ACL related implementation

    Created by: Senparc - 20260325

    Modified by: Senparc - 20261127
    Change description: v0.12.30 Added StartChatToolTask for admin-driven chat-tool runs with async task monitoring

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 enhance workspace runtime capabilities in NeuCharChat

    Modified by: Senparc - 20261203
    Change description: v1.0.1-preview.3 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.2-preview.4 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using Senparc.Xncf.NeuCharChat.Domain.Models.DatabaseModel;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Repository;

namespace Senparc.Xncf.NeuCharChat.ACL
{
    public interface INeuCharChatSessionModuleRepository : IClientRepositoryBase<NeuCharChatSessionModule>
    {
    }

    public class NeuCharChatSessionModuleRepository : ClientRepositoryBase<NeuCharChatSessionModule>, INeuCharChatSessionModuleRepository
    {
        /// <summary>Reserved parameterless constructor for repository infrastructure.</summary>
        private NeuCharChatSessionModuleRepository() : base(null) { }

        /// <summary>Initializes the session-module repository with the NCF database provider.</summary>
        /// <param name="ncfDbData">The database data provider used by the base repository.</param>
        public NeuCharChatSessionModuleRepository(INcfDbData ncfDbData) : base(ncfDbData)
        {
        }
    }
}

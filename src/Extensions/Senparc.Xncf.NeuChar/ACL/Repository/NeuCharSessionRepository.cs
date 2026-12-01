/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharSessionRepository.cs
    File description: Senparc.Xncf.NeuChar.ACL related implementation

    Created by: Senparc - 20260325

    Modified by: Senparc - 20261127
    Change description: v0.12.30 Added StartChatToolTask for admin-driven chat-tool runs with async task monitoring

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 enhance workspace runtime capabilities in NeuChar

----------------------------------------------------------------*/

using Senparc.Xncf.NeuChar.Domain.Models.DatabaseModel;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Repository;

namespace Senparc.Xncf.NeuChar.ACL
{
    public interface INeuCharSessionRepository : IClientRepositoryBase<NeuCharSession>
    {
    }

    public class NeuCharSessionRepository : ClientRepositoryBase<NeuCharSession>, INeuCharSessionRepository
    {
        /// <summary>Reserved parameterless constructor for repository infrastructure.</summary>
        private NeuCharSessionRepository() : base(null) { }

        /// <summary>Initializes the chat-session repository with the NCF database provider.</summary>
        /// <param name="ncfDbData">The database data provider used by the base repository.</param>
        public NeuCharSessionRepository(INcfDbData ncfDbData) : base(ncfDbData)
        {
        }
    }
}

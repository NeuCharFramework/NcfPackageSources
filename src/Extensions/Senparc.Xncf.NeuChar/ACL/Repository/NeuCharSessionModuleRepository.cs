/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharSessionModuleRepository.cs
    File description: Senparc.Xncf.NeuChar.ACL related implementation

    Created by: Senparc - 20260325

    Modified by: Senparc - 20261127
    Change description: v0.12.30 Added StartChatToolTask for admin-driven chat-tool runs with async task monitoring

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preivew.1 enhance workspace runtime capabilities in NeuChar

----------------------------------------------------------------*/

using Senparc.Xncf.NeuChar.Domain.Models.DatabaseModel;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Repository;

namespace Senparc.Xncf.NeuChar.ACL
{
    public interface INeuCharSessionModuleRepository : IClientRepositoryBase<NeuCharSessionModule>
    {
    }

    public class NeuCharSessionModuleRepository : ClientRepositoryBase<NeuCharSessionModule>, INeuCharSessionModuleRepository
    {
        /// <summary>Reserved parameterless constructor for repository infrastructure.</summary>
        private NeuCharSessionModuleRepository() : base(null) { }

        /// <summary>Initializes the session-module repository with the NCF database provider.</summary>
        /// <param name="ncfDbData">The database data provider used by the base repository.</param>
        public NeuCharSessionModuleRepository(INcfDbData ncfDbData) : base(ncfDbData)
        {
        }
    }
}

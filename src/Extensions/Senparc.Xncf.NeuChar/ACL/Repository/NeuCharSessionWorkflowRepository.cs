/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharSessionWorkflowRepository.cs
    File description: NeuCharSessionWorkflowRepository.cs related implementation

    Created by: Senparc - 20260821

    Modified by: Senparc - 20260822
    Change description: v0.6.0 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.12.29 Localized administration, chat, and workflow surfaces

    Modified by: Senparc - 20261127
    Change description: v0.12.30 Added StartChatToolTask for admin-driven chat-tool runs with async task monitoring

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preivew.1 enhance workspace runtime capabilities in NeuChar

----------------------------------------------------------------*/

using Senparc.Xncf.NeuChar.Domain.Models.DatabaseModel;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Repository;

namespace Senparc.Xncf.NeuChar.ACL;

public interface INeuCharSessionWorkflowRepository : IClientRepositoryBase<NeuCharSessionWorkflow>
{
}

public sealed class NeuCharSessionWorkflowRepository
    : ClientRepositoryBase<NeuCharSessionWorkflow>, INeuCharSessionWorkflowRepository
{
    /// <summary>Reserved parameterless constructor for repository infrastructure.</summary>
    private NeuCharSessionWorkflowRepository() : base(null!) { }

    /// <summary>Initializes the session-workflow repository with the NCF database provider.</summary>
    /// <param name="ncfDbData">The database data provider used by the base repository.</param>
    public NeuCharSessionWorkflowRepository(INcfDbData ncfDbData) : base(ncfDbData)
    {
    }
}

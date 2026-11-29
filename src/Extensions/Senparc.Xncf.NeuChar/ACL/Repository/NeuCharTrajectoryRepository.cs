/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharTrajectoryRepository.cs
    File description: Related implementation.

    Created by: Senparc - 20260915

    Modified by: Senparc - 20260915
    Change description: v0.8.0 Updated module behavior and related support.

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

public interface INeuCharTrajectoryRepository : IClientRepositoryBase<NeuCharTrajectory>
{
}

public class NeuCharTrajectoryRepository : ClientRepositoryBase<NeuCharTrajectory>, INeuCharTrajectoryRepository
{
    /// <summary>Reserved parameterless constructor for repository infrastructure.</summary>
    private NeuCharTrajectoryRepository() : base(null) { }

    /// <summary>Initializes the trajectory repository with the NCF database provider.</summary>
    /// <param name="ncfDbData">The database data provider used by the base repository.</param>
    public NeuCharTrajectoryRepository(INcfDbData ncfDbData) : base(ncfDbData)
    {
    }
}

public interface INeuCharTrajectoryEventRepository : IClientRepositoryBase<NeuCharTrajectoryEvent>
{
}

public class NeuCharTrajectoryEventRepository : ClientRepositoryBase<NeuCharTrajectoryEvent>, INeuCharTrajectoryEventRepository
{
    /// <summary>Reserved parameterless constructor for repository infrastructure.</summary>
    private NeuCharTrajectoryEventRepository() : base(null) { }

    /// <summary>Initializes the trajectory-event repository with the NCF database provider.</summary>
    /// <param name="ncfDbData">The database data provider used by the base repository.</param>
    public NeuCharTrajectoryEventRepository(INcfDbData ncfDbData) : base(ncfDbData)
    {
    }
}

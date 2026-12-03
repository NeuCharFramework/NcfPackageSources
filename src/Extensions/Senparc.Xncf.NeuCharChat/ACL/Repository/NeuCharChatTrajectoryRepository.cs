/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharChatTrajectoryRepository.cs
    File description: Related implementation.

    Created by: Senparc - 20260915

    Modified by: Senparc - 20260915
    Change description: v0.8.0 Updated module behavior and related support.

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

----------------------------------------------------------------*/
using Senparc.Xncf.NeuCharChat.Domain.Models.DatabaseModel;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Repository;

namespace Senparc.Xncf.NeuCharChat.ACL;

public interface INeuCharChatTrajectoryRepository : IClientRepositoryBase<NeuCharChatTrajectory>
{
}

public class NeuCharChatTrajectoryRepository : ClientRepositoryBase<NeuCharChatTrajectory>, INeuCharChatTrajectoryRepository
{
    /// <summary>Reserved parameterless constructor for repository infrastructure.</summary>
    private NeuCharChatTrajectoryRepository() : base(null) { }

    /// <summary>Initializes the trajectory repository with the NCF database provider.</summary>
    /// <param name="ncfDbData">The database data provider used by the base repository.</param>
    public NeuCharChatTrajectoryRepository(INcfDbData ncfDbData) : base(ncfDbData)
    {
    }
}

public interface INeuCharChatTrajectoryEventRepository : IClientRepositoryBase<NeuCharChatTrajectoryEvent>
{
}

public class NeuCharChatTrajectoryEventRepository : ClientRepositoryBase<NeuCharChatTrajectoryEvent>, INeuCharChatTrajectoryEventRepository
{
    /// <summary>Reserved parameterless constructor for repository infrastructure.</summary>
    private NeuCharChatTrajectoryEventRepository() : base(null) { }

    /// <summary>Initializes the trajectory-event repository with the NCF database provider.</summary>
    /// <param name="ncfDbData">The database data provider used by the base repository.</param>
    public NeuCharChatTrajectoryEventRepository(INcfDbData ncfDbData) : base(ncfDbData)
    {
    }
}

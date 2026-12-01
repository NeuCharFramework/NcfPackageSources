/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: LoopingChangeSetRepository.cs
    File description: Looping ChangeSet repository

    Created by: Senparc - 20261201

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Repository;
using Senparc.Xncf.SystemManager.Domain.DatabaseModel;

namespace Senparc.Xncf.SystemManager.ACL.Repository;

public interface ILoopingChangeSetRepository : IRepositoryBase<LoopingChangeSet>
{
}

public sealed class LoopingChangeSetRepository
    : RepositoryBase<LoopingChangeSet>, ILoopingChangeSetRepository
{
    public LoopingChangeSetRepository(INcfDbData ncfDbData)
        : base(ncfDbData)
    {
    }
}

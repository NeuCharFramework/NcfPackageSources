/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: LoopingChangeSetEvidenceRepository.cs
    File description: Looping ChangeSet evidence repository

    Created by: Senparc - 20261201

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Repository;
using Senparc.Xncf.SystemManager.Domain.DatabaseModel;

namespace Senparc.Xncf.SystemManager.ACL.Repository;

public interface ILoopingChangeSetEvidenceRepository
    : IRepositoryBase<LoopingChangeSetEvidence>
{
}

public sealed class LoopingChangeSetEvidenceRepository
    : RepositoryBase<LoopingChangeSetEvidence>, ILoopingChangeSetEvidenceRepository
{
    public LoopingChangeSetEvidenceRepository(INcfDbData ncfDbData)
        : base(ncfDbData)
    {
    }
}

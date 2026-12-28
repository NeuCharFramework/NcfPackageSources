/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: AdminInboxMessageRepository.cs
    File description: Personal inbox message repository

    Created by: Senparc - 20261229

----------------------------------------------------------------*/

using Senparc.Areas.Admin.Domain.Models.DatabaseModel;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Repository;

namespace Senparc.Areas.Admin.ACL.Repository;

public interface IAdminInboxMessageRepository : IClientRepositoryBase<AdminInboxMessage>
{
}

public sealed class AdminInboxMessageRepository
    : ClientRepositoryBase<AdminInboxMessage>, IAdminInboxMessageRepository
{
    public AdminInboxMessageRepository(INcfDbData ncfDbData)
        : base(ncfDbData)
    {
    }
}

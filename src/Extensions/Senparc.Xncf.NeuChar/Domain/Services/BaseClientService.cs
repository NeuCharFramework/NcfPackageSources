using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Repository;
using Senparc.Ncf.Service;
using System;

namespace Senparc.Xncf.NeuChar.Domain;

public interface IBaseClientService<T> : IClientServiceBase<T>
    where T : EntityBase
{
}

public class BaseClientService<T> : ClientServiceBase<T>, IBaseClientService<T>
    where T : EntityBase
{
    public BaseClientService(IClientRepositoryBase<T> repository, IServiceProvider serviceProvider)
        : base(repository, serviceProvider)
    {
    }
}

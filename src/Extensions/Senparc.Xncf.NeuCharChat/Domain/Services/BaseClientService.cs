/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: BaseClientService.cs
    File description: Senparc.Xncf.NeuCharChat.Domain related implementation

    Created by: Senparc - 20261128

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 enhance workspace runtime capabilities in NeuCharChat

    Modified by: Senparc - 20261203
    Change description: v1.0.1-preview.3 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.2-preview.4 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Repository;
using Senparc.Ncf.Service;
using System;

namespace Senparc.Xncf.NeuCharChat.Domain;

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

/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharUserDirectory.cs
    File description: Senparc.Xncf.NeuChar.Domain.Services related implementation

    Created by: Senparc - 20261128

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preivew.1 enhance workspace runtime capabilities in NeuChar

----------------------------------------------------------------*/

using System.Collections.Generic;

namespace Senparc.Xncf.NeuChar.Domain.Services;

public sealed record NeuCharUserProfile(int Id, string UserName, string RealName);

public interface INeuCharUserDirectory
{
    IReadOnlyList<NeuCharUserProfile> GetUsers(IReadOnlyCollection<int> userIds);
}

/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharChatUserDirectory.cs
    File description: Senparc.Xncf.NeuCharChat.Domain.Services related implementation

    Created by: Senparc - 20261128

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 enhance workspace runtime capabilities in NeuCharChat

    Modified by: Senparc - 20261203
    Change description: v1.0.1-preview.3 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.2-preview.4 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using System.Collections.Generic;

namespace Senparc.Xncf.NeuCharChat.Domain.Services;

public sealed record NeuCharChatUserProfile(int Id, string UserName, string RealName);

public interface INeuCharChatUserDirectory
{
    IReadOnlyList<NeuCharChatUserProfile> GetUsers(IReadOnlyCollection<int> userIds);
}

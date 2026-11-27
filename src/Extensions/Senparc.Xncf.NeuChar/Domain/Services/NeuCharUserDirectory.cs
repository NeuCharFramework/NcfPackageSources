using System.Collections.Generic;

namespace Senparc.Xncf.NeuChar.Domain.Services;

public sealed record NeuCharUserProfile(int Id, string UserName, string RealName);

public interface INeuCharUserDirectory
{
    IReadOnlyList<NeuCharUserProfile> GetUsers(IReadOnlyCollection<int> userIds);
}

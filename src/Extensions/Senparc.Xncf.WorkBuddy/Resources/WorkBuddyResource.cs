using Senparc.Ncf.Core.Localization;

namespace Senparc.Xncf.WorkBuddy;

public sealed class WorkBuddyResource
{
    public static string Get(string key, string? fallback = null) =>
        ResourceStringLocalizer.Get(typeof(WorkBuddyResource), key, fallback);
}

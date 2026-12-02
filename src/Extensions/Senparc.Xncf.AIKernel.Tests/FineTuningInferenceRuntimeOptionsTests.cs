using Senparc.Xncf.AIKernel.Domain.Services;

namespace Senparc.Xncf.AIKernel.Tests;

[TestClass]
public class FineTuningInferenceRuntimeOptionsTests
{
    [TestMethod]
    public void RuntimeProfile_DeniesTenantsUntilExplicitlyAllowed()
    {
        var profile = new FineTuningInferenceRuntimeProfile();

        Assert.IsFalse(profile.AllowsTenant(1));

        profile.AllowedTenantIds = [1, 7];

        Assert.IsTrue(profile.AllowsTenant(1));
        Assert.IsTrue(profile.AllowsTenant(7));
        Assert.IsFalse(profile.AllowsTenant(8));
    }

    [TestMethod]
    public void RuntimeProfile_SharedOverrideMustBeExplicit()
    {
        var profile = new FineTuningInferenceRuntimeProfile
        {
            AllowAllTenants = true
        };

        Assert.IsTrue(profile.AllowsTenant(0));
        Assert.IsTrue(profile.AllowsTenant(99));
        Assert.IsFalse(profile.AllowsTenant(-1));
    }
}

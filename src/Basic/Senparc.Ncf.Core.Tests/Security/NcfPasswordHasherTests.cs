using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Ncf.Core.Security;

namespace Senparc.Ncf.Core.Tests.Security;

[TestClass]
public class NcfPasswordHasherTests
{
    [TestMethod]
    public void HashPassword_CreatesVersionedHashAndVerifies()
    {
        const string password = "correct horse battery staple";

        var first = NcfPasswordHasher.HashPassword(password);
        var second = NcfPasswordHasher.HashPassword(password);

        StringAssert.StartsWith(first, NcfPasswordHasher.Prefix);
        Assert.AreNotEqual(first, second);
        Assert.IsTrue(NcfPasswordHasher.Verify(password, first));
        Assert.IsFalse(NcfPasswordHasher.Verify("wrong password", first));
        Assert.IsFalse(NcfPasswordHasher.NeedsRehash(first));
    }

    [TestMethod]
    public void Verify_LegacyAndMalformedValuesFailExplicitly()
    {
        Assert.IsFalse(NcfPasswordHasher.Verify("password", "legacy-md5-value"));
        Assert.IsTrue(NcfPasswordHasher.NeedsRehash("legacy-md5-value"));
    }
}

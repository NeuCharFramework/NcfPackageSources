using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Ncf.Core.Security;
using System;
using System.IO;
using System.Security.Cryptography;

namespace Senparc.Ncf.Core.Tests.Security;

[TestClass]
public class PostQuantumSecretProtectorTests
{
    [TestMethod]
    public void ProtectAndUnprotect_UsesMlKemAndAuthenticatedEncryption()
    {
        if (!MLKem.IsSupported)
        {
            Assert.Inconclusive("ML-KEM is unavailable on the current cryptographic provider.");
        }

        var directory = Path.Combine(
            Path.GetTempPath(),
            "ncf-pqc-tests-" + Guid.NewGuid().ToString("N"));

        try
        {
            var protector = new PostQuantumSecretProtector(
                new FileSystemPostQuantumKeyProvider(directory));
            const string purpose = "Senparc.Tests.Secret";
            const string secret = "top-secret";

            var protectedValue = protector.Protect(secret, purpose);

            StringAssert.StartsWith(protectedValue, PostQuantumSecretProtector.Prefix);
            Assert.AreEqual(secret, protector.Unprotect(protectedValue, purpose));
            Assert.ThrowsException<CryptographicException>(
                () => protector.Unprotect(protectedValue, "Senparc.Tests.OtherPurpose"));
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }
    }
}

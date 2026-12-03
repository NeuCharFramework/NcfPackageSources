using System.Security.Cryptography;

namespace Senparc.Ncf.Core.Security;

public interface IPostQuantumKeyProvider
{
    PostQuantumKey GetCurrentEncapsulationKey();

    MLKem GetDecapsulationKey(string keyId);
}

public sealed record PostQuantumKey(string KeyId, MLKem Key);

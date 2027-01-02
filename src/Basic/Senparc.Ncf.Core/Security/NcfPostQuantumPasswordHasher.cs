/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: NcfPostQuantumPasswordHasher.cs
    File description: Provides ncf post quantum password hasher behavior for the module.

    Created by: Senparc - 20261217

    Modified by: Senparc - 20261218
    Change description: v1.1.0-preview.3 Add post-quantum administrator password verification support.

    Modified by: Senparc - 20261227
    Change description: v1.1.0-preview.3 Extend Senparc.Ncf.Core capabilities and integration behavior.

----------------------------------------------------------------*/

using System;

namespace Senparc.Ncf.Core.Security;

/// <summary>
/// Stores Argon2id password verifiers inside an ML-KEM protected envelope.
/// </summary>
public static class NcfPostQuantumPasswordHasher
{
    public const string Prefix = "ncf:pq:v3:";
    private const string ProtectionPurpose = "Senparc.Ncf.AdminPasswordVerifier.v3";

    public static string HashPassword(string password, PostQuantumSecretProtector protector)
    {
        ArgumentNullException.ThrowIfNull(password);
        ArgumentNullException.ThrowIfNull(protector);

        var argon2Hash = NcfPasswordHasher.HashPassword(password);
        return Prefix + protector.Protect(argon2Hash, ProtectionPurpose);
    }

    public static bool IsCurrentFormat(string storedHash)
        => !string.IsNullOrEmpty(storedHash)
           && storedHash.StartsWith(Prefix, StringComparison.Ordinal);

    public static bool Verify(
        string password,
        string storedHash,
        PostQuantumSecretProtector protector)
    {
        ArgumentNullException.ThrowIfNull(password);
        ArgumentNullException.ThrowIfNull(protector);
        if (!IsCurrentFormat(storedHash))
        {
            return false;
        }

        var argon2Hash = protector.Unprotect(storedHash[Prefix.Length..], ProtectionPurpose);
        return NcfPasswordHasher.Verify(password, argon2Hash);
    }
}

using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

#pragma warning disable SYSLIB5006

namespace Senparc.Ncf.Core.Security;

/// <summary>
/// Stores versioned ML-KEM-768 key pairs in a dedicated file-system key ring.
/// Production deployments can replace this provider with an HSM-backed implementation.
/// </summary>
public sealed class FileSystemPostQuantumKeyProvider : IPostQuantumKeyProvider
{
    private const string CurrentKeyFileName = "current-key.txt";
    private const string PublicKeySuffix = ".public.der.b64";
    private const string PrivateKeySuffix = ".private.der.b64";
    private readonly string _keyDirectory;
    private readonly object _syncRoot = new();

    public FileSystemPostQuantumKeyProvider(string keyDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(keyDirectory);
        _keyDirectory = keyDirectory;
    }

    public PostQuantumKey GetCurrentEncapsulationKey()
    {
        EnsureSupported();
        lock (_syncRoot)
        {
            EnsurePrivateDirectory();
            var currentKeyFile = Path.Combine(_keyDirectory, CurrentKeyFileName);
            var keyId = File.Exists(currentKeyFile)
                ? File.ReadAllText(currentKeyFile).Trim()
                : CreateKeyPair();

            if (string.IsNullOrEmpty(keyId))
            {
                throw new CryptographicException("The post-quantum current-key marker is empty.");
            }

            return new PostQuantumKey(
                keyId,
                MLKem.ImportSubjectPublicKeyInfo(
                    Convert.FromBase64String(File.ReadAllText(GetPublicKeyPath(keyId)))));
        }
    }

    public MLKem GetDecapsulationKey(string keyId)
    {
        EnsureSupported();
        if (!IsValidKeyId(keyId))
        {
            throw new CryptographicException("The post-quantum key identifier is invalid.");
        }

        var privateKeyPath = GetPrivateKeyPath(keyId);
        if (!File.Exists(privateKeyPath))
        {
            throw new CryptographicException($"Post-quantum private key '{keyId}' is unavailable.");
        }

        return MLKem.ImportPkcs8PrivateKey(
            Convert.FromBase64String(File.ReadAllText(privateKeyPath)));
    }

    /// <summary>
    /// Generates a new current ML-KEM key while retaining all historical private keys.
    /// </summary>
    public string RotateCurrentKey()
    {
        EnsureSupported();
        lock (_syncRoot)
        {
            return CreateKeyPair();
        }
    }

    private string CreateKeyPair()
    {
        EnsurePrivateDirectory();
        using var key = MLKem.GenerateKey(MLKemAlgorithm.MLKem768);
        var publicKey = key.ExportSubjectPublicKeyInfo();
        var keyId = Convert.ToHexString(SHA256.HashData(publicKey))[..16].ToLowerInvariant();

        WritePrivateFile(GetPublicKeyPath(keyId), Convert.ToBase64String(publicKey));
        WritePrivateFile(GetPrivateKeyPath(keyId), Convert.ToBase64String(key.ExportPkcs8PrivateKey()));
        WritePrivateFile(Path.Combine(_keyDirectory, CurrentKeyFileName), keyId, replace: true);
        return keyId;
    }

    private string GetPublicKeyPath(string keyId)
        => Path.Combine(_keyDirectory, keyId + PublicKeySuffix);

    private string GetPrivateKeyPath(string keyId)
        => Path.Combine(_keyDirectory, keyId + PrivateKeySuffix);

    private static void WritePrivateFile(string path, string contents, bool replace = false)
    {
        if (File.Exists(path) && !replace)
        {
            return;
        }

        var temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        File.WriteAllText(temporaryPath, contents, new UTF8Encoding(false));
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(temporaryPath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }

        File.Move(temporaryPath, path, replace);
    }

    private static bool IsValidKeyId(string keyId)
    {
        if (keyId == null || keyId.Length != 16)
        {
            return false;
        }

        foreach (var character in keyId)
        {
            if (!char.IsAsciiHexDigitLower(character) && !char.IsAsciiDigit(character))
            {
                return false;
            }
        }

        return true;
    }

    private void EnsurePrivateDirectory()
    {
        Directory.CreateDirectory(_keyDirectory);
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(
                _keyDirectory,
                UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    private static void EnsureSupported()
    {
        if (!MLKem.IsSupported)
        {
            throw new PlatformNotSupportedException(
                "ML-KEM-768 is unavailable on this platform. Upgrade the cryptographic provider before enabling post-quantum secret protection.");
        }
    }
}

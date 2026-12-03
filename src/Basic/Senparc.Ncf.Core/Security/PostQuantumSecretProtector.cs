using System;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Senparc.Ncf.Core.Security;

/// <summary>
/// Protects short secrets with ML-KEM-768 key encapsulation and AES-256-GCM.
/// </summary>
public sealed class PostQuantumSecretProtector
{
    public const string Prefix = "pqc:v2:";

    private const string Algorithm = "ML-KEM-768+HKDF-SHA256+AES-256-GCM";
    private const int AesKeySize = 32;
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private const int SaltSize = 16;
    private readonly IPostQuantumKeyProvider _keyProvider;

    public PostQuantumSecretProtector(IPostQuantumKeyProvider keyProvider)
    {
        _keyProvider = keyProvider ?? throw new ArgumentNullException(nameof(keyProvider));
    }

    public string Protect(string plainText, string purpose)
    {
        ArgumentNullException.ThrowIfNull(plainText);
        ArgumentException.ThrowIfNullOrWhiteSpace(purpose);

        var encapsulationKey = _keyProvider.GetCurrentEncapsulationKey();
        using var publicKey = encapsulationKey.Key;
        publicKey.Encapsulate(out var kemCiphertext, out var sharedSecret);
        try
        {
            var salt = RandomNumberGenerator.GetBytes(SaltSize);
            var nonce = RandomNumberGenerator.GetBytes(NonceSize);
            var aesKey = HKDF.DeriveKey(
                HashAlgorithmName.SHA256,
                sharedSecret,
                AesKeySize,
                salt,
                Encoding.UTF8.GetBytes(purpose));
            var plaintext = Encoding.UTF8.GetBytes(plainText);
            var ciphertext = new byte[plaintext.Length];
            var tag = new byte[TagSize];
            var associatedData = GetAssociatedData(purpose, encapsulationKey.KeyId);

            try
            {
                using var aes = new AesGcm(aesKey, TagSize);
                aes.Encrypt(nonce, plaintext, ciphertext, tag, associatedData);

                var envelope = new PostQuantumEnvelope(
                    2,
                    Algorithm,
                    encapsulationKey.KeyId,
                    Convert.ToBase64String(kemCiphertext),
                    Convert.ToBase64String(salt),
                    Convert.ToBase64String(nonce),
                    Convert.ToBase64String(ciphertext),
                    Convert.ToBase64String(tag));
                var payload = JsonSerializer.SerializeToUtf8Bytes(envelope);
                return Prefix + Convert.ToBase64String(payload);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(aesKey);
                CryptographicOperations.ZeroMemory(plaintext);
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(sharedSecret);
        }
    }

    public string Unprotect(string protectedText, string purpose)
    {
        ArgumentNullException.ThrowIfNull(protectedText);
        ArgumentException.ThrowIfNullOrWhiteSpace(purpose);
        if (!protectedText.StartsWith(Prefix, StringComparison.Ordinal))
        {
            throw new CryptographicException("The protected value does not use the current post-quantum format.");
        }

        byte[] payload;
        try
        {
            payload = Convert.FromBase64String(protectedText[Prefix.Length..]);
        }
        catch (FormatException exception)
        {
            throw new CryptographicException("The post-quantum protected value has invalid encoding.", exception);
        }

        var envelope = JsonSerializer.Deserialize<PostQuantumEnvelope>(payload)
                       ?? throw new CryptographicException("The post-quantum envelope is missing.");
        if (envelope.Version != 2 || envelope.Algorithm != Algorithm)
        {
            throw new CryptographicException("The post-quantum envelope uses an unsupported algorithm.");
        }

        var kemCiphertext = DecodeRequired(envelope.KemCiphertext);
        var salt = DecodeRequired(envelope.Salt);
        var nonce = DecodeRequired(envelope.Nonce);
        var ciphertext = DecodeRequired(envelope.Ciphertext);
        var tag = DecodeRequired(envelope.Tag);
        if (salt.Length != SaltSize || nonce.Length != NonceSize || tag.Length != TagSize)
        {
            throw new CryptographicException("The post-quantum envelope has invalid field lengths.");
        }

        using var decapsulationKey = _keyProvider.GetDecapsulationKey(envelope.KeyId);
        var sharedSecret = decapsulationKey.Decapsulate(kemCiphertext);
        try
        {
            var aesKey = HKDF.DeriveKey(
                HashAlgorithmName.SHA256,
                sharedSecret,
                AesKeySize,
                salt,
                Encoding.UTF8.GetBytes(purpose));
            var plaintext = new byte[ciphertext.Length];
            try
            {
                using var aes = new AesGcm(aesKey, TagSize);
                aes.Decrypt(
                    nonce,
                    ciphertext,
                    tag,
                    plaintext,
                    GetAssociatedData(purpose, envelope.KeyId));
                return Encoding.UTF8.GetString(plaintext);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(aesKey);
                CryptographicOperations.ZeroMemory(plaintext);
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(sharedSecret);
        }
    }

    private static byte[] GetAssociatedData(string purpose, string keyId)
        => Encoding.UTF8.GetBytes($"{Algorithm}|{purpose}|{keyId}");

    private static byte[] DecodeRequired(string value)
    {
        try
        {
            return Convert.FromBase64String(value);
        }
        catch (Exception exception) when (exception is FormatException or ArgumentNullException)
        {
            throw new CryptographicException("The post-quantum envelope contains an invalid field.", exception);
        }
    }

    private sealed record PostQuantumEnvelope(
        int Version,
        string Algorithm,
        string KeyId,
        string KemCiphertext,
        string Salt,
        string Nonce,
        string Ciphertext,
        string Tag);
}

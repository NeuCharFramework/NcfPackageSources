using Konscious.Security.Cryptography;
using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Senparc.Ncf.Core.Security;

/// <summary>
/// Creates and verifies versioned NCF password hashes.
/// </summary>
public static class NcfPasswordHasher
{
    public const string Prefix = "ncf:v2:";

    private const int CurrentMemorySize = 65_536;
    private const int CurrentIterations = 3;
    private const int CurrentParallelism = 4;
    private const int SaltSize = 16;
    private const int HashSize = 32;

    public static string HashPassword(string password)
    {
        ArgumentNullException.ThrowIfNull(password);

        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Hash(
            password,
            salt,
            CurrentMemorySize,
            CurrentIterations,
            CurrentParallelism);

        return $"{Prefix}$argon2id$v=19$m={CurrentMemorySize},t={CurrentIterations},p={CurrentParallelism}$" +
               $"{Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public static bool IsCurrentFormat(string storedHash)
        => !string.IsNullOrEmpty(storedHash)
           && storedHash.StartsWith(Prefix, StringComparison.Ordinal);

    public static bool Verify(string password, string storedHash)
        => TryParse(storedHash, out var parameters)
           && CryptographicOperations.FixedTimeEquals(
               Hash(password, parameters.Salt, parameters.MemorySize, parameters.Iterations, parameters.Parallelism),
               parameters.Hash);

    public static bool NeedsRehash(string storedHash)
    {
        if (!TryParse(storedHash, out var parameters))
        {
            return true;
        }

        return parameters.MemorySize < CurrentMemorySize
               || parameters.Iterations < CurrentIterations
               || parameters.Parallelism < CurrentParallelism;
    }

    private static byte[] Hash(
        string password,
        byte[] salt,
        int memorySize,
        int iterations,
        int parallelism)
    {
        using var argon2 = new Argon2id(Encoding.UTF8.GetBytes(password))
        {
            Salt = salt,
            MemorySize = memorySize,
            Iterations = iterations,
            DegreeOfParallelism = parallelism
        };
        return argon2.GetBytes(HashSize);
    }

    private static bool TryParse(string storedHash, out Argon2Parameters parameters)
    {
        parameters = default;
        if (!IsCurrentFormat(storedHash))
        {
            return false;
        }

        var parts = storedHash[Prefix.Length..].Split('$', StringSplitOptions.None);
        if (parts.Length != 6
            || parts[0] != string.Empty
            || parts[1] != "argon2id"
            || parts[2] != "v=19"
            || !TryParseCost(parts[3], out var memorySize, out var iterations, out var parallelism)
            || !TryDecode(parts[4], 8, 64, out var salt)
            || !TryDecode(parts[5], HashSize, HashSize, out var hash))
        {
            return false;
        }

        parameters = new Argon2Parameters(memorySize, iterations, parallelism, salt, hash);
        return true;
    }

    private static bool TryParseCost(
        string value,
        out int memorySize,
        out int iterations,
        out int parallelism)
    {
        memorySize = 0;
        iterations = 0;
        parallelism = 0;

        var values = value.Split(',', StringSplitOptions.None);
        if (values.Length != 3
            || !TryParsePositive(values[0], "m=", 8_192, 1_048_576, out memorySize)
            || !TryParsePositive(values[1], "t=", 1, 10, out iterations)
            || !TryParsePositive(values[2], "p=", 1, 16, out parallelism))
        {
            return false;
        }

        return true;
    }

    private static bool TryParsePositive(
        string value,
        string prefix,
        int minimum,
        int maximum,
        out int result)
    {
        result = 0;
        return value.StartsWith(prefix, StringComparison.Ordinal)
               && int.TryParse(
                   value[prefix.Length..],
                   NumberStyles.None,
                   CultureInfo.InvariantCulture,
                   out result)
               && result >= minimum
               && result <= maximum;
    }

    private static bool TryDecode(
        string value,
        int minimumLength,
        int maximumLength,
        out byte[] result)
    {
        result = Array.Empty<byte>();
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }

        var buffer = new byte[value.Length];
        return Convert.TryFromBase64String(value, buffer, out var bytesWritten)
               && bytesWritten >= minimumLength
               && bytesWritten <= maximumLength
               && (result = buffer[..bytesWritten]) != null;
    }

    private readonly record struct Argon2Parameters(
        int MemorySize,
        int Iterations,
        int Parallelism,
        byte[] Salt,
        byte[] Hash);
}

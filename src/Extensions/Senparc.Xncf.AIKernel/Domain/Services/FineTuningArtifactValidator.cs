/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: FineTuningArtifactValidator.cs
    File description: Safe Fine-Tuning artifact archive validation

    Created by: Senparc - 20261202

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Senparc.Ncf.Core.Exceptions;

namespace Senparc.Xncf.AIKernel.Domain.Services;

/// <summary>
/// Defines bounded validation policy for one Worker-produced model artifact archive.
/// </summary>
public sealed record FineTuningArtifactValidationRequest(
    string? ExpectedBaseModelId = null,
    long MaxCompressedBytes = 512L * 1024 * 1024,
    long MaxUncompressedBytes = 2L * 1024 * 1024 * 1024,
    int MaxEntries = 10_000,
    bool RequireManifest = true);

/// <summary>
/// Reports archive integrity, provenance, and publication readiness.
/// </summary>
public sealed class FineTuningArtifactValidationResult
{
    public bool IsValid { get; init; }
    public bool IsPublishable { get; init; }
    public string ContentSha256 { get; init; } = "";
    public string? BaseModelId { get; init; }
    public string? BaseModelFingerprint { get; init; }
    public string? RuntimeKind { get; init; }
    public string ManifestJson { get; init; } = "";
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}

/// <summary>
/// Validates Worker artifacts without executing or loading any archive content.
/// </summary>
public sealed class FineTuningArtifactValidator
{
    private static readonly string[] ForbiddenExtensions =
    [
        ".bat", ".cmd", ".dll", ".dylib", ".exe", ".js", ".py", ".ps1", ".sh", ".so"
    ];

    /// <summary>
    /// Validates one seekable or non-seekable archive stream.
    /// </summary>
    /// <param name="source">The Worker artifact stream.</param>
    /// <param name="request">The bounded validation policy.</param>
    /// <returns>A validation result suitable for audit and Model Proposal gates.</returns>
    public FineTuningArtifactValidationResult Validate(
        Stream source,
        FineTuningArtifactValidationRequest request)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(request);
        if (request.MaxCompressedBytes <= 0
            || request.MaxUncompressedBytes <= 0
            || request.MaxEntries <= 0)
        {
            throw new NcfExceptionBase("Artifact validation limits are invalid.");
        }

        using var bounded = CopyBounded(source, request.MaxCompressedBytes);
        var compressedBytes = bounded.ToArray();
        var errors = new List<string>();
        var warnings = new List<string>();
        var manifest = "";
        string? baseModelId = null;
        string? baseModelFingerprint = null;
        string? runtimeKind = null;
        long uncompressedBytes = 0;
        var entries = 0;

        try
        {
            using var archive = new ZipArchive(
                new MemoryStream(compressedBytes, writable: false),
                ZipArchiveMode.Read,
                leaveOpen: false);
            ZipArchiveEntry? manifestEntry = null;

            foreach (var entry in archive.Entries)
            {
                entries++;
                if (entries > request.MaxEntries)
                {
                    errors.Add("Artifact archive exceeds the maximum entry count.");
                    break;
                }

                var normalizedPath = entry.FullName.Replace('\\', '/');
                if (IsUnsafePath(normalizedPath))
                {
                    errors.Add($"Artifact contains an unsafe path: {entry.FullName}");
                    continue;
                }
                if (IsSymbolicLink(entry))
                {
                    errors.Add($"Artifact contains a symbolic link: {entry.FullName}");
                }
                if (ForbiddenExtensions.Contains(
                        Path.GetExtension(normalizedPath),
                        StringComparer.OrdinalIgnoreCase)
                    || normalizedPath.Contains("__pycache__/", StringComparison.OrdinalIgnoreCase))
                {
                    errors.Add($"Artifact contains an executable or script entry: {entry.FullName}");
                }

                uncompressedBytes = checked(uncompressedBytes + entry.Length);
                if (uncompressedBytes > request.MaxUncompressedBytes)
                {
                    errors.Add("Artifact archive exceeds the maximum uncompressed size.");
                    break;
                }

                if (string.Equals(normalizedPath, "manifest.json", StringComparison.OrdinalIgnoreCase))
                {
                    manifestEntry = entry;
                }
            }

            if (manifestEntry == null)
            {
                if (request.RequireManifest)
                    errors.Add("Artifact manifest.json is required.");
            }
            else
            {
                using var manifestStream = manifestEntry.Open();
                using var limited = new MemoryStream();
                manifestStream.CopyTo(limited, 64 * 1024);
                if (limited.Length > 64 * 1024)
                {
                    errors.Add("Artifact manifest exceeds the maximum manifest size.");
                }
                else
                {
                    manifest = Encoding.UTF8.GetString(limited.ToArray()).TrimStart('\uFEFF');
                    using var document = JsonDocument.Parse(manifest);
                    if (document.RootElement.ValueKind != JsonValueKind.Object)
                    {
                        errors.Add("Artifact manifest must be a JSON object.");
                    }
                    else
                    {
                        baseModelId = ReadString(document.RootElement, "baseModelId")
                            ?? ReadString(document.RootElement, "modelId");
                        baseModelFingerprint = ReadString(
                            document.RootElement, "baseModelFingerprint");
                        runtimeKind = ReadString(document.RootElement, "runtimeKind")
                            ?? ReadString(document.RootElement, "artifactType");
                        if (ContainsSecretField(document.RootElement))
                            errors.Add("Artifact manifest contains a secret-looking field.");
                    }
                }
            }
        }
        catch (InvalidDataException exception)
        {
            errors.Add($"Artifact is not a valid zip archive: {exception.Message}");
        }
        catch (OverflowException)
        {
            errors.Add("Artifact size accounting overflowed the configured limit.");
        }
        catch (JsonException exception)
        {
            errors.Add($"Artifact manifest is invalid JSON: {exception.Message}");
        }

        if (!string.IsNullOrWhiteSpace(request.ExpectedBaseModelId)
            && !string.Equals(baseModelId, request.ExpectedBaseModelId, StringComparison.Ordinal))
        {
            errors.Add("Artifact base model does not match the expected base model.");
        }

        var valid = errors.Count == 0;
        var publishable = valid
            && !string.IsNullOrWhiteSpace(baseModelId)
            && !string.IsNullOrWhiteSpace(baseModelFingerprint)
            && !string.IsNullOrWhiteSpace(runtimeKind);
        if (valid && !publishable)
        {
            warnings.Add("Artifact is structurally valid but lacks publishable provenance.");
        }

        return new FineTuningArtifactValidationResult
        {
            IsValid = valid,
            IsPublishable = publishable,
            ContentSha256 = Sha256(compressedBytes),
            BaseModelId = baseModelId,
            BaseModelFingerprint = baseModelFingerprint,
            RuntimeKind = runtimeKind,
            ManifestJson = manifest,
            Errors = errors,
            Warnings = warnings
        };
    }

    private static MemoryStream CopyBounded(Stream source, long maxBytes)
    {
        var output = new MemoryStream();
        var buffer = new byte[64 * 1024];
        long total = 0;
        int read;
        while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
        {
            total = checked(total + read);
            if (total > maxBytes)
                throw new NcfExceptionBase("Artifact exceeds the maximum compressed size.");
            output.Write(buffer, 0, read);
        }
        output.Position = 0;
        return output;
    }

    private static bool IsUnsafePath(string path)
    {
        return string.IsNullOrWhiteSpace(path)
            || path.StartsWith("/", StringComparison.Ordinal)
            || path.Contains('\0')
            || path.Split('/').Any(segment => segment == "..");
    }

    private static bool IsSymbolicLink(ZipArchiveEntry entry) =>
        ((entry.ExternalAttributes >> 16) & 0xF000) == 0xA000;

    private static string? ReadString(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static bool ContainsSecretField(JsonElement element)
    {
        foreach (var property in element.EnumerateObject())
        {
            var name = property.Name;
            if (name.Contains("key", StringComparison.OrdinalIgnoreCase)
                || name.Contains("token", StringComparison.OrdinalIgnoreCase)
                || name.Contains("password", StringComparison.OrdinalIgnoreCase)
                || name.Contains("secret", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    private static string Sha256(byte[] content) =>
        Convert.ToHexString(SHA256.HashData(content)).ToLowerInvariant();
}

/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WorkspaceFineTuningEvidenceProvider.cs
    File description: Read-only Workspace evidence capture for Dataset Proposals

    Created by: Senparc - 20261202

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Senparc.Ncf.Core.Exceptions;
using Senparc.Xncf.AIKernel.Domain.Models.FineTuning;
using Senparc.Xncf.Workspace.Abstractions;

namespace Senparc.Xncf.AIKernel.Domain.Services;

/// <summary>
/// Represents a parsed JSONL behavior row before it receives an approval state.
/// </summary>
public sealed record FineTuningParsedEvidence(
    string UserContent,
    string AssistantContent,
    string? SystemContent = null);

/// <summary>
/// Parses only bounded prompt/completion or messages-shaped JSONL rows.
/// </summary>
public static class FineTuningWorkspaceEvidenceParser
{
    /// <summary>
    /// Parses one JSONL row without approving its training label.
    /// </summary>
    /// <param name="line">The single JSONL row.</param>
    /// <param name="evidence">The parsed evidence when the row is supported.</param>
    /// <returns><see langword="true"/> when a user and assistant message were found.</returns>
    public static bool TryParse(string line, out FineTuningParsedEvidence? evidence)
    {
        evidence = null;
        if (string.IsNullOrWhiteSpace(line))
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(line);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            if (root.TryGetProperty("messages", out var messages)
                && messages.ValueKind == JsonValueKind.Array)
            {
                string? system = null;
                string? user = null;
                string? assistant = null;
                foreach (var message in messages.EnumerateArray())
                {
                    if (message.ValueKind != JsonValueKind.Object
                        || !message.TryGetProperty("role", out var roleElement)
                        || !message.TryGetProperty("content", out var contentElement)
                        || roleElement.ValueKind != JsonValueKind.String
                        || contentElement.ValueKind != JsonValueKind.String)
                    {
                        continue;
                    }

                    var role = roleElement.GetString();
                    var content = contentElement.GetString();
                    if (string.IsNullOrWhiteSpace(content))
                    {
                        continue;
                    }

                    if (string.Equals(role, "system", StringComparison.OrdinalIgnoreCase))
                        system ??= content;
                    else if (string.Equals(role, "user", StringComparison.OrdinalIgnoreCase))
                        user ??= content;
                    else if (string.Equals(role, "assistant", StringComparison.OrdinalIgnoreCase))
                        assistant ??= content;
                }

                if (!string.IsNullOrWhiteSpace(user) && !string.IsNullOrWhiteSpace(assistant))
                {
                    evidence = new FineTuningParsedEvidence(user, assistant, system);
                    return true;
                }
            }

            if (TryGetString(root, "prompt", out var prompt)
                && TryGetString(root, "completion", out var completion))
            {
                evidence = new FineTuningParsedEvidence(prompt, completion);
                return true;
            }

            if (TryGetString(root, "input", out var input)
                && TryGetString(root, "output", out var output))
            {
                evidence = new FineTuningParsedEvidence(input, output);
                return true;
            }
        }
        catch (JsonException)
        {
            // Invalid rows are reported by the capture result and never become training data.
        }

        return false;
    }

    private static bool TryGetString(JsonElement root, string name, out string value)
    {
        value = "";
        if (!root.TryGetProperty(name, out var element)
            || element.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        value = element.GetString() ?? "";
        return !string.IsNullOrWhiteSpace(value);
    }
}

/// <summary>
/// Captures explicitly selected Workspace JSONL files through the policy-bound Workspace client.
/// </summary>
public sealed class WorkspaceFineTuningEvidenceProvider : IFineTuningWorkspaceEvidenceProvider
{
    private const int MaxAllowedFiles = 128;
    private const int MaxAllowedFileBytes = 16 * 1024 * 1024;
    private const long MaxAllowedTotalBytes = 256L * 1024 * 1024;
    private readonly IWorkspaceClientFactory _workspaceClientFactory;

    /// <summary>
    /// Initializes a provider over the Workspace client factory.
    /// </summary>
    /// <param name="workspaceClientFactory">Factory that enforces Workspace access context.</param>
    public WorkspaceFineTuningEvidenceProvider(IWorkspaceClientFactory workspaceClientFactory)
    {
        _workspaceClientFactory = workspaceClientFactory;
    }

    /// <inheritdoc />
    public async Task<FineTuningWorkspaceEvidenceSnapshot> CaptureAsync(
        FineTuningWorkspaceEvidenceRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateRequest(request);
        await using var client = _workspaceClientFactory.Create(request.AccessContext);
        var examples = new List<FineTuningEvidenceExample>();
        var warnings = new List<string>();
        var fileHashes = new List<string>();
        var rejectedRows = 0;
        long totalBytes = 0;

        foreach (var relativePath in request.RelativePaths)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var file = await client.ReadFileAsync(
                relativePath, request.MaxFileBytes, cancellationToken).ConfigureAwait(false);
            if (file.Metadata.IsDirectory)
            {
                warnings.Add($"Directory skipped: {relativePath}");
                continue;
            }

            var content = file.Content;
            totalBytes = checked(totalBytes + content.LongLength);
            if (totalBytes > request.MaxTotalBytes)
            {
                throw new NcfExceptionBase("The Workspace evidence capture exceeds its total byte limit.");
            }

            var fileHash = Sha256(content);
            fileHashes.Add(fileHash);
            string text;
            try
            {
                text = new UTF8Encoding(false, true).GetString(content);
            }
            catch (DecoderFallbackException)
            {
                warnings.Add($"Non-UTF8 evidence file skipped: {relativePath}");
                continue;
            }

            var lineNumber = 0;
            foreach (var line in text.Split('\n'))
            {
                lineNumber++;
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                if (!FineTuningWorkspaceEvidenceParser.TryParse(line, out var parsed))
                {
                    rejectedRows++;
                    if (warnings.Count < 100)
                        warnings.Add($"Unsupported JSONL evidence row: {relativePath}:{lineNumber}");
                    continue;
                }

                var evidenceId = Sha256(
                    $"{request.WorkspaceId}|{relativePath}|{lineNumber}|{file.Metadata.ETag}|{fileHash}")[..32];
                examples.Add(new FineTuningEvidenceExample(
                    evidenceId,
                    request.TenantId,
                    request.OwnerId,
                    request.WorkspaceId,
                    request.SourceRevision,
                    fileHash,
                    parsed!.UserContent,
                    parsed.AssistantContent,
                    FineTuningEvidenceApproval.Pending,
                    parsed.SystemContent));
            }
        }

        return new FineTuningWorkspaceEvidenceSnapshot(
            request.TenantId,
            request.OwnerId,
            request.WorkspaceId,
            request.SourceRevision,
            Sha256(string.Join("\n", fileHashes.OrderBy(item => item, StringComparer.Ordinal))),
            examples,
            rejectedRows,
            warnings);
    }

    private static void ValidateRequest(FineTuningWorkspaceEvidenceRequest request)
    {
        if (request == null || request.TenantId <= 0 || request.OwnerId <= 0)
            throw new NcfExceptionBase("Workspace evidence requires a positive tenant and owner.");
        if (string.IsNullOrWhiteSpace(request.WorkspaceId)
            || !string.Equals(request.WorkspaceId, request.AccessContext.WorkspaceId, StringComparison.Ordinal))
            throw new NcfExceptionBase("Workspace evidence context does not match the requested Workspace.");
        if (string.IsNullOrWhiteSpace(request.SourceRevision))
            throw new NcfExceptionBase("Workspace evidence requires a source revision.");
        if (request.AccessContext.Policy is null || !request.AccessContext.Policy.AllowRead)
            throw new NcfExceptionBase("Workspace read capability is required for evidence capture.");
        if (request.RelativePaths == null || request.RelativePaths.Count == 0
            || request.RelativePaths.Count > Math.Min(MaxAllowedFiles, request.MaxFiles)
            || request.MaxFileBytes <= 0
            || request.MaxFileBytes > MaxAllowedFileBytes
            || request.MaxTotalBytes <= 0
            || request.MaxTotalBytes > MaxAllowedTotalBytes)
            throw new NcfExceptionBase("Workspace evidence limits are invalid.");

        foreach (var path in request.RelativePaths)
        {
            if (string.IsNullOrWhiteSpace(path)
                || path.Length > 512
                || System.IO.Path.IsPathRooted(path)
                || path.Split('/', '\\').Any(segment => segment == ".."))
                throw new NcfExceptionBase("Workspace evidence paths must remain relative to the selected Workspace.");
        }
    }

    private static string Sha256(byte[] content) =>
        Convert.ToHexString(SHA256.HashData(content)).ToLowerInvariant();

    private static string Sha256(string content) =>
        Sha256(Encoding.UTF8.GetBytes(content));
}

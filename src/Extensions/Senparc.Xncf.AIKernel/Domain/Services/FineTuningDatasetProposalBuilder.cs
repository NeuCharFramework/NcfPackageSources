/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: FineTuningDatasetProposalBuilder.cs
    File description: Bounded and redacted Workspace evidence dataset builder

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
using System.Text.RegularExpressions;
using Senparc.Ncf.Core.Exceptions;
using Senparc.Xncf.AIKernel.Domain.Models.FineTuning;

namespace Senparc.Xncf.AIKernel.Domain.Services;

/// <summary>
/// Converts approved Workspace evidence into deterministic, bounded JSONL datasets.
/// </summary>
public sealed class FineTuningDatasetProposalBuilder
{
    private const int MaxWorkspaceIdLength = 128;
    private const int MaxRevisionLength = 256;
    private const int MaxEvidenceIdLength = 128;
    private const int MaxMessageCharacters = 100_000;
    private static readonly Regex SecretAssignment = new(
        @"(?ix)\b(api[_\s-]?key|access[_\s-]?token|secret|password|connectionstring|authorization)\b\s*[:=]\s*(?:bearer\s+)?[^\s,;]+",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex BearerToken = new(
        @"(?i)\bbearer\s+[a-z0-9._~+/=-]{12,}",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Builds a proposal from a scoped Workspace snapshot after its evidence receives approval.
    /// </summary>
    /// <param name="snapshot">The read-only Workspace evidence snapshot.</param>
    /// <param name="evaluationRatio">The deterministic evaluation split ratio.</param>
    /// <param name="maxRows">The maximum number of candidate rows.</param>
    /// <param name="maxBytes">The maximum combined JSONL size.</param>
    /// <returns>A Dataset Proposal subject to the same validation as direct evidence input.</returns>
    public FineTuningDatasetProposal Build(
        FineTuningWorkspaceEvidenceSnapshot snapshot,
        double evaluationRatio = 0.2,
        int maxRows = 10_000,
        long maxBytes = 50L * 1024 * 1024)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return Build(new FineTuningDatasetProposalRequest(
            snapshot.TenantId,
            snapshot.OwnerId,
            snapshot.WorkspaceId,
            snapshot.SourceRevision,
            snapshot.Examples,
            evaluationRatio,
            maxRows,
            maxBytes));
    }

    /// <summary>
    /// Builds a proposal from one tenant/owner/Workspace snapshot.
    /// </summary>
    /// <param name="request">The bounded evidence and dataset policy.</param>
    /// <returns>A deterministic proposal ready for explicit review.</returns>
    /// <exception cref="NcfExceptionBase">Thrown when the source snapshot or limits are invalid.</exception>
    public FineTuningDatasetProposal Build(FineTuningDatasetProposalRequest request)
    {
        ValidateRequest(request);

        var warnings = new List<string>();
        var sourceHashes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var candidates = new List<CandidateRow>();
        var excludedRows = 0;
        var containsRedactions = false;

        foreach (var example in request.Examples)
        {
            ValidateExampleScope(request, example);
            sourceHashes.Add(example.SourceHash);

            if (example.Approval is FineTuningEvidenceApproval.Pending
                or FineTuningEvidenceApproval.Rejected)
            {
                excludedRows++;
                continue;
            }

            var system = Redact(example.SystemContent ?? "", ref containsRedactions);
            var user = Redact(example.UserContent, ref containsRedactions);
            var assistant = Redact(example.AssistantContent, ref containsRedactions);
            var row = SerializeRow(system, user, assistant);
            var rowHash = Sha256(row);

            if (candidates.Any(item => item.Hash.Equals(rowHash, StringComparison.Ordinal)))
            {
                warnings.Add($"Duplicate evidence row excluded: {example.EvidenceId}");
                excludedRows++;
                continue;
            }

            candidates.Add(new CandidateRow(example.EvidenceId, rowHash, row));
        }

        if (candidates.Count == 0)
        {
            throw new NcfExceptionBase("The dataset proposal contains no approved evidence rows.");
        }

        if (containsRedactions)
        {
            warnings.Add("Sensitive-looking assignments or bearer tokens were redacted before serialization.");
        }

        var ordered = candidates
            .OrderBy(item => item.Hash, StringComparer.Ordinal)
            .ThenBy(item => item.EvidenceId, StringComparer.Ordinal)
            .ToList();
        var evaluation = new List<CandidateRow>();
        var training = new List<CandidateRow>();

        foreach (var candidate in ordered)
        {
            var bucket = Convert.ToUInt32(candidate.Hash[..8], 16) / (double)uint.MaxValue;
            if (ordered.Count > 1 && bucket < request.EvaluationRatio)
            {
                evaluation.Add(candidate);
            }
            else
            {
                training.Add(candidate);
            }
        }

        if (training.Count == 0)
        {
            training.Add(evaluation[^1]);
            evaluation.RemoveAt(evaluation.Count - 1);
        }

        var trainingJsonl = ToJsonl(training);
        var evaluationJsonl = ToJsonl(evaluation);
        var combinedBytes = Encoding.UTF8.GetByteCount(trainingJsonl)
            + Encoding.UTF8.GetByteCount(evaluationJsonl);
        if (combinedBytes > request.MaxBytes)
        {
            throw new NcfExceptionBase("The dataset proposal exceeds its configured byte limit.");
        }

        return new FineTuningDatasetProposal
        {
            ProposalId = Guid.NewGuid().ToString("D"),
            TenantId = request.TenantId,
            OwnerId = request.OwnerId,
            WorkspaceId = request.WorkspaceId,
            SourceRevision = request.SourceRevision,
            SourceSnapshotHash = Sha256(string.Join("\n", sourceHashes.OrderBy(item => item, StringComparer.Ordinal))),
            TrainingJsonl = trainingJsonl,
            EvaluationJsonl = evaluationJsonl,
            ContentSha256 = Sha256(trainingJsonl + evaluationJsonl),
            TrainingRows = training.Count,
            EvaluationRows = evaluation.Count,
            ExcludedRows = excludedRows,
            ContainsRedactions = containsRedactions,
            ReadyForApproval = true,
            Warnings = warnings
        };
    }

    private static void ValidateRequest(FineTuningDatasetProposalRequest request)
    {
        if (request == null || request.TenantId <= 0 || request.OwnerId <= 0)
        {
            throw new NcfExceptionBase("Dataset proposals require a positive tenant and owner.");
        }

        if (string.IsNullOrWhiteSpace(request.WorkspaceId) || request.WorkspaceId.Length > MaxWorkspaceIdLength)
        {
            throw new NcfExceptionBase("Dataset proposals require a bounded Workspace identifier.");
        }

        if (string.IsNullOrWhiteSpace(request.SourceRevision) || request.SourceRevision.Length > MaxRevisionLength)
        {
            throw new NcfExceptionBase("Dataset proposals require a bounded source revision.");
        }

        if (request.Examples == null || request.Examples.Count == 0 || request.Examples.Count > request.MaxRows
            || request.MaxRows <= 0 || request.MaxBytes <= 0)
        {
            throw new NcfExceptionBase("Dataset proposal row and byte limits are invalid.");
        }

        if (request.EvaluationRatio is < 0 or >= 1)
        {
            throw new NcfExceptionBase("The evaluation ratio must be at least 0 and less than 1.");
        }
    }

    private static void ValidateExampleScope(
        FineTuningDatasetProposalRequest request,
        FineTuningEvidenceExample example)
    {
        if (string.IsNullOrWhiteSpace(example.EvidenceId) || example.EvidenceId.Length > MaxEvidenceIdLength
            || example.TenantId != request.TenantId
            || example.OwnerId != request.OwnerId
            || !string.Equals(example.WorkspaceId, request.WorkspaceId, StringComparison.Ordinal)
            || !string.Equals(example.SourceRevision, request.SourceRevision, StringComparison.Ordinal)
            || string.IsNullOrWhiteSpace(example.SourceHash))
        {
            throw new NcfExceptionBase("Dataset evidence is outside the requested tenant, owner, Workspace, or revision scope.");
        }

        if (string.IsNullOrWhiteSpace(example.UserContent)
            || string.IsNullOrWhiteSpace(example.AssistantContent)
            || example.UserContent.Length > MaxMessageCharacters
            || example.AssistantContent.Length > MaxMessageCharacters
            || (example.SystemContent?.Length ?? 0) > MaxMessageCharacters)
        {
            throw new NcfExceptionBase($"Dataset evidence '{example.EvidenceId}' has an invalid message size.");
        }
    }

    private static string SerializeRow(string system, string user, string assistant)
    {
        var messages = new List<object>();
        if (!string.IsNullOrWhiteSpace(system))
        {
            messages.Add(new { role = "system", content = system });
        }
        messages.Add(new { role = "user", content = user });
        messages.Add(new { role = "assistant", content = assistant });
        return JsonSerializer.Serialize(new { messages }, JsonOptions);
    }

    private static string ToJsonl(IReadOnlyList<CandidateRow> rows) =>
        rows.Count == 0 ? string.Empty : string.Join("\n", rows.Select(item => item.Json)) + "\n";

    private static string Redact(string value, ref bool changed)
    {
        var localChanged = false;
        var result = SecretAssignment.Replace(value, match =>
        {
            localChanged = true;
            var separator = match.Value.IndexOfAny([':', '=']);
            return separator < 0 ? "[REDACTED]" : match.Value[..(separator + 1)] + " [REDACTED]";
        });
        result = BearerToken.Replace(result, _ =>
        {
            localChanged = true;
            return "Bearer [REDACTED]";
        });
        changed |= localChanged;
        return result;
    }

    private static string Sha256(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

    private sealed record CandidateRow(string EvidenceId, string Hash, string Json);
}

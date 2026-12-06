/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: TrainingDatasetCompiler.cs
    File description: Deterministic SFT, preference and trajectory dataset compiler

    Created by: Senparc - 20261206

----------------------------------------------------------------*/

#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using Senparc.Ncf.Core.Exceptions;
using Senparc.Xncf.AIKernel.Abstractions.Training;

namespace Senparc.Xncf.AIKernel.Domain.Services;

/// <summary>
/// Identifies the wire format produced for a training job.
/// </summary>
public enum TrainingDatasetFormat
{
    MessagesV1 = 0,
    PreferenceV1 = 1,
    TrajectoryV1 = 2
}

/// <summary>
/// Contains a deterministic JSONL dataset and its compilation diagnostics.
/// </summary>
public sealed record TrainingDatasetCompilation(
    TrainingObjective Objective,
    TrainingDatasetFormat Format,
    string Jsonl,
    int Rows,
    int ExcludedRows,
    IReadOnlyList<string> Warnings);

/// <summary>
/// Compiles module-neutral evidence into the dataset format required by a training objective.
/// </summary>
public sealed class TrainingDatasetCompiler
{
    private const int MaxPromptCharacters = 100_000;
    private const int MaxResponseCharacters = 100_000;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Compiles a bounded evidence snapshot. The source snapshot must already have passed
    /// tenant, owner and approval checks; this class still validates all item boundaries.
    /// </summary>
    public TrainingDatasetCompilation Compile(
        TrainingEvidenceSnapshot snapshot,
        TrainingObjective objective,
        int maxRows = 10_000,
        long maxBytes = 50L * 1024 * 1024)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (maxRows <= 0 || maxBytes <= 0)
            throw new NcfExceptionBase("Training dataset limits must be positive.");

        var warnings = new List<string>(snapshot.Warnings);
        var lines = objective switch
        {
            TrainingObjective.SupervisedFineTuning => CompileSft(snapshot, warnings, maxRows),
            TrainingObjective.PreferenceOptimization => CompilePreference(snapshot, warnings, maxRows),
            TrainingObjective.ReinforcementLearning => CompileTrajectory(snapshot, warnings, maxRows),
            _ => throw new NcfExceptionBase("Unsupported training objective.")
        };

        var jsonl = string.Join("\n", lines);
        if (lines.Count > 0)
            jsonl += "\n";
        if (Encoding.UTF8.GetByteCount(jsonl) > maxBytes)
            throw new NcfExceptionBase("The compiled training dataset exceeds its configured byte limit.");

        return new TrainingDatasetCompilation(
            objective,
            objective switch
            {
                TrainingObjective.SupervisedFineTuning => TrainingDatasetFormat.MessagesV1,
                TrainingObjective.PreferenceOptimization => TrainingDatasetFormat.PreferenceV1,
                TrainingObjective.ReinforcementLearning => TrainingDatasetFormat.TrajectoryV1,
                _ => throw new NcfExceptionBase("Unsupported training objective.")
            },
            jsonl,
            lines.Count,
            snapshot.Items.Count - lines.Count,
            warnings);
    }

    private static List<string> CompileSft(
        TrainingEvidenceSnapshot snapshot,
        List<string> warnings,
        int maxRows)
    {
        var lines = new List<string>();
        foreach (var item in snapshot.Items)
        {
            ValidateScope(snapshot.Scope, item);
            if (lines.Count >= maxRows)
            {
                warnings.Add("The maximum compiled row limit was reached.");
                break;
            }

            var feedback = snapshot.Feedback
                .Where(label => label.EvidenceId == item.EvidenceId)
                .ToList();
            if (!HasPositiveFeedback(feedback))
            {
                warnings.Add($"Evidence excluded without positive feedback: {item.EvidenceId}");
                continue;
            }

            if (string.IsNullOrWhiteSpace(item.Prompt) || string.IsNullOrWhiteSpace(item.Response))
            {
                warnings.Add($"Evidence excluded because prompt or response is empty: {item.EvidenceId}");
                continue;
            }

            var messages = new List<object>();
            if (!string.IsNullOrWhiteSpace(item.SystemPrompt))
                messages.Add(new { role = "system", content = item.SystemPrompt });
            messages.Add(new { role = "user", content = item.Prompt });
            messages.Add(new { role = "assistant", content = item.Response });
            lines.Add(JsonSerializer.Serialize(new { messages }, JsonOptions));
        }
        return lines;
    }

    private static List<string> CompilePreference(
        TrainingEvidenceSnapshot snapshot,
        List<string> warnings,
        int maxRows)
    {
        var lines = new List<string>();
        foreach (var item in snapshot.Items)
        {
            ValidateScope(snapshot.Scope, item);
            if (lines.Count >= maxRows)
            {
                warnings.Add("The maximum compiled row limit was reached.");
                break;
            }

            var candidates = item.Candidates ?? Array.Empty<TrainingCandidate>();
            if (candidates.Count < 2 || string.IsNullOrWhiteSpace(item.Prompt))
            {
                warnings.Add($"Preference evidence requires a prompt and two candidates: {item.EvidenceId}");
                continue;
            }

            var labels = snapshot.Feedback
                .Where(label => label.EvidenceId == item.EvidenceId)
                .ToList();
            var preferredId = labels
                .Select(label => label.PreferredCandidateId)
                .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));

            if (preferredId == null)
            {
                var scored = labels
                    .Where(label => label.CandidateId != null && label.Score.HasValue)
                    .GroupBy(label => label.CandidateId!, StringComparer.Ordinal)
                    .Select(group => new { CandidateId = group.Key, Score = group.Average(item => item.Score!.Value) })
                    .OrderByDescending(item => item.Score)
                    .ToList();
                if (scored.Count >= 2 && scored[0].Score > scored[1].Score)
                    preferredId = scored[0].CandidateId;
            }

            var chosen = candidates.FirstOrDefault(candidate => candidate.CandidateId == preferredId);
            if (chosen == null)
            {
                warnings.Add($"Preference evidence has no unambiguous preferred candidate: {item.EvidenceId}");
                continue;
            }

            var rejected = candidates
                .Where(candidate => candidate.CandidateId != chosen.CandidateId)
                .OrderBy(candidate => candidate.CandidateId, StringComparer.Ordinal)
                .FirstOrDefault();
            if (rejected == null || string.IsNullOrWhiteSpace(chosen.Content) || string.IsNullOrWhiteSpace(rejected.Content))
            {
                warnings.Add($"Preference evidence has an empty candidate: {item.EvidenceId}");
                continue;
            }

            lines.Add(JsonSerializer.Serialize(new
            {
                prompt = item.Prompt,
                chosen = chosen.Content,
                rejected = rejected.Content
            }, JsonOptions));
        }
        return lines;
    }

    private static List<string> CompileTrajectory(
        TrainingEvidenceSnapshot snapshot,
        List<string> warnings,
        int maxRows)
    {
        var lines = new List<string>();
        foreach (var item in snapshot.Items)
        {
            ValidateScope(snapshot.Scope, item);
            if (lines.Count >= maxRows)
            {
                warnings.Add("The maximum compiled row limit was reached.");
                break;
            }

            var steps = item.Steps ?? Array.Empty<TrainingTrajectoryStep>();
            if (item.Kind != TrainingEvidenceKind.AgentTrajectory || steps.Count == 0)
            {
                warnings.Add($"RL evidence requires a non-empty agent trajectory: {item.EvidenceId}");
                continue;
            }
            if (steps.Any(step => string.IsNullOrWhiteSpace(step.StepId)
                || string.IsNullOrWhiteSpace(step.Observation)
                || string.IsNullOrWhiteSpace(step.Action)))
            {
                warnings.Add($"RL evidence contains an incomplete step: {item.EvidenceId}");
                continue;
            }
            if (steps.All(step => !step.Reward.HasValue))
            {
                warnings.Add($"RL evidence contains no reward: {item.EvidenceId}");
                continue;
            }

            lines.Add(JsonSerializer.Serialize(new
            {
                episodeId = item.EvidenceId,
                steps = steps.Select(step => new
                {
                    stepId = step.StepId,
                    observation = step.Observation,
                    action = step.Action,
                    toolResult = step.ToolResult,
                    reward = step.Reward,
                    done = step.Done
                })
            }, JsonOptions));
        }
        return lines;
    }

    private static bool HasPositiveFeedback(IReadOnlyList<TrainingFeedback> feedback) =>
        feedback.Any(label => label.Kind is TrainingFeedbackKind.Like or TrainingFeedbackKind.EpisodeApproval
            || label.Kind == TrainingFeedbackKind.ScalarScore && label.Score >= 0);

    private static void ValidateScope(TrainingScope scope, TrainingEvidenceItem item)
    {
        if (item.Scope != scope
            || string.IsNullOrWhiteSpace(item.EvidenceId)
            || string.IsNullOrWhiteSpace(item.SourceHash)
            || item.Prompt.Length > MaxPromptCharacters
            || (item.Response?.Length ?? 0) > MaxResponseCharacters)
        {
            throw new NcfExceptionBase($"Training evidence is outside the requested scope or exceeds limits: {item.EvidenceId}");
        }
    }
}

/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: TrainingContracts.cs
    File description: Cross-module training evidence and feedback contracts

    Created by: Senparc - 20261206

----------------------------------------------------------------*/

#nullable enable
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.AIKernel.Abstractions.Training;

/// <summary>
/// Identifies the optimization objective selected by the Training Studio.
/// </summary>
public enum TrainingObjective
{
    SupervisedFineTuning = 0,
    PreferenceOptimization = 1,
    ReinforcementLearning = 2
}

/// <summary>
/// Identifies the kind of runtime evidence supplied by a module.
/// </summary>
public enum TrainingEvidenceKind
{
    Conversation = 0,
    PromptEvaluation = 1,
    AgentTrajectory = 2
}

/// <summary>
/// Identifies a human or evaluator label attached to one immutable evidence item.
/// </summary>
public enum TrainingFeedbackKind
{
    Like = 0,
    Dislike = 1,
    ScalarScore = 2,
    PairwisePreference = 3,
    Correction = 4,
    StepApproval = 5,
    EpisodeApproval = 6,
    SafetyViolation = 7
}

/// <summary>
/// Defines the tenant, owner, Workspace and source revision boundary for training data.
/// </summary>
public sealed record TrainingScope(
    int TenantId,
    int OwnerId,
    string WorkspaceId,
    string SourceRevision);

/// <summary>
/// Requests a bounded evidence snapshot from one registered source.
/// </summary>
public sealed record TrainingCaptureRequest(
    TrainingScope Scope,
    int MaxItems = 10_000,
    bool RequireExplicitApproval = true);

/// <summary>
/// Represents one candidate response for a prompt or trajectory decision.
/// </summary>
public sealed record TrainingCandidate(
    string CandidateId,
    string Content);

/// <summary>
/// Represents one step in an agent trajectory.
/// </summary>
public sealed record TrainingTrajectoryStep(
    string StepId,
    string Observation,
    string Action,
    string? ToolResult,
    double? Reward,
    bool Done);

/// <summary>
/// Represents one immutable observation captured by Chat, Prompt or Agents.
/// </summary>
public sealed record TrainingEvidenceItem(
    string EvidenceId,
    TrainingEvidenceKind Kind,
    TrainingScope Scope,
    string SourceHash,
    string Prompt,
    string? Response = null,
    IReadOnlyList<TrainingCandidate>? Candidates = null,
    IReadOnlyList<TrainingTrajectoryStep>? Steps = null,
    string? SystemPrompt = null);

/// <summary>
/// Represents a feedback label tied to a concrete evidence or candidate revision.
/// </summary>
public sealed record TrainingFeedback(
    string EvidenceId,
    TrainingFeedbackKind Kind,
    string? CandidateId = null,
    string? PreferredCandidateId = null,
    double? Score = null,
    string? Comment = null,
    string? LabelerId = null,
    DateTimeOffset? CreatedUtc = null);

/// <summary>
/// Contains bounded evidence and its labels without exposing module database entities.
/// </summary>
public sealed record TrainingEvidenceSnapshot(
    TrainingScope Scope,
    string SnapshotHash,
    IReadOnlyList<TrainingEvidenceItem> Items,
    IReadOnlyList<TrainingFeedback> Feedback,
    IReadOnlyList<string> Warnings);

/// <summary>
/// Describes a training source exposed by a module.
/// </summary>
public sealed record TrainingSourceCapability(
    TrainingEvidenceKind EvidenceKind,
    IReadOnlyList<TrainingObjective> Objectives);

/// <summary>
/// Provides scoped evidence to the Training Studio.
/// </summary>
public interface ITrainingEvidenceSource
{
    /// <summary>
    /// Gets the stable source key used by the administrative API.
    /// </summary>
    string ProviderKey { get; }

    /// <summary>
    /// Gets the objectives supported by this source.
    /// </summary>
    IReadOnlyList<TrainingSourceCapability> Capabilities { get; }

    /// <summary>
    /// Captures a bounded, scope-checked snapshot.
    /// </summary>
    Task<TrainingEvidenceSnapshot> CaptureAsync(
        TrainingCaptureRequest request,
        CancellationToken cancellationToken = default);
}

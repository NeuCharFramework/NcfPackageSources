using System.Text.Json;
using Senparc.Ncf.Core.Exceptions;
using Senparc.Xncf.AIKernel.Abstractions.Training;

namespace Senparc.Xncf.AIKernel.Tests;

[TestClass]
public class TrainingDatasetCompilerTests
{
    private static readonly TrainingScope Scope = new(7, 42, "workspace-1", "revision-1");

    [TestMethod]
    public void CompilesLikedConversationAsMessagesDataset()
    {
        var item = new TrainingEvidenceItem(
            "chat-1",
            TrainingEvidenceKind.Conversation,
            Scope,
            "hash-1",
            "Question",
            "Approved answer");
        var snapshot = new TrainingEvidenceSnapshot(
            Scope,
            "snapshot-1",
            new[] { item },
            new[] { new TrainingFeedback("chat-1", TrainingFeedbackKind.Like) },
            Array.Empty<string>());

        var result = new TrainingDatasetCompiler().Compile(
            snapshot,
            TrainingObjective.SupervisedFineTuning);

        Assert.AreEqual(TrainingDatasetFormat.MessagesV1, result.Format);
        Assert.AreEqual(1, result.Rows);
        using var document = JsonDocument.Parse(result.Jsonl);
        Assert.AreEqual("assistant", document.RootElement.GetProperty("messages")[1].GetProperty("role").GetString());
        Assert.AreEqual("Approved answer", document.RootElement.GetProperty("messages")[1].GetProperty("content").GetString());
    }

    [TestMethod]
    public void CompilesUnambiguousPreferenceFromCandidateScores()
    {
        var item = new TrainingEvidenceItem(
            "prompt-1",
            TrainingEvidenceKind.PromptEvaluation,
            Scope,
            "hash-1",
            "Question",
            Candidates: new[]
            {
                new TrainingCandidate("a", "Better answer"),
                new TrainingCandidate("b", "Worse answer")
            });
        var snapshot = new TrainingEvidenceSnapshot(
            Scope,
            "snapshot-1",
            new[] { item },
            new[]
            {
                new TrainingFeedback("prompt-1", TrainingFeedbackKind.ScalarScore, "a", Score: 9),
                new TrainingFeedback("prompt-1", TrainingFeedbackKind.ScalarScore, "b", Score: 3)
            },
            Array.Empty<string>());

        var result = new TrainingDatasetCompiler().Compile(
            snapshot,
            TrainingObjective.PreferenceOptimization);

        using var document = JsonDocument.Parse(result.Jsonl);
        Assert.AreEqual("Better answer", document.RootElement.GetProperty("chosen").GetString());
        Assert.AreEqual("Worse answer", document.RootElement.GetProperty("rejected").GetString());
    }

    [TestMethod]
    public void RejectsAmbiguousPreferenceInsteadOfGuessing()
    {
        var item = new TrainingEvidenceItem(
            "prompt-1",
            TrainingEvidenceKind.PromptEvaluation,
            Scope,
            "hash-1",
            "Question",
            Candidates: new[]
            {
                new TrainingCandidate("a", "Answer A"),
                new TrainingCandidate("b", "Answer B")
            });
        var snapshot = new TrainingEvidenceSnapshot(
            Scope,
            "snapshot-1",
            new[] { item },
            Array.Empty<TrainingFeedback>(),
            Array.Empty<string>());

        var result = new TrainingDatasetCompiler().Compile(
            snapshot,
            TrainingObjective.PreferenceOptimization);

        Assert.AreEqual(0, result.Rows);
        Assert.IsTrue(result.Warnings.Any(item => item.Contains("unambiguous", StringComparison.OrdinalIgnoreCase)));
    }

    [TestMethod]
    public void CompilesRewardedAgentTrajectory()
    {
        var item = new TrainingEvidenceItem(
            "episode-1",
            TrainingEvidenceKind.AgentTrajectory,
            Scope,
            "hash-1",
            "Complete the task",
            Steps: new[]
            {
                new TrainingTrajectoryStep("1", "state-1", "action-1", "tool-result", 0.2, false),
                new TrainingTrajectoryStep("2", "state-2", "action-2", null, 1.0, true)
            });
        var snapshot = new TrainingEvidenceSnapshot(
            Scope,
            "snapshot-1",
            new[] { item },
            new[] { new TrainingFeedback("episode-1", TrainingFeedbackKind.EpisodeApproval) },
            Array.Empty<string>());

        var result = new TrainingDatasetCompiler().Compile(
            snapshot,
            TrainingObjective.ReinforcementLearning);

        Assert.AreEqual(TrainingDatasetFormat.TrajectoryV1, result.Format);
        Assert.AreEqual(1, result.Rows);
        StringAssert.Contains(result.Jsonl, "\"reward\":1");
    }

    [TestMethod]
    public void RejectsEvidenceFromAnotherScope()
    {
        var item = new TrainingEvidenceItem(
            "chat-1",
            TrainingEvidenceKind.Conversation,
            Scope with { OwnerId = 99 },
            "hash-1",
            "Question",
            "Answer");
        var snapshot = new TrainingEvidenceSnapshot(
            Scope,
            "snapshot-1",
            new[] { item },
            new[] { new TrainingFeedback("chat-1", TrainingFeedbackKind.Like) },
            Array.Empty<string>());

        Assert.ThrowsException<NcfExceptionBase>(() =>
            new TrainingDatasetCompiler().Compile(snapshot, TrainingObjective.SupervisedFineTuning));
    }
}

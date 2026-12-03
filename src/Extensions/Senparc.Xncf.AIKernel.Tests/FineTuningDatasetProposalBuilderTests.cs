using System.Text.Json;
using Senparc.Ncf.Core.Exceptions;
using Senparc.Xncf.AIKernel.Domain.Models.FineTuning;

namespace Senparc.Xncf.AIKernel.Tests;

[TestClass]
public class FineTuningDatasetProposalBuilderTests
{
    [TestMethod]
    public void BuildsDeterministicTrainingAndEvaluationJsonlForOneScopedSnapshot()
    {
        var request = Request(
            Example("one", "Question one", "Answer one", FineTuningEvidenceApproval.UserApproved),
            Example("two", "Question two", "Answer two", FineTuningEvidenceApproval.TestVerified),
            Example("three", "Question three", "Answer three", FineTuningEvidenceApproval.ManuallyApproved));

        var builder = new FineTuningDatasetProposalBuilder();
        var first = builder.Build(request);
        var second = builder.Build(request);

        Assert.AreEqual(first.TrainingJsonl, second.TrainingJsonl);
        Assert.AreEqual(first.EvaluationJsonl, second.EvaluationJsonl);
        Assert.AreEqual(first.ContentSha256, second.ContentSha256);
        Assert.AreEqual(3, first.TrainingRows + first.EvaluationRows);
        Assert.IsTrue(first.ReadyForApproval);
        Assert.IsFalse(first.TrainingJsonl.Contains("workspace-1", StringComparison.Ordinal));
        AssertJsonl(first.TrainingJsonl);
        AssertJsonl(first.EvaluationJsonl);
    }

    [TestMethod]
    public void ExcludesPendingEvidenceAndRequiresAtLeastOneApprovedRow()
    {
        var builder = new FineTuningDatasetProposalBuilder();
        var proposal = builder.Build(Request(
            Example("approved", "Question", "Answer", FineTuningEvidenceApproval.UserApproved),
            Example("pending", "Do not train", "Model suggestion", FineTuningEvidenceApproval.Pending)));

        Assert.AreEqual(1, proposal.ExcludedRows);
        Assert.AreEqual(1, proposal.TrainingRows + proposal.EvaluationRows);
        Assert.ThrowsException<NcfExceptionBase>(() => builder.Build(Request(
            Example("pending", "Question", "Answer", FineTuningEvidenceApproval.Pending))));
    }

    [TestMethod]
    public void RedactsSecretAssignmentsBeforeJsonlSerialization()
    {
        var proposal = new FineTuningDatasetProposalBuilder().Build(Request(
            Example("secret", "Use api_key=super-secret-value", "Bearer abcdefghijklmnop", FineTuningEvidenceApproval.UserApproved)));

        Assert.IsTrue(proposal.ContainsRedactions);
        Assert.IsTrue(proposal.Warnings.Any(item => item.Contains("redacted", StringComparison.OrdinalIgnoreCase)));
        Assert.IsFalse(proposal.TrainingJsonl.Contains("super-secret-value", StringComparison.Ordinal));
        Assert.IsFalse(proposal.TrainingJsonl.Contains("abcdefghijklmnop", StringComparison.Ordinal));
        Assert.IsTrue(proposal.TrainingJsonl.Contains("[REDACTED]", StringComparison.Ordinal));
    }

    [TestMethod]
    public void DeduplicatesIdenticalRowsAndRecordsTheExclusion()
    {
        var proposal = new FineTuningDatasetProposalBuilder().Build(Request(
            Example("one", "Same question", "Same answer", FineTuningEvidenceApproval.UserApproved),
            Example("two", "Same question", "Same answer", FineTuningEvidenceApproval.UserApproved)));

        Assert.AreEqual(1, proposal.TrainingRows + proposal.EvaluationRows);
        Assert.AreEqual(1, proposal.ExcludedRows);
        Assert.IsTrue(proposal.Warnings.Any(item => item.Contains("Duplicate", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void RejectsEvidenceOutsideTenantOwnerWorkspaceOrRevisionScope()
    {
        var builder = new FineTuningDatasetProposalBuilder();
        var invalidOwner = Example("bad-owner", "Question", "Answer", FineTuningEvidenceApproval.UserApproved)
            with { OwnerId = 99 };

        Assert.ThrowsException<NcfExceptionBase>(() => builder.Build(Request(invalidOwner)));
    }

    [TestMethod]
    public void RejectsInvalidLimitsAndOversizedMessages()
    {
        var builder = new FineTuningDatasetProposalBuilder();
        Assert.ThrowsException<NcfExceptionBase>(() => builder.Build(Request(
            Example("one", "Question", "Answer", FineTuningEvidenceApproval.UserApproved))
            with { EvaluationRatio = 1 }));
        Assert.ThrowsException<NcfExceptionBase>(() => builder.Build(Request(
            Example("one", new string('x', 100_001), "Answer", FineTuningEvidenceApproval.UserApproved))));
    }

    private static FineTuningDatasetProposalRequest Request(params FineTuningEvidenceExample[] examples) =>
        new(7, 42, "workspace-1", "revision-3", examples, EvaluationRatio: 0.5);

    private static FineTuningEvidenceExample Example(
        string id,
        string user,
        string assistant,
        FineTuningEvidenceApproval approval) =>
        new(id, 7, 42, "workspace-1", "revision-3", "source-" + id, user, assistant, approval);

    private static void AssertJsonl(string jsonl)
    {
        foreach (var line in jsonl.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            using var document = JsonDocument.Parse(line);
            Assert.IsTrue(document.RootElement.TryGetProperty("messages", out var messages));
            Assert.IsTrue(messages.GetArrayLength() >= 2);
        }
    }
}

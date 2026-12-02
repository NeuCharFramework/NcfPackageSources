using Senparc.Xncf.AIKernel.Domain.Services;
using Senparc.Xncf.AIKernel.Models;

namespace Senparc.Xncf.AIKernel.Tests;

[TestClass]
public class FineTuningModelPublishPolicyTests
{
    [TestMethod]
    public void TrainingOnlyWorkerIsNeverAValidInferenceRuntime()
    {
        var proposal = Proposal();
        var decision = new FineTuningModelPublishPolicy().Evaluate(
            proposal,
            new FineTuningInferenceRuntimeDescriptor(
                "worker",
                "http://127.0.0.1:8091",
                "model",
                Fingerprint,
                Ready: true,
                TrainingOnly: true,
                SecretConfigured: true,
                TenantAllowed: true),
            canaryConfigured: true);

        Assert.IsFalse(decision.Allowed);
        Assert.AreEqual("training-worker-not-inference", decision.DecisionCode);
    }

    [TestMethod]
    public void MissingCanaryBlocksOtherwiseMatchingRuntime()
    {
        var proposal = Proposal();
        var decision = new FineTuningModelPublishPolicy().Evaluate(
            proposal,
            new FineTuningInferenceRuntimeDescriptor(
                "inference",
                "http://127.0.0.1:9000",
                "model",
                Fingerprint,
                Ready: true,
                TrainingOnly: false,
                SecretConfigured: true,
                TenantAllowed: true),
            canaryConfigured: false);

        Assert.IsFalse(decision.Allowed);
        Assert.AreEqual("canary-required", decision.DecisionCode);
    }

    [TestMethod]
    public void MatchingVerifiedRuntimeCanEnterCanaryPublishPath()
    {
        var proposal = Proposal();
        var decision = new FineTuningModelPublishPolicy().Evaluate(
            proposal,
            new FineTuningInferenceRuntimeDescriptor(
                "inference",
                "https://inference.example.invalid",
                "model",
                Fingerprint,
                Ready: true,
                TrainingOnly: false,
                SecretConfigured: true,
                TenantAllowed: true),
            canaryConfigured: true);

        Assert.IsTrue(decision.Allowed);
        Assert.IsTrue(decision.RequiresCanary);
        Assert.AreEqual("inference-runtime-verified", decision.DecisionCode);
    }

    [TestMethod]
    public void PreviouslyPublishedProposalCannotBePublishedAgain()
    {
        var proposal = Proposal();
        proposal.MarkPublished(DateTime.UtcNow);

        var decision = new FineTuningModelPublishPolicy().Evaluate(
            proposal,
            new FineTuningInferenceRuntimeDescriptor(
                "inference",
                "https://inference.example.invalid",
                "model",
                Fingerprint,
                Ready: true,
                TrainingOnly: false,
                SecretConfigured: true,
                TenantAllowed: true),
            canaryConfigured: true);

        Assert.IsFalse(decision.Allowed);
        Assert.AreEqual("proposal-publish-state-invalid", decision.DecisionCode);
    }

    private const string Fingerprint = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";

    private static AIFineTuningModelProposal Proposal()
    {
        var proposal = new AIFineTuningModelProposal(
            "model-proposal",
            7,
            42,
            1,
            "changeset-1",
            "worker",
            "job-1",
            "artifact-1",
            13,
            "base",
            Fingerprint,
            "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            "alias",
            "model",
            "https://inference.example.invalid",
            "FastAPI",
            "Chat",
            "{}",
            """{"baseModelId":"base","runtimeKind":"inference"}""",
            "{}");
        // Approval must come from an independent reviewer, never the proposal owner.
        proposal.Approve(43, DateTime.UtcNow);
        proposal.AttachAIModelDraft(1);
        return proposal;
    }
}

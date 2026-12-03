using Senparc.Ncf.Core.Exceptions;
using Senparc.Xncf.AIKernel.Domain.Models.FineTuning;
using Senparc.Xncf.AIKernel.Domain.Services;

namespace Senparc.Xncf.AIKernel.Tests;

[TestClass]
public class FineTuningSelectionPolicyTests
{
    [TestMethod]
    public void ManualWorkerAndModelOverrideWinsWhenCandidateIsAllowed()
    {
        var result = Policy().Resolve(
            new FineTuningSelectionRequest("gpu", "base-large", "cuda", "lora", 100, 10_000),
            Candidates());

        Assert.AreEqual("gpu", result.WorkerAlias);
        Assert.AreEqual("base-large", result.ModelId);
        Assert.IsTrue(result.ManualOverride);
        Assert.AreEqual("manual-override", result.DecisionCode);
    }

    [TestMethod]
    public void AutomaticSelectionPrefersLowerLoadThenStableAliasAndModel()
    {
        var result = Policy().Resolve(
            new FineTuningSelectionRequest(null, null, "cpu", "lora", 100, 10_000),
            Candidates());

        Assert.AreEqual("cpu", result.WorkerAlias);
        Assert.AreEqual("base-small", result.ModelId);
        Assert.IsFalse(result.ManualOverride);
        Assert.AreEqual("capability-and-load-match", result.DecisionCode);
    }

    [TestMethod]
    public void RejectsDisabledUnhealthyUnsupportedAndOverloadedCandidates()
    {
        var request = new FineTuningSelectionRequest(
            null, null, "cuda", "qlora", 100, 10_000,
            AllowedWorkerAliases: ["disabled", "unhealthy", "unsupported", "overloaded"]);

        var error = Assert.ThrowsException<NcfExceptionBase>(() => Policy().Resolve(request, new[]
        {
            Worker("disabled", false, true, "ok", 0, 0, ("cuda", ["qlora"]), ("base", "cuda")),
            Worker("unhealthy", true, true, "down", 0, 0, ("cuda", ["qlora"]), ("base", "cuda")),
            Worker("unsupported", true, true, "ok", 0, 0, ("cpu", ["lora"]), ("base", "cpu")),
            Worker("overloaded", true, true, "ok", 4, 1, ("cuda", ["qlora"]), ("base", "cuda"))
        }));

        StringAssert.Contains(error.Message, "No Worker/model");
    }

    [TestMethod]
    public void ModelPrefixAllowlistIsEnforced()
    {
        var result = Policy().Resolve(
            new FineTuningSelectionRequest(
                null, null, "cpu", "lora", 10, 100,
            AllowedModelPrefixes: ["approved/"]),
            new[] { Worker("cpu", true, true, "ok", 0, 0, ("cpu", ["lora"]), ("blocked/model", "cpu"), ("approved/model", "cpu")) });

        Assert.AreEqual("approved/model", result.ModelId);
    }

    private static FineTuningSelectionPolicy Policy() => new();

    private static FineTuningWorkerSelectionCandidate[] Candidates() =>
    [
        Worker("gpu", true, true, "ok", 3, 0, ("cuda", ["lora", "qlora"]), ("base-large", "cuda")),
        Worker("cpu", true, true, "ok", 0, 0, ("cpu", ["lora"]), ("base-small", "cpu"))
    ];

    private static FineTuningWorkerSelectionCandidate Worker(
        string alias,
        bool enabled,
        bool secret,
        string status,
        int active,
        int queued,
        (string Backend, string[] Methods) capability,
        params (string Id, string Backend)[] models) =>
        new(
            alias,
            enabled,
            secret,
            new FineTuningHealth
            {
                Status = status,
                Version = "test",
                Capabilities =
                [
                    new FineTuningCapability
                    {
                        Backend = capability.Backend,
                        Methods = capability.Methods.ToList(),
                        Available = true
                    }
                ],
                ActiveJobs = active,
                QueuedJobs = queued
            },
            models.Select(item => new FineTuningModel
            {
                Id = item.Id,
                Name = item.Id,
                Backends = [item.Backend]
            }).ToList());
}

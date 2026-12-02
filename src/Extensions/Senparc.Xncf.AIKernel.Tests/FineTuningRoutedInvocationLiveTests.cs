using Microsoft.Extensions.DependencyInjection;
using Senparc.AI;
using Senparc.Xncf.AIKernel.Domain.Models;
using Senparc.Xncf.AIKernel.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.AIKernel.Domain.Services;
using Senparc.Xncf.AIKernel.Models;

namespace Senparc.Xncf.AIKernel.Tests;

[TestClass]
public class FineTuningRoutedInvocationLiveTests
{
    [TestMethod]
    [TestCategory("FineTuningLive")]
    public async Task RoutedInvocation_UsesAuthenticatedOpenAiCompatibleRuntime()
    {
        var endpoint = Environment.GetEnvironmentVariable("NCF_LIVE_INFERENCE_ENDPOINT");
        var key = Environment.GetEnvironmentVariable("NCF_LIVE_INFERENCE_KEY");
        if (string.IsNullOrWhiteSpace(endpoint) || string.IsNullOrWhiteSpace(key))
        {
            Assert.Inconclusive(
                "Set NCF_LIVE_INFERENCE_ENDPOINT and NCF_LIVE_INFERENCE_KEY to run the routed Runtime smoke test.");
            return;
        }

        var model = new AIModel(
            "deployment",
            endpoint,
            AiPlatform.FastAPI,
            "",
            key,
            "",
            "live routed invocation",
            0,
            "live-test-model",
            "live-test-model",
            ConfigModelType.Chat);
        var route = new AIModelRoute(
            model,
            AIModelCapabilityProfileResolver.Infer(ConfigModelType.Chat),
            "live-test");
        var router = new FixedRouter(route);
        var provider = new ServiceCollection().BuildServiceProvider();
        var executor = new AIModelInvocationExecutor(
            new AIModelService(null!, provider),
            new AITokenMonitorService());
        var invocation = new AIModelInvocationService(router, executor);

        var result = await invocation.RunChatAsync(new AIModelRoutedChatRequest(
            "Return a short health acknowledgement.",
            PreferredModelId: 0,
            MaxTokens: 8,
            Source: "FineTuningLive"));

        Assert.AreEqual("live-test-model", result.Route.Model.ModelId);
        Assert.IsFalse(string.IsNullOrWhiteSpace(result.Result?.OutputString));
    }

    private sealed class FixedRouter(AIModelRoute route) : IAIModelRouter
    {
        public Task<AIModelRoute> ResolveAsync(
            AIModelRouteRequest request,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(route);
    }
}

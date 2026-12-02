using Senparc.AI;
using Senparc.Xncf.AIKernel.Domain.Models;
using Senparc.Xncf.AIKernel.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.AIKernel.Models;

namespace Senparc.Xncf.AIKernel.Tests;

[TestClass]
public class AIModelInvocationServiceTests
{
    [TestMethod]
    public async Task RunChatAsync_InvokesTheRouterSelectedModel()
    {
        var model = new AIModel(
            "deployment",
            "http://127.0.0.1:8092",
            AiPlatform.FastAPI,
            "",
            "",
            "",
            "test",
            0,
            "fine-tuned-chat",
            "fine-tuned-chat-v1",
            ConfigModelType.Chat);
        var route = new AIModelRoute(
            model,
            AIModelCapabilityProfileResolver.Infer(ConfigModelType.Chat),
            "preferred-model");
        var router = new RecordingRouter(route);
        var executor = new RecordingExecutor();
        var service = new AIModelInvocationService(router, executor);

        var result = await service.RunChatAsync(new AIModelRoutedChatRequest(
            "hello",
            "system",
            PreferredModelId: 7,
            MaxTokens: 128,
            Temperature: 0.4f,
            Source: "test"));

        Assert.AreEqual(7, router.LastRequest?.PreferredModelId);
        Assert.AreEqual("fine-tuned-chat", executor.Model?.Alias);
        Assert.AreEqual("hello", executor.Request?.Prompt);
        Assert.AreEqual("system", executor.Request?.SystemMessage);
        Assert.AreEqual(128, executor.Request?.Parameters.MaxTokens);
        Assert.AreEqual(0.4f, executor.Request?.Parameters.Temperature);
        Assert.AreEqual("preferred-model", result.Route.RouteReason);
        Assert.AreEqual(executor.Request!.RunId, result.RunId);
    }

    [TestMethod]
    public async Task RunChatAsync_DoesNotExecuteWhenRouterFailsClosed()
    {
        var router = new RecordingRouter(
            new InvalidOperationException("No compatible model."));
        var executor = new RecordingExecutor();
        var service = new AIModelInvocationService(router, executor);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.RunChatAsync(new AIModelRoutedChatRequest("hello")));

        Assert.IsNull(executor.Model);
        Assert.IsNull(executor.Request);
    }

    private sealed class RecordingRouter : IAIModelRouter
    {
        private readonly AIModelRoute? _route;
        private readonly Exception? _exception;

        public RecordingRouter(AIModelRoute route) => _route = route;

        public RecordingRouter(Exception exception) => _exception = exception;

        public AIModelRouteRequest? LastRequest { get; private set; }

        public Task<AIModelRoute> ResolveAsync(
            AIModelRouteRequest request,
            CancellationToken cancellationToken = default)
        {
            LastRequest = request;
            if (_exception != null)
                throw _exception;
            return Task.FromResult(_route!);
        }
    }

    private sealed class RecordingExecutor : IAIModelInvocationExecutor
    {
        public AIModelDto? Model { get; private set; }
        public AIModelInvocationRequest? Request { get; private set; }
        public Task<Senparc.AI.AgentKernel.SenparcKernelAiResult<string>> ExecuteAsync(
            AIModelDto model,
            AIModelInvocationRequest request,
            CancellationToken cancellationToken = default)
        {
            Model = model;
            Request = request;
            return Task.FromResult<Senparc.AI.AgentKernel.SenparcKernelAiResult<string>>(null!);
        }
    }
}

using System.Net;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;
using Senparc.Xncf.NeuCharChat.Domain.Services;

namespace Senparc.Xncf.NeuCharChat.Tests.Domain.Services;

[TestClass]
public class OutputLimitRetryTests
{
    [TestMethod]
    public async Task RejectedLimitBeforeStreaming_RetriesOnlyModelRequestWithProviderLimit()
    {
        var client = new FakeClient { RejectFirst = true };
        var retries = new List<(int, int)>();
        var wrapper = Wrap(client, (requested, limit) => retries.Add((requested, limit)));

        var updates = new List<ChatResponseUpdate>();
        await foreach (var update in wrapper.GetStreamingResponseAsync([], new ChatOptions { MaxOutputTokens = 10000 }))
            updates.Add(update);

        CollectionAssert.AreEqual(new[] { 10000, 4096 }, client.Limits);
        Assert.AreEqual((10000, 4096), retries.Single());
        Assert.AreEqual("ok", updates.Single().Text);
    }

    [TestMethod]
    public async Task RejectionAfterStreaming_DoesNotRetry()
    {
        var client = new FakeClient { RejectAfterUpdate = true };
        var wrapper = Wrap(client, (_, _) => Assert.Fail("Must not retry after an update."));

        await Assert.ThrowsExceptionAsync<HttpRequestException>(async () =>
        {
            await foreach (var _ in wrapper.GetStreamingResponseAsync([], new ChatOptions { MaxOutputTokens = 10000 })) { }
        });
        CollectionAssert.AreEqual(new[] { 10000 }, client.Limits);
    }

    [TestMethod]
    public async Task ProviderMaximumInValidationError_IsUsedAsRetryLimit()
    {
        var client = new FakeClient { Error = "Invalid 'max_output_tokens': integer above maximum value. Expected a value <= 8192." , RejectFirst = true };
        var wrapper = Wrap(client, (_, _) => { });

        await foreach (var _ in wrapper.GetStreamingResponseAsync([], new ChatOptions { MaxOutputTokens = 10000 })) { }
        CollectionAssert.AreEqual(new[] { 10000, 8192 }, client.Limits);
    }

    [TestMethod]
    public async Task UnrelatedBadRequest_DoesNotRetry()
    {
        var client = new FakeClient { Error = "context window maximum is 4096" };
        var wrapper = Wrap(client, (_, _) => Assert.Fail("Must not retry unrelated errors."));

        await Assert.ThrowsExceptionAsync<HttpRequestException>(async () =>
        {
            await foreach (var _ in wrapper.GetStreamingResponseAsync([], new ChatOptions { MaxOutputTokens = 10000 })) { }
        });
        CollectionAssert.AreEqual(new[] { 10000 }, client.Limits);
    }

    private static IChatClient Wrap(IChatClient client, Action<int, int> onRetry)
    {
        var type = typeof(NeuCharChatAiService).Assembly.GetType(
            "Senparc.Xncf.NeuCharChat.Domain.Services.OutputLimitRetryChatClient")!;
        return (IChatClient)Activator.CreateInstance(type, client, onRetry)!;
    }

    private sealed class FakeClient : IChatClient
    {
        public readonly List<int> Limits = [];
        public bool RejectFirst { get; set; }
        public bool RejectAfterUpdate { get; set; }
        public string? Error { get; set; }

        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages,
            ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages, ChatOptions? options = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            await Task.Yield();
            Limits.Add(options!.MaxOutputTokens!.Value);
            if ((Error != null && !RejectFirst) || (RejectFirst && Limits.Count == 1))
                throw new HttpRequestException(Error ?? "max_tokens maximum is 4096", null, HttpStatusCode.BadRequest);

            yield return new ChatResponseUpdate(ChatRole.Assistant, "ok");
            if (RejectAfterUpdate)
                throw new HttpRequestException("max_tokens maximum is 4096", null, HttpStatusCode.BadRequest);
        }

        public object? GetService(Type serviceType, object? serviceKey = null) => null;
        public void Dispose() { }
    }
}

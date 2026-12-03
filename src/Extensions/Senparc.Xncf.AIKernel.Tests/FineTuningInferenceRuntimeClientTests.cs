using System.Net;
using System.Text;
using Senparc.Ncf.Core.Exceptions;
using Senparc.Xncf.AIKernel.Domain.Services;

namespace Senparc.Xncf.AIKernel.Tests;

[TestClass]
public class FineTuningInferenceRuntimeClientTests
{
    private const string Key = "inference-runtime-test-key-01234567890123456789";
    private const string Fingerprint = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";

    [TestMethod]
    public async Task Probe_RequiresAuthAndMatchesHealthAndModelCatalog()
    {
        var handler = new StubHandler((request, token) =>
        {
            Assert.AreEqual(Key, request.Headers.Authorization?.Parameter);
            var body = request.RequestUri!.AbsolutePath == "/health"
                ? """{"status":"ok","runtimeId":"runtime-1","modelId":"model-1","baseModelFingerprint":"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa","loaded":true}"""
                : """{"data":[{"id":"model-1"}]}""";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            });
        });
        var client = new FineTuningInferenceRuntimeClient(new HttpClient(handler));

        var result = await client.ProbeAsync(
            "http://127.0.0.1:8092",
            Key,
            "model-1",
            Fingerprint);

        Assert.IsTrue(result.Ready);
        Assert.AreEqual("runtime-1", result.RuntimeId);
        Assert.AreEqual("model-1", result.ModelId);
    }

    [TestMethod]
    public async Task Probe_RejectsFingerprintMismatchBeforeModelUse()
    {
        var handler = new StubHandler((request, token) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """{"status":"ok","runtimeId":"runtime-1","modelId":"model-1","baseModelFingerprint":"bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb","loaded":true}""",
                    Encoding.UTF8,
                    "application/json")
            }));
        var client = new FineTuningInferenceRuntimeClient(new HttpClient(handler));

        await Assert.ThrowsExceptionAsync<NcfExceptionBase>(() => client.ProbeAsync(
            "http://127.0.0.1:8092",
            Key,
            "model-1",
            Fingerprint));
    }

    [TestMethod]
    public async Task Canary_RecordsBoundedWindowAndPassesConfiguredFailureThreshold()
    {
        var requestCount = 0;
        var handler = new StubHandler((request, token) =>
        {
            Assert.AreEqual(Key, request.Headers.Authorization?.Parameter);
            requestCount++;
            var body = requestCount == 2
                ? """{"choices":[]}"""
                : """{"choices":[{"message":{"content":"ok"}}]}""";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            });
        });
        var client = new FineTuningInferenceRuntimeClient(new HttpClient(handler));

        var result = await client.CanaryAsync(
            "http://127.0.0.1:8092",
            Key,
            "model-1",
            requestCount: 3,
            maxFailures: 1,
            maxResponseMilliseconds: 5000);

        Assert.IsTrue(result.Passed);
        Assert.AreEqual(3, result.RequestCount);
        Assert.AreEqual(2, result.SuccessCount);
        Assert.AreEqual(1, result.FailureCount);
        Assert.AreEqual("", result.ErrorCode);
    }

    [TestMethod]
    public async Task Canary_FailsWhenFailureThresholdIsExceeded()
    {
        var handler = new StubHandler((request, token) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadGateway)));
        var client = new FineTuningInferenceRuntimeClient(new HttpClient(handler));

        var result = await client.CanaryAsync(
            "http://127.0.0.1:8092",
            Key,
            "model-1",
            requestCount: 2,
            maxFailures: 0,
            maxResponseMilliseconds: 5000);

        Assert.IsFalse(result.Passed);
        Assert.AreEqual(2, result.RequestCount);
        Assert.AreEqual(0, result.SuccessCount);
        Assert.AreEqual(2, result.FailureCount);
        Assert.AreEqual("http-status", result.ErrorCode);
    }

    [TestMethod]
    [TestCategory("Live")]
    public async Task LiveRuntime_ProbeAndCanaryUseAuthenticatedHttpContract()
    {
        var endpoint = Environment.GetEnvironmentVariable("NCF_LIVE_INFERENCE_ENDPOINT");
        var key = Environment.GetEnvironmentVariable("NCF_LIVE_INFERENCE_KEY");
        if (string.IsNullOrWhiteSpace(endpoint) || string.IsNullOrWhiteSpace(key))
        {
            Assert.Inconclusive("Set NCF_LIVE_INFERENCE_ENDPOINT and NCF_LIVE_INFERENCE_KEY to run the live Runtime smoke test.");
            return;
        }

        var client = new FineTuningInferenceRuntimeClient(new HttpClient());
        var descriptor = await client.ProbeAsync(
            endpoint,
            key,
            "live-test-model",
            new string('a', 64));
        Assert.IsTrue(descriptor.Ready);

        var canary = await client.CanaryAsync(
            endpoint,
            key,
            "live-test-model",
            requestCount: 2,
            maxFailures: 0,
            maxResponseMilliseconds: 5000);
        Assert.IsTrue(canary.Passed);
        Assert.AreEqual(2, canary.SuccessCount);
    }

    private sealed class StubHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> callback)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) => callback(request, cancellationToken);
    }
}

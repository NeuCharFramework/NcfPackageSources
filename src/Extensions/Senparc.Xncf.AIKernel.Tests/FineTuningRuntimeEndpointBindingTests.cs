using Senparc.AI;
using Senparc.Xncf.AIKernel.Domain.Models;
using Senparc.Xncf.AIKernel.Models;

namespace Senparc.Xncf.AIKernel.Tests;

[TestClass]
public class FineTuningRuntimeEndpointBindingTests
{
    [TestMethod]
    public void BindRuntimeEndpointUsesTheVerifiedCredentialFreeEndpoint()
    {
        var model = new AIModel(
            "deployment",
            "https://stale.example.invalid",
            AiPlatform.FastAPI,
            "",
            "",
            "",
            "test",
            0,
            "alias",
            "model",
            ConfigModelType.Chat);

        model.BindRuntimeEndpoint("http://runtime.example.invalid:8092/");

        Assert.AreEqual("http://runtime.example.invalid:8092", model.Endpoint);
    }

    [TestMethod]
    public void BindRuntimeEndpointRejectsCredentialBearingEndpoint()
    {
        var model = new AIModel(
            "deployment",
            "https://stale.example.invalid",
            AiPlatform.FastAPI,
            "",
            "",
            "",
            "test",
            0,
            "alias",
            "model",
            ConfigModelType.Chat);

        Assert.ThrowsException<ArgumentException>(() =>
            model.BindRuntimeEndpoint("https://user:secret@example.invalid/v1"));
    }
}

using Senparc.AI;
using Senparc.AI.Entities;
using Senparc.Xncf.AIKernel.Domain.Models;
using Senparc.Xncf.AIKernel.Domain.Services;
using Senparc.Xncf.AIKernel.OHS.Local.PL;
using Senparc.Xncf.AIKernel.Models;

namespace Senparc.Xncf.AIKernel.Tests;

[TestClass]
public class AIModelCapabilityProfileResolverTests
{
    [TestMethod]
    public void InfersSpeechToTextCapabilitiesFromLegacyModelType()
    {
        var profile = AIModelCapabilityProfileResolver.Infer(ConfigModelType.SpeechToText);

        Assert.IsTrue(profile.SupportsInput(AIInputModality.Audio));
        Assert.IsTrue(profile.SupportsOutput(AIOutputModality.Text));
        Assert.IsTrue(profile.SupportsFeature(AIModelFeature.AudioTranscription));
    }

    [TestMethod]
    public void UsesExplicitProfileBeforeLegacyInference()
    {
        var model = new AIModel(new AIModel_CreateOrEditRequest
        {
            DeploymentName = "audio",
            Endpoint = "https://example.invalid",
            AiPlatform = AiPlatform.OpenAI,
            OrganizationId = "",
            ApiKey = "",
            ApiVersion = "",
            Note = "",
            MaxToken = 1000,
            Alias = "audio-chat",
            ModelId = "audio-chat",
            ConfigModelType = ConfigModelType.Chat,
            CapabilityProfileJson = """
                {"inputModalities":["Audio"],"outputModalities":["Text"],"features":["AudioTranscription"]}
                """
        });

        var profile = AIModelCapabilityProfileResolver.Resolve(model);

        Assert.IsTrue(profile.SupportsInput(AIInputModality.Audio));
        Assert.IsTrue(profile.SupportsFeature(AIModelFeature.AudioTranscription));
        Assert.IsFalse(profile.SupportsInput(AIInputModality.Text));
    }
}

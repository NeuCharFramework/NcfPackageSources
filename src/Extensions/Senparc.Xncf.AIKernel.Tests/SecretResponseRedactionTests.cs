using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Senparc.AI;
using Senparc.AI.Interfaces;
using Senparc.Xncf.AIKernel.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.AIKernel.Domain.Models;
using Senparc.Xncf.AIKernel.Models;
using Senparc.Xncf.AIKernel.OHS.Local.PL;

namespace Senparc.Xncf.AIKernel.Tests;

[TestClass]
public class SecretResponseRedactionTests
{
    [TestMethod]
    public void AIModelDto_DoesNotSerializeApiKey_ButReportsConfigurationState()
    {
        var model = new AIModel(
            "deployment",
            "https://example.invalid",
            AiPlatform.OpenAI,
            "org",
            "secret-api-key",
            "v1",
            "note",
            1000,
            "alias",
            "model",
            ConfigModelType.Chat);

        var dto = new AIModelDto(model);
        var json = JsonSerializer.Serialize(dto, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.IsFalse(json.Contains("secret-api-key", StringComparison.Ordinal));
        StringAssert.Contains(json, "\"apiKeyConfigured\":true");
        Assert.AreEqual("secret-api-key", dto.ApiKey);
    }

    [TestMethod]
    public void AIModelDto_DoesNotSerializeRuntimeProfileAlias()
    {
        var model = new AIModel(
            "deployment",
            "https://inference.example.invalid",
            AiPlatform.FastAPI,
            "",
            "",
            "",
            "note",
            0,
            "alias",
            "model",
            ConfigModelType.Chat);
        model.BindRuntimeProfile("inference-primary");

        var dto = new AIModelDto(model);
        var json = JsonSerializer.Serialize(dto, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.AreEqual("inference-primary", dto.RuntimeProfileAlias);
        Assert.IsFalse(json.Contains("RuntimeProfileAlias", StringComparison.Ordinal));
        Assert.IsFalse(json.Contains("inference-primary", StringComparison.Ordinal));
    }

    [TestMethod]
    public void AIModelService_ResolvesRuntimeSecretOnlyForExplicitProfileBinding()
    {
        var directory = Path.Combine(Path.GetTempPath(), "ncf-aikernel-secret-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var secretStore = new FineTuningSecretStore(directory);
            secretStore.Generate("inference-primary");
            var services = new ServiceCollection();
            services.AddSingleton(secretStore);
            services.Configure<FineTuningInferenceRuntimeOptions>(options =>
            {
                options.Profiles["inference-primary"] = new FineTuningInferenceRuntimeProfile
                {
                    Endpoint = "http://127.0.0.1:8092",
                    SecretAlias = "inference-primary",
                    AllowedTenantIds = [0]
                };
            });
            using var provider = services.BuildServiceProvider();
            var model = new AIModel(
                "deployment",
                "http://127.0.0.1:8092",
                AiPlatform.FastAPI,
                "",
                "",
                "",
                "note",
                0,
                "alias",
                "model",
                ConfigModelType.Chat);
            model.BindRuntimeProfile("inference-primary");

            var service = new AIModelService(null!, provider);
            var dto = new AIModelDto(model);
            Assert.AreEqual("inference-primary", dto.RuntimeProfileAlias);
            Assert.IsTrue(secretStore.TryRead("inference-primary", out var resolvedSecret));
            Assert.IsFalse(string.IsNullOrWhiteSpace(resolvedSecret));
            var directKeys = new FastAPIKeys { ApiKey = resolvedSecret };
            Assert.AreEqual(resolvedSecret, directKeys.ApiKey);
            var setting = service.BuildSenparcAiSetting(dto);

            Assert.IsNotNull(setting.FastAPIKeys);
            Assert.AreEqual("model", setting.FastAPIKeys.ModelName?.Chat);
            Assert.AreEqual("http://127.0.0.1:8092/v1", setting.FastAPIKeys.Endpoint);
            var resolver = typeof(AIModelService).GetMethod(
                "ResolveRuntimeApiKey",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(resolver);
            Assert.AreEqual(resolvedSecret, resolver!.Invoke(service, new object[] { dto }));
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void AIVectorDto_DoesNotSerializeConnectionString_ButReportsConfigurationState()
    {
        var vector = new AIVector(
            "vector",
            "Server=example;Password=secret",
            VectorDBType.Memory,
            "note",
            "alias",
            "vector-model");

        var dto = new AIVectorDto(vector);
        var json = JsonSerializer.Serialize(dto, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.IsFalse(json.Contains("Server=example", StringComparison.Ordinal));
        StringAssert.Contains(json, "\"connectionStringConfigured\":true");
        Assert.AreEqual("Server=example;Password=secret", dto.ConnectionString);
    }

    [TestMethod]
    public void AIVectorUpdate_PreservesExistingConnectionStringWhenRequestOmitsIt()
    {
        var vector = new AIVector(
            "vector",
            "Server=example;Password=secret",
            VectorDBType.Memory,
            "note",
            "alias",
            "vector-model");

        vector.Update(new AIVector_CreateOrEditRequest
        {
            Alias = "updated",
            VectorId = "vector-model",
            Name = "updated",
            ConnectionString = "",
            VectorDBType = VectorDBType.Memory,
            Note = "updated",
            Show = true
        });

        Assert.AreEqual("Server=example;Password=secret", vector.ConnectionString);
        Assert.AreEqual("updated", vector.Name);
    }
}

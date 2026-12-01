using System.Text.Json;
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

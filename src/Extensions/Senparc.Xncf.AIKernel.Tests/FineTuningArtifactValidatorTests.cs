using System.IO.Compression;
using System.Text;
using System.Text.Json;
using Senparc.Xncf.AIKernel.Domain.Services;

namespace Senparc.Xncf.AIKernel.Tests;

[TestClass]
public class FineTuningArtifactValidatorTests
{
    [TestMethod]
    public void ValidManifestAndAdapterArchiveIsPublishable()
    {
        var result = Validate(archive =>
        {
            Add(archive, "manifest.json",
                """{"baseModelId":"base-model","baseModelFingerprint":"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa","runtimeKind":"lora-adapter"}""");
            Add(archive, "adapter/adapter_model.safetensors", "weights");
        });

        Assert.IsTrue(result.IsValid);
        Assert.IsTrue(result.IsPublishable);
        Assert.AreEqual("base-model", result.BaseModelId);
        Assert.AreEqual(new string('a', 64), result.BaseModelFingerprint);
        Assert.AreEqual("lora-adapter", result.RuntimeKind);
    }

    [TestMethod]
    public void RejectsTraversalScriptAndSymbolicLinkLikeEntries()
    {
        var result = Validate(archive =>
        {
            Add(archive, "../escape.txt", "bad");
            Add(archive, "train.py", "bad");
            var entry = archive.CreateEntry("link");
            entry.ExternalAttributes = unchecked((int)0xA0000000);
        });

        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(item => item.Contains("unsafe path", StringComparison.OrdinalIgnoreCase)));
        Assert.IsTrue(result.Errors.Any(item => item.Contains("script", StringComparison.OrdinalIgnoreCase)));
        Assert.IsTrue(result.Errors.Any(item => item.Contains("symbolic link", StringComparison.OrdinalIgnoreCase)));
    }

    [TestMethod]
    public void BaseModelMismatchIsNotAccepted()
    {
        var result = Validate(
            archive => Add(archive, "manifest.json",
                """{"baseModelId":"other","runtimeKind":"merged-model"}"""),
            new FineTuningArtifactValidationRequest(ExpectedBaseModelId: "expected"));

        Assert.IsFalse(result.IsValid);
        Assert.IsFalse(result.IsPublishable);
        Assert.IsTrue(result.Errors.Any(item => item.Contains("base model", StringComparison.OrdinalIgnoreCase)));
    }

    [TestMethod]
    public void ValidArchiveWithoutProvenanceCannotBePublished()
    {
        var result = Validate(
            archive => Add(archive, "manifest.json", """{"trainingRows":2}"""));

        Assert.IsTrue(result.IsValid);
        Assert.IsFalse(result.IsPublishable);
        Assert.IsTrue(result.Warnings.Any(item => item.Contains("provenance", StringComparison.OrdinalIgnoreCase)));
    }

    [TestMethod]
    public void ManifestSecretFieldsAreRejected()
    {
        var result = Validate(
            archive => Add(archive, "manifest.json",
                """{"baseModelId":"base","runtimeKind":"lora","apiKey":"should-not-exist"}"""));

        Assert.IsFalse(result.IsValid);
        Assert.IsTrue(result.Errors.Any(item => item.Contains("secret", StringComparison.OrdinalIgnoreCase)));
    }

    private static FineTuningArtifactValidationResult Validate(
        Action<ZipArchive> populate,
        FineTuningArtifactValidationRequest? request = null)
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            populate(archive);
        }
        stream.Position = 0;
        return new FineTuningArtifactValidator().Validate(
            stream,
            request ?? new FineTuningArtifactValidationRequest());
    }

    private static void Add(ZipArchive archive, string path, string content)
    {
        using var writer = new StreamWriter(archive.CreateEntry(path).Open(), Encoding.UTF8);
        writer.Write(content);
    }
}

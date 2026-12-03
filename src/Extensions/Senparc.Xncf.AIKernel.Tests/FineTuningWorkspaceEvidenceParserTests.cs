using Senparc.Xncf.AIKernel.Domain.Services;

namespace Senparc.Xncf.AIKernel.Tests;

[TestClass]
public class FineTuningWorkspaceEvidenceParserTests
{
    [TestMethod]
    public void ParsesPromptCompletionRowsWithoutApprovingTheLabel()
    {
        var parsed = FineTuningWorkspaceEvidenceParser.TryParse(
            """{"prompt":"Question","completion":"Answer"}""",
            out var evidence);

        Assert.IsTrue(parsed);
        Assert.AreEqual("Question", evidence!.UserContent);
        Assert.AreEqual("Answer", evidence.AssistantContent);
    }

    [TestMethod]
    public void ParsesMessagesRowsAndPreservesSystemContent()
    {
        var parsed = FineTuningWorkspaceEvidenceParser.TryParse(
            """{"messages":[{"role":"system","content":"Rules"},{"role":"user","content":"Question"},{"role":"assistant","content":"Answer"}]}""",
            out var evidence);

        Assert.IsTrue(parsed);
        Assert.AreEqual("Rules", evidence!.SystemContent);
        Assert.AreEqual("Question", evidence.UserContent);
        Assert.AreEqual("Answer", evidence.AssistantContent);
    }

    [TestMethod]
    public void RejectsMalformedOrUnsupportedRows()
    {
        Assert.IsFalse(FineTuningWorkspaceEvidenceParser.TryParse("{bad", out _));
        Assert.IsFalse(FineTuningWorkspaceEvidenceParser.TryParse(
            """{"messages":[{"role":"user","content":"Only user"}]}""", out _));
        Assert.IsFalse(FineTuningWorkspaceEvidenceParser.TryParse(
            """{"prompt":"Question","label":"Not completion"}""", out _));
    }
}

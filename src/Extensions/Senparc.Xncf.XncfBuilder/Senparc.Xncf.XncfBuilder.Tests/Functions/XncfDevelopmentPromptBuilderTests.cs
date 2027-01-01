using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.XncfBuilder.Domain.Services.Development;

namespace Senparc.Xncf.XncfBuilder.Tests.Functions;

[TestClass]
public sealed class XncfDevelopmentPromptBuilderTests
{
    [TestMethod]
    public void Build_ShouldIncludeCurrentProviderAndNonPromptEnforceableConstraints()
    {
        var prompt = XncfDevelopmentPromptBuilder.Build("Demo.Xncf.Sample", "PostgreSQL");

        StringAssert.Contains(prompt, "Demo.Xncf.Sample");
        StringAssert.Contains(prompt, "PostgreSQL");
        StringAssert.Contains(prompt, "dotnet ef migrations add");
        StringAssert.Contains(prompt, ".resx");
        StringAssert.Contains(prompt, "Abstractions");
        StringAssert.Contains(prompt, "administrator approval");
    }

    [TestMethod]
    public void Build_ShouldRejectMissingRuntimeConstraints()
    {
        Assert.ThrowsException<ArgumentException>(() =>
            XncfDevelopmentPromptBuilder.Build("Demo.Xncf.Sample", ""));
    }
}

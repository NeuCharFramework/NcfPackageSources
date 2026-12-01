using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.XncfBuilder;
using Senparc.Xncf.XncfBuilder.Domain.Services.Development;

namespace Senparc.Xncf.XncfBuilder.Tests.Functions;

[TestClass]
public class XncfDevelopmentChangeSetBindingTests
{
    [TestMethod]
    public void DevelopmentJobContracts_ExposeRequiredChangeSetBinding()
    {
        var entityProperty = typeof(XncfDevelopmentJob)
            .GetProperty(nameof(XncfDevelopmentJob.ChangeSetId));
        Assert.IsNotNull(entityProperty);
        Assert.AreEqual(typeof(string), entityProperty.PropertyType);
        Assert.IsNotNull(entityProperty.GetCustomAttribute<RequiredAttribute>());

        Assert.IsNotNull(typeof(XncfDevelopmentJobSnapshot)
            .GetProperty(nameof(XncfDevelopmentJobSnapshot.ChangeSetId)));
        Assert.IsNotNull(typeof(XncfDevelopmentJobInfo)
            .GetProperty(nameof(XncfDevelopmentJobInfo.ChangeSetId)));
        Assert.IsNotNull(typeof(XncfDevelopmentJob)
            .GetProperty(nameof(XncfDevelopmentJob.ReviewArtifactJson)));
        Assert.IsNotNull(typeof(XncfDevelopmentJobSnapshot)
            .GetProperty(nameof(XncfDevelopmentJobSnapshot.ReviewArtifactJson)));
        Assert.IsNotNull(typeof(XncfDevelopmentJobInfo)
            .GetProperty(nameof(XncfDevelopmentJobInfo.ReviewArtifactJson)));
    }
}

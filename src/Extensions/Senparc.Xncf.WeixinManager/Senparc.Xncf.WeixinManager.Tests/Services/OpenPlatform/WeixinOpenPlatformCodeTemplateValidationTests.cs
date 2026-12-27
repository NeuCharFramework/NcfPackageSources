using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Weixin.Open.WxaAPIs;
using Senparc.Xncf.WeixinManager.Domain.Services.OpenPlatform;
using System;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Tests.Services.OpenPlatform;

[TestClass]
public class WeixinOpenPlatformCodeTemplateValidationTests
{
    [TestMethod]
    public void TemplateIdsMustBePositive()
    {
        Assert.AreEqual(
            17,
            WeixinOpenPlatformCodeTemplateValidation.RequirePositiveId(17, "draftId"));
        Assert.ThrowsException<InvalidOperationException>(() =>
            WeixinOpenPlatformCodeTemplateValidation.RequirePositiveId(0, "draftId"));
        Assert.ThrowsException<InvalidOperationException>(() =>
            WeixinOpenPlatformCodeTemplateValidation.RequirePositiveId(-1, "templateId"));
    }

    [TestMethod]
    public void DeleteRequiresExactTemplateIdConfirmation()
    {
        Assert.AreEqual(
            42,
            WeixinOpenPlatformCodeTemplateValidation.RequireDeleteConfirmation(42, " 42 "));
        Assert.ThrowsException<InvalidOperationException>(() =>
            WeixinOpenPlatformCodeTemplateValidation.RequireDeleteConfirmation(42, "41"));
        Assert.ThrowsException<InvalidOperationException>(() =>
            WeixinOpenPlatformCodeTemplateValidation.RequireDeleteConfirmation(42, null));
    }

    [TestMethod]
    public void InstalledSdkExposesAsyncCodeTemplateOperations()
    {
        Assert.IsNotNull(typeof(CodeTemplateApi).GetMethod(
            nameof(CodeTemplateApi.GetTemplateDraftListAsync),
            new[] { typeof(string), typeof(int) }));
        Assert.IsNotNull(typeof(CodeTemplateApi).GetMethod(
            nameof(CodeTemplateApi.GetTemplateListAsync),
            new[] { typeof(string), typeof(int) }));
        Assert.IsNotNull(typeof(CodeTemplateApi).GetMethod(
            nameof(CodeTemplateApi.AddToTemplateAsync),
            new[] { typeof(string), typeof(int), typeof(int) }));
        Assert.IsNotNull(typeof(CodeTemplateApi).GetMethod(
            nameof(CodeTemplateApi.DeleteTemplateAsync),
            new[] { typeof(string), typeof(int), typeof(int) }));
        Assert.AreEqual(
            typeof(Task<GetTemplateDraftListResultJson>),
            typeof(CodeTemplateApi).GetMethod(
                nameof(CodeTemplateApi.GetTemplateDraftListAsync),
                new[] { typeof(string), typeof(int) }).ReturnType);
    }
}

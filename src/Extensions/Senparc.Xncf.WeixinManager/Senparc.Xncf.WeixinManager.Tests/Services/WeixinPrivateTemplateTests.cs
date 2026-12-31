/*----------------------------------------------------------------
    Copyright (C) 2026 Senparc
    File name: WeixinPrivateTemplateTests.cs
    File description: Offline checks for the official account private template picker.
    Created by: Senparc - 20261231
----------------------------------------------------------------*/

using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json;
using Senparc.Weixin.MP.AdvancedAPIs.TemplateMessage;
using Senparc.Xncf.WeixinManager.Domain.Services;

namespace Senparc.Xncf.WeixinManager.Tests.Services;

[TestClass]
public class WeixinPrivateTemplateTests
{
    [TestMethod]
    public void PickerExcludesExamplesContentAndDuplicateOrMissingIds()
    {
        var response = JsonConvert.DeserializeObject<GetPrivateTemplateJsonResult>("""
            {"template_list":[{"template_id":"T1","title":"Reminder","content":"private","example":"private"},
                              {"template_id":"T1"},{"title":"missing"}]}
            """);
        var templates = WeixinOfficialAccountGateway.ProjectTemplates(response);
        Assert.AreEqual(1, templates.Length);
        Assert.AreEqual("T1", templates[0].TemplateId);
        Assert.AreEqual("Reminder", templates[0].Title);
        Assert.IsFalse(JsonConvert.SerializeObject(templates).Contains("private"));
    }

    [TestMethod]
    public void ProviderFailureDoesNotBecomeEmptySuccessOrExposeErrorText()
    {
        var response = JsonConvert.DeserializeObject<GetPrivateTemplateJsonResult>("""
            {"errcode":40001,"errmsg":"sensitive-url","template_list":[]}
            """);
        var error = Assert.ThrowsException<InvalidOperationException>(() =>
            WeixinOfficialAccountGateway.ProjectTemplates(response));
        Assert.IsFalse(error.Message.Contains("sensitive-url"));
    }
}

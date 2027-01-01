/*----------------------------------------------------------------
    Copyright (C) 2027 Senparc
    File name: WeixinPrivateTemplateTests.cs
    File description: Offline checks for the official account private template picker.
    Created by: Senparc - 20261231
----------------------------------------------------------------*/

using System;
using System.Linq;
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
        Assert.AreEqual(0, templates[0].Fields.Count);
        Assert.IsFalse(JsonConvert.SerializeObject(templates).Contains("private"));
    }

    [TestMethod]
    public void PickerExtractsPlaceholderKeysAndLabelsWithoutExampleText()
    {
        var response = JsonConvert.DeserializeObject<GetPrivateTemplateJsonResult>("""
            {"template_list":[{"template_id":"T2","title":"培训测试",
              "content":"{{first.DATA}}\nTime：{{keyword1.DATA}}\nHost：{{keyword2.DATA}}\n{{remark.DATA}}",
              "example":"secret-example"}]}
            """);
        var templates = WeixinOfficialAccountGateway.ProjectTemplates(response);
        Assert.AreEqual(4, templates[0].Fields.Count);
        Assert.AreEqual("first", templates[0].Fields[0].Key);
        Assert.AreEqual("keyword1", templates[0].Fields[1].Key);
        Assert.AreEqual("Time", templates[0].Fields[1].Label);
        Assert.AreEqual("remark", templates[0].Fields[3].Key);
        Assert.IsFalse(JsonConvert.SerializeObject(templates).Contains("secret-example"));
    }

    [TestMethod]
    public void PickerExtractsSingleLineOfficialAccountPlaceholders()
    {
        var response = JsonConvert.DeserializeObject<GetPrivateTemplateJsonResult>("""
            {"template_list":[{"template_id":"T3","title":"培训测试",
              "content":"{{first.DATA}} Time：{{keyword1.DATA}} Host：{{keyword2.DATA}} Service：{{keyword3.DATA}} Status：{{keyword4.DATA}} Message：{{keyword5.DATA}} {{remark.DATA}}",
              "example":"secret-example"}]}
            """);
        var templates = WeixinOfficialAccountGateway.ProjectTemplates(response);
        CollectionAssert.AreEqual(
            new[] { "first", "keyword1", "keyword2", "keyword3", "keyword4", "keyword5", "remark" },
            templates[0].Fields.Select(field => field.Key).ToArray());
        Assert.AreEqual("Time", templates[0].Fields[1].Label);
        Assert.AreEqual("Host", templates[0].Fields[2].Label);
        Assert.AreEqual("remark", templates[0].Fields[6].Label);
        Assert.IsFalse(JsonConvert.SerializeObject(templates).Contains("secret-example"));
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

using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Weixin;
using Senparc.Weixin.Entities;
using Senparc.Weixin.Work.AdvancedAPIs.CustomerTag;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Tests.Services;

[TestClass]
public class WeixinWorkCustomerTagServiceTests
{
    [TestMethod]
    public async Task ListMapsCustomerTagsAndAuditsSuccess()
    {
        var api = new FakeCustomerTagApi
        {
            ListResult = new GetCorpTagListResult
            {
                errcode = (ReturnCode_Work)0,
                tag_group = new List<CorpTagGroup>
                {
                    new()
                    {
                        group_id = "group-1",
                        group_name = "客户阶段",
                        tag = new List<CorpTag>
                        {
                            new() { id = "tag-1", name = "新客户" },
                            new() { id = "deleted", name = "已删除", deleted = true }
                        }
                    }
                }
            }
        };
        var audit = new FakeCustomerTagAuditSink();
        var service = CreateService(api, audit);

        var result = await service.ListAsync(12, "operator");

        Assert.AreEqual(1, result.Groups.Count);
        Assert.AreEqual("客户阶段", result.Groups[0].GroupName);
        Assert.AreEqual("tag-1", result.Groups[0].Tags[0].Id);
        Assert.AreEqual(1, audit.Records.Count);
        Assert.IsTrue(audit.Records[0].Success);
        Assert.AreEqual("work-weixin.customer-tag.list", audit.Records[0].Action);
        Assert.AreEqual("access-token", api.LastAccessToken);
    }

    [TestMethod]
    public async Task MarkTrimsAndDeduplicatesTagsBeforeCallingSdk()
    {
        var api = new FakeCustomerTagApi();
        var audit = new FakeCustomerTagAuditSink();
        var service = CreateService(api, audit);

        var result = await service.MarkTagsAsync(
            12,
            " owner-1 ",
            " external-1 ",
            new[] { " tag-1 ", "tag-1", "" },
            new[] { "tag-2" },
            "operator");

        Assert.AreEqual("owner-1", result.OwnerUserId);
        Assert.AreEqual("external-1", result.ExternalUserId);
        CollectionAssert.AreEqual(new[] { "tag-1" }, api.LastRequest.add_tag);
        CollectionAssert.AreEqual(new[] { "tag-2" }, api.LastRequest.remove_tag);
        Assert.IsTrue(audit.Records.Single().Success);
        Assert.AreEqual("work-weixin.customer-tag.mark", audit.Records.Single().Action);
    }

    [TestMethod]
    public async Task CreateBuildsGroupAndTagsAndAuditsSuccess()
    {
        var api = new FakeCustomerTagApi
        {
            CreateResult = new AddCorpCustomerTagResult
            {
                errcode = (ReturnCode_Work)0,
                tag_group = new CorpTagGroup
                {
                    group_id = "group-1",
                    group_name = "客户阶段",
                    tag = new List<CorpTag>
                    {
                        new() { id = "tag-1", name = "新客户" }
                    }
                }
            }
        };
        var audit = new FakeCustomerTagAuditSink();
        var service = CreateService(api, audit);

        var result = await service.CreateAsync(
            12,
            null,
            " 客户阶段 ",
            new[] { " 新客户 ", "新客户" },
            3,
            5,
            "operator");

        Assert.AreEqual("group-1", result.Group.GroupId);
        Assert.AreEqual("客户阶段", api.LastCreateRequest.group_name);
        Assert.AreEqual(1, api.LastCreateRequest.tag.Count);
        Assert.AreEqual("新客户", api.LastCreateRequest.tag[0].name);
        Assert.AreEqual(3L, api.LastCreateRequest.order);
        Assert.AreEqual(5L, api.LastCreateRequest.tag[0].order);
        Assert.IsTrue(audit.Records.Single().Success);
        Assert.AreEqual("work-weixin.customer-tag.create", audit.Records.Single().Action);
    }

    [TestMethod]
    public async Task UpdateUsesInstalledEditCustomerTagApi()
    {
        var api = new FakeCustomerTagApi();
        var audit = new FakeCustomerTagAuditSink();
        var service = CreateService(api, audit);

        var result = await service.UpdateAsync(
            12, "tag-1", "重点客户", 7, "operator");

        Assert.AreEqual("tag-1", result.Id);
        Assert.AreEqual("tag-1", api.LastUpdateRequest.id);
        Assert.AreEqual("重点客户", api.LastUpdateRequest.name);
        Assert.AreEqual(7, api.LastUpdateRequest.order);
        Assert.AreEqual("work-weixin.customer-tag.update", audit.Records.Single().Action);
    }

    [TestMethod]
    public async Task DeleteRequiresConfirmationAndUsesTagOrGroupIds()
    {
        var api = new FakeCustomerTagApi();
        var audit = new FakeCustomerTagAuditSink();
        var service = CreateService(api, audit);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.DeleteAsync(
                12, new[] { "tag-1" }, null, false, "operator"));
        Assert.IsNull(api.LastDeleteRequest);
        Assert.IsFalse(audit.Records.Single().Success);

        audit.Records.Clear();
        var result = await service.DeleteAsync(
            12, new[] { " tag-1 ", "tag-1" }, new[] { "group-1" }, true, "operator");

        CollectionAssert.AreEqual(new[] { "tag-1" }, result.TagIds.ToArray());
        CollectionAssert.AreEqual(new[] { "group-1" }, result.GroupIds.ToArray());
        CollectionAssert.AreEqual(new[] { "tag-1" }, api.LastDeleteRequest.tag_id);
        CollectionAssert.AreEqual(new[] { "group-1" }, api.LastDeleteRequest.group_id);
        Assert.IsTrue(audit.Records.Single().Success);
        Assert.AreEqual("work-weixin.customer-tag.delete", audit.Records.Single().Action);
    }

    [TestMethod]
    public async Task DeleteSdkErrorIsAuditedAsFailure()
    {
        var api = new FakeCustomerTagApi
        {
            DeleteResult = new WorkJsonResult
            {
                errcode = (ReturnCode_Work)48001,
                errmsg = "api unauthorized"
            }
        };
        var audit = new FakeCustomerTagAuditSink();
        var service = CreateService(api, audit);

        var exception = await Assert.ThrowsExceptionAsync<WeixinWorkCustomerTagException>(
            () => service.DeleteAsync(
                12, new[] { "tag-1" }, null, true, "operator"));

        Assert.AreEqual(48001, exception.ErrorCode);
        Assert.IsFalse(audit.Records.Single().Success);
        Assert.AreEqual("48001", audit.Records.Single().ErrorCode);
    }

    [TestMethod]
    public async Task SdkErrorIsNotReportedAsSuccessfulMutation()
    {
        var api = new FakeCustomerTagApi
        {
            MarkResult = new WorkJsonResult
            {
                errcode = (ReturnCode_Work)48001,
                errmsg = "api unauthorized"
            }
        };
        var audit = new FakeCustomerTagAuditSink();
        var service = CreateService(api, audit);

        var exception = await Assert.ThrowsExceptionAsync<WeixinWorkCustomerTagException>(
            () => service.MarkTagsAsync(
                12, "owner-1", "external-1", new[] { "tag-1" }, null, "operator"));

        Assert.AreEqual(48001, exception.ErrorCode);
        Assert.IsFalse(audit.Records.Single().Success);
        Assert.AreEqual("48001", audit.Records.Single().ErrorCode);
    }

    [TestMethod]
    public async Task DisabledAccountIsRejectedAndAuditedWithoutCallingSdk()
    {
        var api = new FakeCustomerTagApi();
        var audit = new FakeCustomerTagAuditSink();
        var accounts = new FakeCustomerTagAccountProvider();
        accounts.SetEnabled(false);
        var service = new WeixinWorkCustomerTagService(accounts, api, audit);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.MarkTagsAsync(
                12, "owner-1", "external-1", new[] { "tag-1" }, null, "operator"));

        Assert.IsNull(api.LastRequest);
        Assert.AreEqual(1, audit.Records.Count);
        Assert.IsFalse(audit.Records.Single().Success);
        Assert.AreEqual("InvalidOperationException", audit.Records.Single().ErrorCode);
    }

    [TestMethod]
    public async Task AuditDetailDoesNotContainAccessToken()
    {
        var api = new FakeCustomerTagApi();
        var audit = new FakeCustomerTagAuditSink();
        var service = CreateService(api, audit);

        await service.MarkTagsAsync(
            12, "owner-1", "external-1", new[] { "tag-1" }, null, "operator");

        Assert.IsFalse(audit.Records.Single().Detail.Contains("access-token"));
    }

    [TestMethod]
    public void MutationRejectsOverlappingOrEmptySelections()
    {
        Assert.ThrowsException<ArgumentException>(() =>
            WeixinWorkCustomerTagValidation.ValidateMutation(
                new[] { "tag-1" }, new[] { "tag-1" }));
        Assert.ThrowsException<ArgumentException>(() =>
            WeixinWorkCustomerTagValidation.ValidateMutation(
                Array.Empty<string>(), Array.Empty<string>()));
    }

    [TestMethod]
    public void CreateValidationRequiresTagAndBoundedNames()
    {
        Assert.ThrowsException<ArgumentException>(() =>
            WeixinWorkCustomerTagValidation.NormalizeTagNames(Array.Empty<string>()));
        Assert.ThrowsException<ArgumentException>(() =>
            WeixinWorkCustomerTagValidation.NormalizeName(
                new string('x', 31), "标签名称"));
        Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
            WeixinWorkCustomerTagValidation.NormalizeOrder(-1, "排序"));
    }

    private static WeixinWorkCustomerTagService CreateService(
        FakeCustomerTagApi api,
        FakeCustomerTagAuditSink audit)
        => new(
            new FakeCustomerTagAccountProvider(),
            api,
            audit);

    private sealed class FakeCustomerTagAccountProvider
        : IWeixinWorkCustomerTagAccountProvider
    {
        private readonly WeixinPlatformAccount _account;

        public FakeCustomerTagAccountProvider()
        {
            _account = WeixinPlatformAccount.Create("Test Work", PlatformType.Work);
            _account.Id = 12;
        }

        public Task<WeixinPlatformAccount> GetAsync(int accountId)
            => Task.FromResult(accountId == _account.Id ? _account : null);

        public Task<string> GetAccessTokenAsync(WeixinPlatformAccount account)
            => Task.FromResult("access-token");

        public void SetEnabled(bool enabled) => _account.SetEnabled(enabled);
    }

    private sealed class FakeCustomerTagApi : IWeixinWorkCustomerTagApiClient
    {
        public string LastAccessToken { get; private set; }
        public CorpTagGroup LastCreateRequest { get; private set; }
        public EditCorpCustomerTagRequest LastUpdateRequest { get; private set; }
        public DeleteCorpCustomerTagRequest LastDeleteRequest { get; private set; }
        public ExternalContactMarkTagRequest LastRequest { get; private set; }

        public GetCorpTagListResult ListResult { get; set; } =
            new() { errcode = (ReturnCode_Work)0, tag_group = new List<CorpTagGroup>() };

        public AddCorpCustomerTagResult CreateResult { get; set; } =
            new()
            {
                errcode = (ReturnCode_Work)0,
                tag_group = new CorpTagGroup
                {
                    group_id = "created-group",
                    group_name = "created",
                    tag = new List<CorpTag>()
                }
            };

        public WorkJsonResult UpdateResult { get; set; } =
            new() { errcode = (ReturnCode_Work)0 };

        public WorkJsonResult DeleteResult { get; set; } =
            new() { errcode = (ReturnCode_Work)0 };

        public WorkJsonResult MarkResult { get; set; } =
            new() { errcode = (ReturnCode_Work)0 };

        public Task<GetCorpTagListResult> GetCustomerTagListAsync(
            string accessToken,
            int timeOut)
        {
            LastAccessToken = accessToken;
            return Task.FromResult(ListResult);
        }

        public Task<AddCorpCustomerTagResult> AddCustomerTagAsync(
            string accessToken,
            CorpTagGroup request,
            int timeOut)
        {
            LastAccessToken = accessToken;
            LastCreateRequest = request;
            return Task.FromResult(CreateResult);
        }

        public Task<WorkJsonResult> EditCustomerTagAsync(
            string accessToken,
            EditCorpCustomerTagRequest request,
            int timeOut)
        {
            LastAccessToken = accessToken;
            LastUpdateRequest = request;
            return Task.FromResult(UpdateResult);
        }

        public Task<WorkJsonResult> DeleteCustomerTagAsync(
            string accessToken,
            DeleteCorpCustomerTagRequest request,
            int timeOut)
        {
            LastAccessToken = accessToken;
            LastDeleteRequest = request;
            return Task.FromResult(DeleteResult);
        }

        public Task<WorkJsonResult> MarkTagsAsync(
            string accessToken,
            ExternalContactMarkTagRequest request,
            int timeOut)
        {
            LastAccessToken = accessToken;
            LastRequest = request;
            return Task.FromResult(MarkResult);
        }
    }

    private sealed class FakeCustomerTagAuditSink : IWeixinWorkCustomerTagAuditSink
    {
        public List<AuditRecord> Records { get; } = new();

        public Task RecordAsync(
            int accountId,
            PlatformType platformType,
            string operatorName,
            string action,
            bool success,
            string detail,
            string errorCode)
        {
            Records.Add(new AuditRecord(action, success, detail, errorCode));
            return Task.CompletedTask;
        }
    }

    private sealed record AuditRecord(
        string Action,
        bool Success,
        string Detail,
        string ErrorCode);
}

/*----------------------------------------------------------------
    Copyright (C) 2026 Senparc
    File name: WeixinWorkMeetingServiceTests.cs
    File description: Offline checks for WeCom meeting and meeting-room workflows.
    Created by: Senparc - 20261231
----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Weixin;
using Senparc.Weixin.Work.AdvancedAPIs.MeetingRoom;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Services;

namespace Senparc.Xncf.WeixinManager.Tests.Services;

[TestClass]
public class WeixinWorkMeetingServiceTests
{
    [TestMethod]
    public async Task WriteOperationsRequireConfirmationAndEnabledWorkAccount()
    {
        var audit = new FakeMeetingAuditSink();
        var accounts = new FakeMeetingAccountProvider();
        var service = new FakeMeetingService(accounts, audit);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.ExecuteAsync(new WeixinWorkMeetingRequest
            {
                AccountId = 12,
                Action = "deleteRoom",
                RoomId = "8"
            }, "admin"));
        Assert.AreEqual(0, service.Invokes);

        accounts.Account.SetEnabled(false);
        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.ExecuteAsync(new WeixinWorkMeetingRequest
            {
                AccountId = 12,
                Action = "rooms"
            }, "admin"));
        Assert.IsTrue(audit.Records.All(record => record.Success == false));
    }

    [TestMethod]
    public async Task RoomsQueryReturnsMaskedSafeProjection()
    {
        var audit = new FakeMeetingAuditSink();
        var service = new FakeMeetingService(new FakeMeetingAccountProvider(), audit)
        {
            Rooms = new GetMeetingRoomListResult
            {
                errcode = 0,
                meetingroom_list = new List<MeetingRoomInfo>
                {
                    new() { meetingroom_id = 8, name = "Board", city = "Shanghai", capacity = 12 }
                }
            }
        };

        var page = await service.ExecuteAsync(new WeixinWorkMeetingRequest
        {
            AccountId = 12,
            Action = "rooms"
        }, "admin");

        Assert.AreEqual(1, service.Invokes);
        var json = System.Text.Json.JsonSerializer.Serialize(page.Rows);
        StringAssert.Contains(json, "Board");
        StringAssert.Contains(json, "\"roomId\":\"8\"");
        Assert.IsTrue(audit.Records.Single().Success);
        Assert.AreEqual("work-weixin.meeting.rooms", audit.Records.Single().Action);
    }

    private sealed class FakeMeetingService : WeixinWorkMeetingService
    {
        public FakeMeetingService(
            IWeixinWorkCustomerTagAccountProvider accounts,
            IWeixinWorkCustomerTagAuditSink audit)
            : base(accounts, audit)
        {
        }

        public int Invokes { get; private set; }
        public GetMeetingRoomListResult Rooms { get; set; } = new() { errcode = 0 };

        protected override Task<TResult> InvokeAsync<TRequest, TResult>(
            string token, TRequest request, Func<string, TRequest, int, Task<TResult>> sdk)
        {
            Invokes++;
            if (typeof(TResult) == typeof(GetMeetingRoomListResult))
            {
                return Task.FromResult((TResult)(object)Rooms);
            }

            throw new InvalidOperationException("unexpected sdk call");
        }
    }

    private sealed class FakeMeetingAccountProvider : IWeixinWorkCustomerTagAccountProvider
    {
        public FakeMeetingAccountProvider()
        {
            Account = WeixinPlatformAccount.Create("Test Work", PlatformType.Work);
            Account.Id = 12;
        }

        public WeixinPlatformAccount Account { get; }

        public Task<WeixinPlatformAccount> GetAsync(int accountId)
            => Task.FromResult(accountId == Account.Id ? Account : null);

        public Task<string> GetAccessTokenAsync(WeixinPlatformAccount account)
            => Task.FromResult("access-token");
    }

    private sealed class FakeMeetingAuditSink : IWeixinWorkCustomerTagAuditSink
    {
        public List<(bool Success, string Action)> Records { get; } = new();

        public Task RecordAsync(int accountId, PlatformType platformType, string operatorName,
            string action, bool success, string detail, string errorCode)
        {
            Records.Add((success, action));
            return Task.CompletedTask;
        }
    }
}

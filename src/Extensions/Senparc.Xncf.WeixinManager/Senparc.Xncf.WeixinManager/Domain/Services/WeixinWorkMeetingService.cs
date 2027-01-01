/*----------------------------------------------------------------
    Copyright (C) 2027 Senparc
    File name: WeixinWorkMeetingService.cs
    File description: Account-scoped WeCom meeting and room operations.
    Created by: Senparc - 20261231

    Modified by: Senparc - 20261231
    Change description: v1.1.2-preview.12 Add account-scoped WeCom meeting and room operations.

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using Senparc.Weixin;
using Senparc.Weixin.Entities;
using Senparc.Weixin.Work.AdvancedAPIs.Meeting;
using Senparc.Weixin.Work.AdvancedAPIs.MeetingRoom;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services;

public sealed class WeixinWorkMeetingRequest
{
    public int AccountId { get; set; }
    public string Action { get; set; }
    public bool Confirmed { get; set; }
    public string UserId { get; set; }
    public string MeetingId { get; set; }
    public string RoomId { get; set; }
    public string BookingId { get; set; }
    public string ScheduleId { get; set; }
    public string Title { get; set; }
    public string Invitees { get; set; }
    public long Start { get; set; }
    public long End { get; set; }
    public string City { get; set; }
    public string Building { get; set; }
    public string Floor { get; set; }
    public int Capacity { get; set; }
    public string Cursor { get; set; }
}

public sealed record WeixinWorkMeetingPage(IEnumerable<object> Rows, string NextCursor = null);

public class WeixinWorkMeetingService(
    IWeixinWorkCustomerTagAccountProvider accounts,
    IWeixinWorkCustomerTagAuditSink audit)
{
    public static bool IsWrite(string action) => action is "create" or "update" or "cancel"
        or "replaceInvitees" or "addRoom" or "updateRoom" or "deleteRoom"
        or "book" or "bookByMeeting" or "bookBySchedule" or "cancelBooking";

    public async Task<WeixinWorkMeetingPage> ExecuteAsync(WeixinWorkMeetingRequest input, string operatorName)
    {
        var action = "work-weixin.meeting.invalid";
        var error = "invalid";
        try
        {
            if (input == null || input.AccountId <= 0 || string.IsNullOrWhiteSpace(operatorName))
                throw new ArgumentException();

            var operation = BuildOperation(input);
            action = "work-weixin.meeting." + input.Action;
            if (IsWrite(input.Action) && !input.Confirmed)
                throw new ArgumentException();

            error = "account";
            var account = await accounts.GetAsync(input.AccountId);
            if (account == null || account.Id != input.AccountId || !account.Enabled || account.PlatformType != PlatformType.Work)
                throw new InvalidOperationException();

            error = "provider";
            var token = await accounts.GetAccessTokenAsync(account);
            if (string.IsNullOrWhiteSpace(token))
                throw new InvalidOperationException();
            var result = await operation(token);
            error = null;
            return result;
        }
        catch (ProviderException ex)
        {
            error = ex.Code;
            throw new InvalidOperationException(WeixinManagerResource.Get("WorkWeixin.MeetingFailed") + " (" + error + ")");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw new InvalidOperationException(WeixinManagerResource.Get(
                error == "invalid" ? "WorkWeixin.MeetingInvalid" : "WorkWeixin.MeetingFailed"));
        }
        finally
        {
            await audit.RecordAsync(input?.AccountId ?? 0, PlatformType.Work, operatorName, action,
                error == null, "WeCom", error);
        }
    }

    private sealed class ProviderException(int code) : Exception
    {
        public string Code { get; } = code.ToString(CultureInfo.InvariantCulture);
    }

    protected virtual Task<TResult> InvokeAsync<TRequest, TResult>(string token, TRequest request,
        Func<string, TRequest, int, Task<TResult>> sdk) where TResult : WorkJsonResult
        => sdk(token, request, 15000);

    private Func<string, Task<WeixinWorkMeetingPage>> BuildOperation(WeixinWorkMeetingRequest input)
    {
        Func<string, Task<WeixinWorkMeetingPage>> Bind<TRequest, TResult>(TRequest request,
            Func<string, TRequest, int, Task<TResult>> sdk,
            Func<TResult, WeixinWorkMeetingPage> project = null) where TResult : WorkJsonResult
            => async token =>
            {
                var response = await InvokeAsync(token, request, sdk);
                if (response == null) throw new InvalidOperationException();
                if ((int)response.errcode != 0) throw new ProviderException((int)response.errcode);
                return project == null ? new([]) : project(response);
            };

        static string Text(string value, int max = 128)
        {
            value = value?.Trim();
            if (string.IsNullOrEmpty(value) || value.Length > max || value.Any(char.IsControl))
                throw new ArgumentException();
            return value;
        }

        static string Id(string value) => Text(value).Any(char.IsWhiteSpace)
            ? throw new ArgumentException() : value.Trim();
        string Meeting() => Id(input.MeetingId);
        string User() => Id(input.UserId);
        long Room() => long.TryParse(input.RoomId, NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0
            ? id : throw new ArgumentException();
        int Capacity() => input.Capacity is > 0 and <= 100000 ? input.Capacity : throw new ArgumentException();
        string[] Members()
        {
            if (string.IsNullOrWhiteSpace(input.Invitees)) return null;
            if (input.Invitees.Length > 13000) throw new ArgumentException();
            var ids = input.Invitees.Split(',', StringSplitOptions.TrimEntries).Select(Id).Distinct().ToArray();
            return ids.Length <= 100 ? ids : throw new ArgumentException();
        }

        var cursor = string.IsNullOrEmpty(input.Cursor) ? null : Text(input.Cursor, 4096);
        if (input.Action is "list" or "create" or "update" or "book" or "bookings")
        {
            var days = input.Action is "list" or "bookings" ? 30 : 1;
            if (input.Start <= 0 || input.End <= input.Start || input.End > 253402300799
                || input.End - input.Start > days * 86400) throw new ArgumentException();
        }
        var duration = (int)(input.End - input.Start);
        return input.Action switch
        {
            "list" => Bind(new GetUserMeetingIdsRequest
            {
                userid = User(), begin_time = input.Start, end_time = input.End, cursor = cursor, limit = 50
            }, MeetingApi.GetUserMeetingIdsAsync, r => new(
                (r.meetingid_list ?? []).Select(meetingId => new { meetingId }).ToArray(), r.next_cursor)),
            "detail" => Bind(new GetMeetingInfoRequest { meetingid = Meeting() }, MeetingApi.GetMeetingInfoAsync,
                r => new([new { meetingId = r.meetingid, r.title, start = r.meeting_start,
                    end = r.meeting_start + r.meeting_duration, r.status }])),
            "create" => Bind(new CreateMeetingRequest
            {
                admin_userid = User(), title = Text(input.Title), meeting_start = input.Start,
                meeting_duration = duration, invitees = Members() is { } ids ? new MeetingInvitees { userid = ids } : null
            }, MeetingApi.CreateMeetingAsync, r => new([new { meetingId = r.meetingid, excess = r.excess_users?.Count ?? 0 }])),
            "update" => Bind(new UpdateMeetingRequest
            {
                meetingid = Meeting(), title = Text(input.Title), meeting_start = input.Start, meeting_duration = duration
            }, MeetingApi.UpdateMeetingAsync, r => new([new { excess = r.excess_users?.Count ?? 0 }])),
            "cancel" => Bind(new CancelMeetingRequest { meetingid = Meeting() }, MeetingApi.CancelMeetingAsync),
            "invitees" => Bind(new GetMeetingInviteesRequest { meetingid = Meeting(), cursor = cursor },
                MeetingApi.GetMeetingInviteesAsync, r => new(
                    (r.invitees ?? []).Select(i => new { member = Mask(i.userid) }).ToArray(), r.next_cursor)),
            "replaceInvitees" => Bind(new SetMeetingInviteesRequest
            {
                meetingid = Meeting(), invitees = (Members() ?? throw new ArgumentException())
                    .Select(id => new MeetingInvitee { userid = id }).ToList()
            }, MeetingApi.SetMeetingInviteesAsync),
            "live" => Bind(new GetMeetingRealtimeAttendeesRequest { meetingid = Meeting(), cursor = cursor, limit = 50 },
                MeetingApi.GetMeetingRealtimeAttendeesAsync, r => new((r.attendees ?? []).Select(i =>
                    new { member = Mask(i.userid), i.role, joined = i.join_time }).ToArray(), r.next_cursor)),
            "attendance" => Bind(new GetMeetingAttendeesRequest { meetingid = Meeting(), cursor = cursor, limit = 50 },
                MeetingApi.GetMeetingAttendeesAsync, r => new((r.attendees ?? []).Select(i =>
                    new { member = Mask(i.userid), i.role, joined = i.join_time, left = i.quit_time }).ToArray(), r.next_cursor)),
            "waiting" => Bind(new GetMeetingWaitingRoomUsersRequest { meetingid = Meeting(), cursor = cursor, limit = 50 },
                MeetingApi.GetCurrentMeetingWaitingRoomUsersAsync, r => new(
                    (r.user_list ?? []).Select(i => new { member = Mask(i.userid) }).ToArray(), r.next_cursor)),
            "waitHistory" => Bind(new GetMeetingWaitingRoomUsersRequest { meetingid = Meeting(), cursor = cursor, limit = 50 },
                MeetingApi.GetMeetingWaitingRoomUsersAsync, r => new((r.user_list ?? []).Select(i =>
                    new { member = Mask(i.userid), joined = i.join_time, left = i.quit_time }).ToArray(), r.next_cursor)),
            "quality" => Bind(new GetMeetingQualityRequest { meetingid = Meeting() }, MeetingApi.GetMeetingQualityAsync,
                r => new([new { r.quality, r.audio_quality, r.video_quality, r.screen_share_quality, r.network_quality }])),
            "rooms" => Bind(new GetMeetingRoomListRequest(), MeetingRoomApi.GetMeetingRoomListAsync,
                r => new((r.meetingroom_list ?? []).Select(i => new
                {
                    roomId = RoomKey(i.meetingroom_id), title = i.name, i.city, i.building, i.floor, i.capacity, i.need_approval
                }).ToArray())),
            "addRoom" => Bind(new AddMeetingRoomRequest
            {
                name = Text(input.Title, 30), city = Text(input.City, 30), building = Text(input.Building, 30),
                floor = Text(input.Floor, 30), capacity = Capacity()
            }, MeetingRoomApi.AddMeetingRoomAsync, r => new([new { roomId = RoomKey(r.meetingroom_id) }])),
            "updateRoom" => Bind(new UpdateMeetingRoomRequest
            {
                meetingroom_id = Room(), name = Text(input.Title, 30), city = Text(input.City, 30),
                building = Text(input.Building, 30), floor = Text(input.Floor, 30), capacity = Capacity()
            }, MeetingRoomApi.UpdateMeetingRoomAsync),
            "deleteRoom" => Bind(new DeleteMeetingRoomRequest { meetingroom_id = Room() }, MeetingRoomApi.DeleteMeetingRoomAsync),
            "bookings" => Bind(new GetMeetingRoomBookingInfoRequest
            {
                meetingroom_id = Room(), start_time = input.Start, end_time = input.End
            }, MeetingRoomApi.GetMeetingRoomBookingInfoAsync, r => new((r.booking_list ?? [])
                .SelectMany(i => (i.schedule ?? []).Select(s => Booking(i.meetingroom_id, s))).ToArray())),
            "bookingByMeeting" => Bind(new GetMeetingRoomBookingInfoByMeetingIdRequest
            {
                meetingroom_id = Room(), meeting_id = Meeting()
            }, MeetingRoomApi.GetMeetingRoomBookingInfoByMeetingIdAsync,
                r => new(r.schedule == null ? [] : [Booking(r.meetingroom_id, r.schedule)])),
            "bookingDetail" => Bind(new GetMeetingRoomBookingDetailRequest
            {
                meetingroom_id = Room(), booking_id = Id(input.BookingId)
            }, MeetingRoomApi.GetMeetingRoomBookingDetailAsync,
                r => new(r.schedule == null ? [] : [Booking(r.meetingroom_id, r.schedule)])),
            "book" => Bind(new BookMeetingRoomRequest
            {
                meetingroom_id = Room(), booker = User(), attendees = Members(), subject = Text(input.Title),
                start_time = input.Start, end_time = input.End
            }, MeetingRoomApi.BookMeetingRoomAsync, r => new([new { bookingId = r.booking_id, scheduleId = r.schedule_id }])),
            "bookByMeeting" => Bind(new BookMeetingRoomByMeetingRequest
            {
                meetingroom_id = Room(), meetingid = Meeting(), booker = User()
            }, MeetingRoomApi.BookMeetingRoomByMeetingAsync, Recurring),
            "bookBySchedule" => Bind(new BookMeetingRoomByScheduleRequest
            {
                meetingroom_id = Room(), schedule_id = Id(input.ScheduleId), booker = User()
            }, MeetingRoomApi.BookMeetingRoomByScheduleAsync, Recurring),
            "cancelBooking" => Bind(new CancelMeetingRoomBookingRequest
            {
                booking_id = Id(input.BookingId), keep_schedule = 1
            }, MeetingRoomApi.CancelMeetingRoomBookingAsync),
            _ => throw new ArgumentException()
        };
    }

    private static string Mask(string id) => id?.Length > 4 ? id[..2] + "***" + id[^1] : "***";
    private static string RoomKey(long id) => id.ToString(CultureInfo.InvariantCulture);
    private static object Booking(long roomId, MeetingRoomBookingSchedule item) => new
    {
        roomId = RoomKey(roomId), bookingId = item.booking_id, meetingId = item.meeting_id,
        scheduleId = item.schedule_id, start = item.start_time, end = item.end_time,
        member = Mask(item.booker), item.status
    };
    private static WeixinWorkMeetingPage Recurring(BookMeetingRoomForRecurringResult result)
        => new([new { bookingId = result.booking_id, conflicts = result.conflict_date ?? [] }]);
}

/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Index.cshtml.cs
    File description: Index.cshtml related implementation

    Created by: Senparc - 20250712

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20260731
    Change description: v0.24.0-preview5 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.25.1 Localized Weixin account and administration surfaces

    Modified by: Senparc - 20261127
    Change description: v0.25.1.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Senparc.CO2NET.Trace;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Service;
using Senparc.Ncf.Utility;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using Senparc.Xncf.WeixinManager.Domain.Services;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.WeixinManager
{
    public class WeixinUser_IndexModel : BaseAdminWeixinManagerModel
    {
        public IReadOnlyList<Domain.Models.DatabaseModel.MpAccount> Accounts { get; private set; }
        public int SelectedMpAccountId { get; private set; }

        private readonly ServiceBase<Domain.Models.DatabaseModel.MpAccount> _mpAccountService;
        private readonly ServiceBase<Domain.Models.DatabaseModel.WeixinUser> _weixinUserService;
        private readonly ServiceBase<UserTag> _userTagService;
        private readonly ServiceBase<UserTag_WeixinUser> _userTagUserService;
        private readonly WeixinOfficialAccountGateway _gateway;
        private readonly WeixinAuditLogService _audit;
        private readonly WeixinUserBlacklistService _blacklist;

        /// <summary>
        /// Initializes the Weixin-user administration page with account, user, and
        /// tag services used by its page and AJAX handlers.
        /// </summary>
        /// <param name="audit">Follower synchronization history.</param>
        /// <param name="xncfModuleService">The lazy XNCF module service required by the base page.</param>
        /// <param name="mpAccountService">The public-account persistence service.</param>
        /// <param name="weixinUserService">The Weixin-user persistence service.</param>
        /// <param name="userTagService">The user-tag persistence service.</param>
        public WeixinUser_IndexModel(
            WeixinAuditLogService audit,
            Lazy<XncfModuleService> xncfModuleService,
            ServiceBase<Domain.Models.DatabaseModel.MpAccount> mpAccountService, ServiceBase<Domain.Models.DatabaseModel.WeixinUser> weixinUserService,
            ServiceBase<UserTag> userTagService,
            ServiceBase<UserTag_WeixinUser> userTagUserService,
            WeixinOfficialAccountGateway gateway,
            WeixinUserBlacklistService blacklist
            )
            : base(xncfModuleService)
        {
            _audit = audit;
            _mpAccountService = mpAccountService;
            _weixinUserService = weixinUserService;
            _userTagService = userTagService;
            _userTagUserService = userTagUserService;
            _gateway = gateway;
            _blacklist = blacklist;
        }

        /// <summary>
        /// Handles the initial Weixin-user page request. The actual account and user list
        /// is loaded by the AJAX endpoint used by the administration view.
        /// </summary>
        /// <param name="mpId">The optional public-account identifier selected by the page.</param>
        /// <param name="pageIndex">The requested one-based page number.</param>
        /// <param name="pageSize">The requested page size.</param>
        /// <returns>The Razor Page result for the Weixin-user administration view.</returns>
        public async Task<IActionResult> OnGetAsync(int mpId = 0, int pageIndex = 1, int pageSize = 20)
        {
            SelectedMpAccountId = mpId;
            Accounts = await _mpAccountService.GetFullListAsync(z => z.Enabled);
            return Page();
        }

        /// <summary>
        /// Returns a paged Weixin-user list, optionally filtered by public-account ID,
        /// including tag associations for the AJAX administration view.
        /// </summary>
        /// <param name="mpId">The optional public-account identifier.</param>
        /// <param name="pageIndex">The one-based page number.</param>
        /// <param name="pageSize">The maximum number of users per page.</param>
        /// <returns>An HTTP result containing account data and mapped users.</returns>
        public async Task<IActionResult> OnGetAjaxAsync(int mpId = 0, int pageIndex = 1, int pageSize = 10,
            string keyword = null, int? subscribe = null, int? tagId = null, int? blacklisted = null)
        {
            try
            {
                var usedSingleAccountFallback = false;
                MpAccountDto mpAccountDto = null;// new MpAccountDto();
                if (mpId > 0)
                {
                    var mpAccount = await _mpAccountService.GetObjectAsync(z => z.Id == mpId);
                    if (mpAccount == null)
                    {
                        return RenderError(WeixinManagerResource.Format("Account.ConfigurationNotFound", "Official account configuration was not found: {0}", mpId));
                    }
                    mpAccountDto = _mpAccountService.Mapper.Map<MpAccountDto>(mpAccount);
                }

                var seh = new Ncf.Utility.SenparcExpressionHelper<Domain.Models.DatabaseModel.WeixinUser>();
                seh.ValueCompare.AndAlso(mpAccountDto != null, z => z.MpAccountId == mpAccountDto.Id);
                seh.ValueCompare.AndAlso(!string.IsNullOrWhiteSpace(keyword),
                    z => z.NickName.Contains(keyword) || z.OpenId.Contains(keyword) || z.Remark.Contains(keyword));
                seh.ValueCompare.AndAlso(subscribe.HasValue, z => z.Subscribe == subscribe.Value);
                seh.ValueCompare.AndAlso(tagId.HasValue,
                    z => z.UserTags_WeixinUsers.Any(tag => tag.UserTagId == tagId.Value));
                seh.ValueCompare.AndAlso(blacklisted.HasValue, z => z.IsBlacklisted == (blacklisted.Value == 1));
                var where = seh.BuildWhereExpression();
                var result = await _weixinUserService.GetObjectListAsync(pageIndex, pageSize, where,
                    z => z.Id, Ncf.Core.Enums.OrderingType.Descending, z => z.Include(p => p.MpAccount).Include(p => p.UserTags_WeixinUsers).ThenInclude(p => p.UserTag));
                var accountNames = result.ToDictionary(z => z.Id, z => z.MpAccount?.Name);

                if (mpId > 0 && result.TotalCount == 0 && string.IsNullOrWhiteSpace(keyword)
                    && !subscribe.HasValue && !tagId.HasValue && !blacklisted.HasValue)
                {
                    usedSingleAccountFallback = await _mpAccountService.GetCountAsync(z => true) == 1
                        && await _weixinUserService.GetCountAsync(z => z.MpAccountId != mpId) > 0;
                }

                var weixinUserDtos = new PagedList<WeixinUserDto>(result.Select(z => _weixinUserService.Mapper.Map<WeixinUserDto>(z)).ToList(), result.PageIndex, result.PageCount, result.TotalCount);
                return Ok(new
                {
                    mpAccountDto = mpAccountDto == null ? null : new { mpAccountDto.Id, mpAccountDto.Name },
                    usedSingleAccountFallback,
                    userTags = mpAccountDto == null
                        ? new List<object>()
                        : (await _userTagService.GetFullListAsync(z => z.MpAccountId == mpAccountDto.Id))
                            .Select(z => (object)new { id = z.Id, tagId = z.TagId, name = z.Name, count = z.Count })
                            .ToList(),
                    weixinUserDtos = new
                    {
                        weixinUserDtos.TotalCount,
                        list = weixinUserDtos.Select(z => new
                        {
                            z.AddTime,
                            z.Remark,
                            z.AdminRemark,
                            z.City,
                            z.Country,
                            z.Groupid,
                            z.HeadImgUrl,
                            z.Id,
                            z.Language,
                            z.LastUpdateTime,
                            z.MpAccountId,
                            accountName = accountNames[z.Id],
                            z.NickName,
                            z.OpenId,
                            z.Province,
                            z.Qr_Scene,
                            z.Qr_Scene_Str,
                            z.Sex,
                            z.Subscribe,
                            z.IsBlacklisted,
                            z.Subscribe_Scene,
                            Subscribe_Time = new DateTime(1970, 1, 1).AddSeconds(z.Subscribe_Time).ToString(),
                            //_.Tagid_List,
                            z.UnionId,
                            UserTags_WeixinUsers = z.UserTags_WeixinUsers.Select(u => new { u.UserTag, u.UserTagId, u.WeixinUserId }),
                        }).AsEnumerable()
                    }
                });
            }
            catch (Exception ex)
            {
                SenparcTrace.BaseExceptionLog(ex);
                return Ok(false, ex.Message);
            }

        }

        public async Task<IActionResult> OnGetProfileAjaxAsync(int mpId, int userId, string channel, int page = 1)
        {
            var user = await _weixinUserService.GetObjectAsync(z => z.MpAccountId == mpId && z.Id == userId, "MpAccount");
            if (user == null || string.IsNullOrWhiteSpace(user.OpenId) || page < 1 || page > 100000)
                return Ok(new { }, false, WeixinManagerResource.Get("User.LoadFailed", "User not found."));

            var profile = new { user.Id, user.MpAccountId, user.NickName, user.OpenId, user.UnionId,
                accountName = user.MpAccount?.Name, user.Country, user.Province, user.City, user.Sex, user.Groupid,
                user.Subscribe, user.IsBlacklisted, user.Remark, user.AdminRemark, user.AddTime, user.Subscribe_Scene };
            const int size = 10;
            var services = HttpContext.RequestServices;
            switch (channel)
            {
                case "inbox":
                    var inbox = await services.GetRequiredService<ServiceBase<WeixinMessageRecord>>()
                        .GetObjectListAsync(page, size, z => z.MpAccountId == mpId && z.OpenId == user.OpenId,
                            z => z.Id, Ncf.Core.Enums.OrderingType.Descending);
                    return Ok(new { profile, inbox.TotalCount, items = inbox.Select(z => new
                        { time = z.ReceivedAt, type = z.EventType ?? z.MessageType, z.Content, status = z.ProcessingStatus }) });
                case "support":
                    var messages = await services.GetRequiredService<ServiceBase<WeixinCustomerServiceMessage>>()
                        .GetObjectListAsync(page, size, z => z.MpAccountId == mpId && z.OpenId == user.OpenId,
                            z => z.Id, Ncf.Core.Enums.OrderingType.Descending);
                    return Ok(new { profile, messages.TotalCount, items = messages.Select(z => new
                        { time = z.MessageAt, type = z.Direction, z.Content, z.Status }) });
                case "templates":
                    var templates = await services.GetRequiredService<ServiceBase<WeixinTemplateMessageTask>>()
                        .GetObjectListAsync(page, size, z => z.MpAccountId == mpId && z.OpenId == user.OpenId,
                            z => z.Id, Ncf.Core.Enums.OrderingType.Descending);
                    return Ok(new { profile, templates.TotalCount, items = templates.Select(z => new
                        { time = z.SentAt ?? z.AddTime, type = z.TemplateId, content = z.RemoteMessageId, z.Status }) });
                default:
                    return BadRequest();
            }
        }

        public async Task<IActionResult> OnPostRemarkAjaxAsync(int mpId, int userId, string remark, bool remote)
        {
            remark = remark?.Trim() ?? string.Empty;
            if (!ModelState.IsValid || remark.Length > (remote ? 29 : 300))
                return Ok(new { }, false, WeixinManagerResource.Get("User.RemarkInvalid", "Check remark length."));
            var account = await _mpAccountService.GetObjectAsync(z => z.Id == mpId && z.Enabled);
            var user = await _weixinUserService.GetObjectAsync(z => z.Id == userId && z.MpAccountId == mpId);
            if (account == null || user == null || (remote && user.Subscribe != 1))
                return Ok(new { }, false, WeixinManagerResource.Get("User.LoadFailed", "User not found."));
            var sent = false;
            var action = remote ? "followers.remark" : "followers.note";
            try
            {
                if (remote)
                {
                    var result = await _gateway.UpdateFollowerRemarkAsync(account, user.OpenId, remark);
                    if (!result.Success)
                    {
                        await _audit.RecordAsync(mpId, Senparc.Weixin.PlatformType.MP, User.Identity?.Name,
                            action, false, $"user:{userId}", result.ErrorCode);
                        return Ok(new { }, false, result.ErrorMessage ?? WeixinManagerResource.Get("User.LoadFailed", "Update failed."));
                    }
                    sent = true;
                    user.SetFollowerRemark(remark);
                }
                else
                {
                    user.AdminRemark = remark;
                    user.UpdateTime();
                }
                await _weixinUserService.RepositoryBase.SavePropertiesAsync(user,
                    remote ? nameof(user.Remark) : nameof(user.AdminRemark), nameof(user.LastUpdateTime));
                await _audit.RecordAsync(mpId, Senparc.Weixin.PlatformType.MP, User.Identity?.Name, action, true, $"user:{userId}");
                return Ok(new { user.Remark, user.AdminRemark });
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                SenparcTrace.BaseExceptionLog(ex);
                return Ok(new { }, false, sent
                    ? WeixinManagerResource.Get("User.RemarkResync", "WeChat accepted the remark. Sync to verify local state.")
                    : WeixinManagerResource.Get("Frontend.WeixinManager.Failed", "Operation failed."));
            }
        }

        public enum SyncType
        {
            /// <summary>
            /// Adds tags to users returned by the Weixin API.
            /// </summary>
            add,
            /// <summary>
            /// Reconciles all remote tags with persisted tag records.
            /// </summary>
            all
        }

        /// <summary>
        /// Synchronizes remote Weixin users and tags for one configured public account.
        /// The operation pages through remote open identifiers, reconciles local tag records,
        /// and optionally updates user-tag associations according to <paramref name="syncType"/>.
        /// </summary>
        /// <param name="mpId">The configured public-account identifier.</param>
        /// <param name="syncType">The tag synchronization mode.</param>
        public async Task<IActionResult> OnPostSyncUserAsync(int mpId, SyncType syncType)
        {
            var added = 0;
            var updated = 0;
            try
            {
                var account = await RequireAccountAsync(mpId);
                if (!account.Enabled || !ModelState.IsValid || !Enum.IsDefined(syncType))
                    return Ok(new { }, false, WeixinManagerResource.Get("User.SyncFailed", "Follower sync failed."));

                var remoteTags = await _gateway.GetUserTagsAsync(account);
                var localTags = (await _userTagService.GetFullListAsync(z => z.MpAccountId == mpId))
                    .ToDictionary(tag => tag.TagId);
                foreach (var remote in remoteTags)
                {
                    var dto = new UserTag_CreateOrUpdateDto
                    {
                        MpAccountId = mpId, TagId = remote.Id, Name = remote.Name, Count = remote.Count
                    };
                    if (!localTags.TryGetValue(remote.Id, out var tag))
                    {
                        tag = _userTagService.Mapper.Map<UserTag>(dto);
                        localTags.Add(remote.Id, tag);
                    }
                    else if (!tag.Update(dto)) continue;
                    await _userTagService.SaveObjectAsync(tag);
                }
                var obsolete = localTags.Keys.Except(remoteTags.Select(tag => tag.Id)).ToArray();
                foreach (var id in obsolete)
                {
                    var tag = localTags[id];
                    var links = await _userTagUserService.GetFullListAsync(link => link.UserTagId == tag.Id);
                    if (links.Count > 0) await _userTagUserService.DeleteAllAsync(links);
                    await _userTagService.DeleteObjectAsync(tag);
                    localTags.Remove(id);
                }

                await foreach (var ids in _gateway.GetFollowerBatchesAsync(account))
                {
                    HttpContext.RequestAborted.ThrowIfCancellationRequested();
                    var existing = (await _weixinUserService.GetFullListAsync(
                        z => z.MpAccountId == mpId && ids.Contains(z.OpenId),
                        z => z.Include(user => user.UserTags_WeixinUsers), null)).ToDictionary(user => user.OpenId);
                    var requested = syncType == SyncType.all
                        ? ids
                        : ids.Where(id => !existing.TryGetValue(id, out var local)
                                          || local.Subscribe != 1).ToArray();
                    if (requested.Length == 0) continue;
                    var profiles = await _gateway.GetFollowerProfilesAsync(account, requested);
                    var changes = new List<Domain.Models.DatabaseModel.WeixinUser>();
                    foreach (var profile in profiles)
                    {
                        existing.TryGetValue(profile.openid, out var user);
                        var dto = _weixinUserService.Mapper.Map<WeixinUser_UpdateFromApiDto>(profile);
                        dto.MpAccountId = mpId;
                        if (string.IsNullOrWhiteSpace(dto.NickName))
                            dto.NickName = user?.NickName ?? profile.openid;
                        if (string.IsNullOrWhiteSpace(dto.UnionId)) dto.UnionId = user?.UnionId;
                        user = _weixinUserService.Mapper.Map(dto, user);
                        user.UpdateTime();
                        if (profile.tagid_list != null)
                        {
                            var tagIds = profile.tagid_list
                                .Where(id => localTags.ContainsKey(id))
                                .Select(id => localTags[id].Id)
                                .ToHashSet();
                            foreach (var link in user.UserTags_WeixinUsers.Where(x => !tagIds.Contains(x.UserTagId)).ToList())
                                user.UserTags_WeixinUsers.Remove(link);
                            foreach (var id in tagIds.Except(user.UserTags_WeixinUsers.Select(x => x.UserTagId)).ToList())
                            {
                                var link = new UserTag_WeixinUser(id, user.Id);
                                link.UpdateTime();
                                user.UserTags_WeixinUsers.Add(link);
                            }
                        }
                        changes.Add(user);
                    }
                    await _weixinUserService.SaveObjectListAsync(changes);
                    added += requested.Count(id => !existing.ContainsKey(id));
                    updated += requested.Count(existing.ContainsKey);
                }
                await _audit.RecordAsync(mpId, Senparc.Weixin.PlatformType.MP, User.Identity?.Name,
                    $"followers.sync.{syncType}", true, $"added:{added};updated:{updated}");
                return Ok(new { added, updated });
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                SenparcTrace.BaseExceptionLog(ex);
                // Never flush a failed batch again while recording the error.
                await using var scope = HttpContext.RequestServices.CreateAsyncScope();
                var failureAudit = scope.ServiceProvider.GetRequiredService<WeixinAuditLogService>();
                await failureAudit.RecordAsync(mpId, Senparc.Weixin.PlatformType.MP, User.Identity?.Name,
                    $"followers.sync.{syncType}", false, $"added:{added};updated:{updated}", "FOLLOWER_SYNC_FAILED");
                return Ok(new { added, updated }, false, WeixinManagerResource.Get("User.SyncFailed", "Follower sync failed."));
            }
        }

        public async Task<IActionResult> OnPostBlacklistAjaxAsync(int mpId, int[] userIds, bool remove = false)
        {
            try
            {
                var count = await _blacklist.ApplyAsync(
                        mpId, userIds, null, remove, User.Identity?.Name)
                    .ConfigureAwait(false);
                return Ok(new { count, remove });
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                SenparcTrace.BaseExceptionLog(ex);
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostSyncBlacklistAjaxAsync(int mpId)
        {
            try
            {
                var result = await _blacklist.SyncAsync(mpId, User.Identity?.Name).ConfigureAwait(false);
                return Ok(result);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                SenparcTrace.BaseExceptionLog(ex);
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostRefreshProfileAjaxAsync(int mpId, int userId)
        {
            try
            {
                await _blacklist.RefreshProfileAsync(mpId, userId, User.Identity?.Name).ConfigureAwait(false);
                var user = await _weixinUserService.GetObjectAsync(z => z.MpAccountId == mpId && z.Id == userId, "MpAccount");
                if (user == null)
                    return Ok(new { }, false, WeixinManagerResource.Get("User.LoadFailed", "User not found."));
                return Ok(new
                {
                    user.Id, user.MpAccountId, user.NickName, user.OpenId, user.UnionId,
                    accountName = user.MpAccount?.Name, user.Country, user.Province, user.City, user.Sex, user.Groupid,
                    user.Subscribe, user.IsBlacklisted, user.Remark, user.AdminRemark, user.AddTime, user.Subscribe_Scene
                });
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostDeleteAsync(int mpId, [FromBody] int[] ids)
        {
            if (mpId <= 0 || ids == null || ids.Length == 0)
                return Ok(new { }, false, WeixinManagerResource.Get("User.NoSelectedUser", "Select users."));
            var users = await _weixinUserService.GetFullListAsync(z => z.MpAccountId == mpId && ids.Contains(z.Id));
            if (users.Count != ids.Distinct().Count())
                return Ok(new { }, false, WeixinManagerResource.Get("User.LoadFailed", "User selection changed."));
            await _weixinUserService.DeleteAllAsync(users);
            return Ok(new { mpId });
        }

        public async Task<IActionResult> OnPostCreateTagAjaxAsync(int mpId, string name)
        {
            try
            {
                var normalizedName = WeixinUserTagRules.NormalizeTagName(name);
                var account = await RequireAccountAsync(mpId).ConfigureAwait(false);
                var result = await _gateway.CreateUserTagAsync(account, normalizedName).ConfigureAwait(false);
                if (!result.Success || !int.TryParse(result.Value, out var tagId))
                {
                    return Ok(new { }, false, result.ErrorMessage ?? WeixinManagerResource.Get(
                        "User.RemoteCreateFailed", "Remote tag creation failed."));
                }

                var tag = _userTagService.Mapper.Map<UserTag>(new UserTag_CreateOrUpdateDto
                {
                    MpAccountId = mpId,
                    TagId = tagId,
                    Name = normalizedName,
                    Count = 0
                });
                await _userTagService.SaveObjectAsync(tag).ConfigureAwait(false);
                return Ok(new { userTags = await GetLocalTagsAsync(mpId).ConfigureAwait(false) });
            }
            catch (InvalidOperationException ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostUpdateTagAjaxAsync(int mpId, int tagId, string name)
        {
            try
            {
                var normalizedName = WeixinUserTagRules.NormalizeTagName(name);
                var account = await RequireAccountAsync(mpId).ConfigureAwait(false);
                var tag = await RequireLocalTagAsync(mpId, tagId).ConfigureAwait(false);
                var result = await _gateway.UpdateUserTagAsync(account, tagId, normalizedName).ConfigureAwait(false);
                if (!result.Success)
                {
                    return Ok(new { }, false, result.ErrorMessage ?? WeixinManagerResource.Get(
                        "User.RemoteUpdateFailed", "Remote tag update failed."));
                }

                tag.Update(new UserTag_CreateOrUpdateDto
                {
                    MpAccountId = mpId,
                    TagId = tagId,
                    Name = normalizedName,
                    Count = tag.Count
                });
                await _userTagService.SaveObjectAsync(tag).ConfigureAwait(false);
                return Ok(new { userTags = await GetLocalTagsAsync(mpId).ConfigureAwait(false) });
            }
            catch (InvalidOperationException ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostDeleteTagAjaxAsync(int mpId, int tagId)
        {
            try
            {
                var account = await RequireAccountAsync(mpId).ConfigureAwait(false);
                var tag = await RequireLocalTagAsync(mpId, tagId).ConfigureAwait(false);
                var result = await _gateway.DeleteUserTagAsync(account, tagId).ConfigureAwait(false);
                if (!result.Success)
                {
                    return Ok(new { }, false, result.ErrorMessage ?? WeixinManagerResource.Get(
                        "User.RemoteDeleteFailed", "Remote tag deletion failed."));
                }

                var links = await _userTagUserService.GetFullListAsync(
                    z => z.UserTagId == tag.Id).ConfigureAwait(false);
                if (links.Count > 0)
                {
                    await _userTagUserService.DeleteAllAsync(links).ConfigureAwait(false);
                }
                await _userTagService.DeleteObjectAsync(tag).ConfigureAwait(false);

                return Ok(new { userTags = await GetLocalTagsAsync(mpId).ConfigureAwait(false) });
            }
            catch (InvalidOperationException ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public async Task<IActionResult> OnPostBatchTagAjaxAsync(
            int mpId, int tagId, int[] userIds, bool remove = false)
        {
            try
            {
                var account = await RequireAccountAsync(mpId).ConfigureAwait(false);
                var selectedIds = (userIds ?? Array.Empty<int>()).Distinct().ToList();
                if (selectedIds.Count == 0)
                {
                    throw new InvalidOperationException(WeixinManagerResource.Get(
                        "User.NoSelectedUser", "Select at least one followed user."));
                }

                var users = await _weixinUserService.GetFullListAsync(
                    z => z.MpAccountId == mpId && z.Subscribe == 1 && selectedIds.Contains(z.Id),
                    z => z.Include(p => p.UserTags_WeixinUsers).ThenInclude(p => p.UserTag),
                    null).ConfigureAwait(false);
                if (users.Count != selectedIds.Count)
                    return Ok(new { }, false, WeixinManagerResource.Get("User.NoSelectedUser", "Select followed users."));
                var tag = await RequireLocalTagAsync(mpId, tagId).ConfigureAwait(false);
                var openIds = WeixinUserTagRules.NormalizeOpenIds(users.Select(z => z.OpenId));
                var result = await _gateway.BatchTagUsersAsync(
                    account, tagId, openIds, remove).ConfigureAwait(false);
                if (!result.Success)
                {
                    return Ok(new { }, false, result.ErrorMessage ?? WeixinManagerResource.Get(
                        "User.RemoteOperationFailed", "Remote user tag operation failed."));
                }

                foreach (var user in users)
                {
                    var link = user.UserTags_WeixinUsers.FirstOrDefault(z => z.UserTagId == tag.Id);
                    if (remove)
                    {
                        if (link != null)
                        {
                            user.UserTags_WeixinUsers.Remove(link);
                        }
                    }
                    else if (link == null)
                    {
                        var newLink = new UserTag_WeixinUser(tag.Id, user.Id);
                        newLink.UpdateTime();
                        user.UserTags_WeixinUsers.Add(newLink);
                    }
                }

                await _weixinUserService.SaveObjectListAsync(users).ConfigureAwait(false);
                tag.Update(new UserTag_CreateOrUpdateDto
                {
                    MpAccountId = mpId,
                    TagId = tagId,
                    Name = tag.Name,
                    Count = await _userTagUserService.GetCountAsync(z => z.UserTagId == tag.Id)
                });
                await _userTagService.SaveObjectAsync(tag).ConfigureAwait(false);
                return Ok(new { userTags = await GetLocalTagsAsync(mpId).ConfigureAwait(false) });
            }
            catch (InvalidOperationException ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        private async Task<Domain.Models.DatabaseModel.MpAccount> RequireAccountAsync(int mpId)
        {
            var account = await _mpAccountService.GetObjectAsync(z => z.Id == mpId).ConfigureAwait(false);
            if (account == null)
            {
                throw new InvalidOperationException(
                    WeixinManagerResource.Format(
                        "Account.ConfigurationNotFound",
                        "Official account configuration was not found: {0}", mpId));
            }

            return account;
        }

        private async Task<UserTag> RequireLocalTagAsync(int mpId, int tagId)
        {
            var tag = await _userTagService.GetObjectAsync(
                z => z.MpAccountId == mpId && z.TagId == tagId).ConfigureAwait(false);
            if (tag == null)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "User.LocalTagMissing", "The local tag does not exist. Synchronize tags first."));
            }

            return tag;
        }

        private async Task<IReadOnlyList<object>> GetLocalTagsAsync(int mpId)
        {
            var tags = await _userTagService.GetFullListAsync(
                z => z.MpAccountId == mpId,
                z => z.Name,
                Ncf.Core.Enums.OrderingType.Ascending).ConfigureAwait(false);
            return tags.Select(z => (object)new
            {
                id = z.Id,
                tagId = z.TagId,
                name = z.Name,
                count = z.Count
            }).ToList();
        }
    }
}

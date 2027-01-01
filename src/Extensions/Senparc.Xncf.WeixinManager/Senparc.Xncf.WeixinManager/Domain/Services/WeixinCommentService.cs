/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinCommentService.cs
    File description: Official-account article comment management through CommentApi.

    Created by: Senparc - 20261227

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Enums;
using Senparc.Weixin;
using Senparc.Weixin.Entities;
using Senparc.Weixin.MP.AdvancedAPIs;
using Senparc.Weixin.MP.AdvancedAPIs.Comment.CommentJson;
using Senparc.Weixin.MP.Containers;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    /// <summary>Provides the account and token boundary used by comment operations.</summary>
    public interface IWeixinCommentAccountProvider
    {
        Task<MpAccount> GetAsync(int accountId);

        Task EnsureAccessTokenAsync(MpAccount account);
    }

    /// <summary>Adapts the configured account service to the comment workflow.</summary>
    public sealed class MpAccountCommentAccountProvider : IWeixinCommentAccountProvider
    {
        private readonly MpAccountService _accounts;

        public MpAccountCommentAccountProvider(MpAccountService accounts)
        {
            _accounts = accounts;
        }

        public Task<MpAccount> GetAsync(int accountId)
            => _accounts.GetObjectAsync(z => z.Id == accountId);

        public async Task EnsureAccessTokenAsync(MpAccount account)
        {
            if (account == null)
            {
                throw new InvalidOperationException("公众号配置不存在。");
            }

            if (!await AccessTokenContainer.CheckRegisteredAsync(account.AppId).ConfigureAwait(false))
            {
                await _accounts.RegisterAccessTokenAsync(account).ConfigureAwait(false);
            }
        }
    }

    /// <summary>Defines the installed Senparc.Weixin.MP comment API surface.</summary>
    public interface IWeixinCommentApiClient
    {
        Task<ListResultJson> ListAsync(
            string accessTokenOrAppId,
            uint msgDataId,
            uint? index,
            uint begin,
            uint count,
            uint type,
            int timeOut);

        Task<WxJsonResult> OpenAsync(
            string accessTokenOrAppId, uint msgDataId, uint? index, int timeOut);

        Task<WxJsonResult> CloseAsync(
            string accessTokenOrAppId, uint msgDataId, uint? index, int timeOut);

        Task<WxJsonResult> MarkAsync(
            string accessTokenOrAppId, uint msgDataId, uint? index, uint userCommentId, int timeOut);

        Task<WxJsonResult> UnmarkAsync(
            string accessTokenOrAppId, uint msgDataId, uint? index, uint userCommentId, int timeOut);

        Task<WxJsonResult> DeleteAsync(
            string accessTokenOrAppId, uint msgDataId, uint? index, uint userCommentId, int timeOut);

        Task<WxJsonResult> ReplyAsync(
            string accessTokenOrAppId, uint msgDataId, uint? index, uint userCommentId,
            string content, int timeOut);

        Task<WxJsonResult> DeleteReplyAsync(
            string accessTokenOrAppId, uint msgDataId, uint? index, uint userCommentId, int timeOut);
    }

    /// <summary>Calls only the CommentApi methods provided by the installed SDK.</summary>
    public sealed class SenparcWeixinCommentApiClient : IWeixinCommentApiClient
    {
        public Task<ListResultJson> ListAsync(
            string accessTokenOrAppId,
            uint msgDataId,
            uint? index,
            uint begin,
            uint count,
            uint type,
            int timeOut)
            => CommentApi.ListAsync(
                accessTokenOrAppId, msgDataId, index, begin, count, type, timeOut);

        public Task<WxJsonResult> OpenAsync(
            string accessTokenOrAppId, uint msgDataId, uint? index, int timeOut)
            => CommentApi.OpenAsync(accessTokenOrAppId, msgDataId, index, timeOut);

        public Task<WxJsonResult> CloseAsync(
            string accessTokenOrAppId, uint msgDataId, uint? index, int timeOut)
            => CommentApi.CloseAsync(accessTokenOrAppId, msgDataId, index, timeOut);

        public Task<WxJsonResult> MarkAsync(
            string accessTokenOrAppId, uint msgDataId, uint? index, uint userCommentId, int timeOut)
            => CommentApi.MarkElectAsync(accessTokenOrAppId, msgDataId, index, userCommentId, timeOut);

        public Task<WxJsonResult> UnmarkAsync(
            string accessTokenOrAppId, uint msgDataId, uint? index, uint userCommentId, int timeOut)
            => CommentApi.UnmarkElectAsync(accessTokenOrAppId, msgDataId, index, userCommentId, timeOut);

        public Task<WxJsonResult> DeleteAsync(
            string accessTokenOrAppId, uint msgDataId, uint? index, uint userCommentId, int timeOut)
            => CommentApi.DeleteAsync(accessTokenOrAppId, msgDataId, index, userCommentId, timeOut);

        public Task<WxJsonResult> ReplyAsync(
            string accessTokenOrAppId,
            uint msgDataId,
            uint? index,
            uint userCommentId,
            string content,
            int timeOut)
            => CommentApi.ReplyAddAsync(
                accessTokenOrAppId, msgDataId, index, userCommentId, content, timeOut);

        public Task<WxJsonResult> DeleteReplyAsync(
            string accessTokenOrAppId, uint msgDataId, uint? index, uint userCommentId, int timeOut)
            => CommentApi.ReplyDeleteAsync(
                accessTokenOrAppId, msgDataId, index, userCommentId, timeOut);
    }

    /// <summary>Allows the comment service to persist operation audit records.</summary>
    public interface IWeixinCommentAuditSink
    {
        Task RecordAsync(
            int accountId,
            PlatformType platformType,
            string operatorName,
            string action,
            bool success,
            string detail,
            string errorCode);
    }

    /// <summary>Persists comment audit records in the shared Weixin audit table.</summary>
    public sealed class WeixinCommentAuditLogSink : IWeixinCommentAuditSink
    {
        private readonly WeixinAuditLogService _audit;

        public WeixinCommentAuditLogSink(WeixinAuditLogService audit)
        {
            _audit = audit;
        }

        public Task RecordAsync(
            int accountId,
            PlatformType platformType,
            string operatorName,
            string action,
            bool success,
            string detail,
            string errorCode)
            => _audit.RecordAsync(
                accountId, platformType, operatorName, action, success, detail, errorCode);
    }

    /// <summary>Represents a comment operation response without exposing SDK response objects.</summary>
    public sealed record WeixinCommentOperationResult(
        string Action,
        bool Success,
        string ErrorCode,
        string ErrorMessage);

    /// <summary>Represents one comment returned by CommentApi.List.</summary>
    public sealed record WeixinCommentItem(
        uint UserCommentId,
        long CreateTime,
        string Content,
        int CommentType,
        string OpenId,
        WeixinCommentReply Reply);

    /// <summary>Represents the optional reply returned with a comment.</summary>
    public sealed record WeixinCommentReply(string Content, long CreateTime);

    /// <summary>Represents a comment list response and its remote status.</summary>
    public sealed record WeixinCommentListResult(
        bool Success,
        int Total,
        IReadOnlyList<WeixinCommentItem> Comments,
        string ErrorCode,
        string ErrorMessage);

    /// <summary>
    /// Coordinates validation, account-token registration, SDK calls, and audit records
    /// for official-account comments. No comment state is persisted locally.
    /// </summary>
    public sealed class WeixinCommentService
    {
        public const int DefaultTimeout = 120000;
        public const uint MaximumListCountExclusive = 50;
        public const int MaximumReplyLength = 100;

        private readonly IWeixinCommentAccountProvider _accounts;
        private readonly IWeixinCommentApiClient _api;
        private readonly IWeixinCommentAuditSink _audit;

        public WeixinCommentService(
            IWeixinCommentAccountProvider accounts,
            IWeixinCommentApiClient api,
            IWeixinCommentAuditSink audit)
        {
            _accounts = accounts ?? throw new ArgumentNullException(nameof(accounts));
            _api = api ?? throw new ArgumentNullException(nameof(api));
            _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        }

        public async Task<WeixinCommentListResult> ListAsync(
            int accountId,
            uint msgDataId,
            uint? index,
            uint begin,
            uint count,
            uint type,
            string operatorName)
        {
            ValidateList(msgDataId, begin, count, type);
            var account = await GetOperationalAccountAsync(accountId).ConfigureAwait(false);
            try
            {
                var response = await _api.ListAsync(
                    account.AppId, msgDataId, index, begin, count, type, DefaultTimeout)
                    .ConfigureAwait(false);
                var result = ToListResult(response);
                await RecordAsync(
                    account,
                    operatorName,
                    "official-account.comment.list",
                    result.Success,
                    $"msg_data_id:{msgDataId};begin:{begin};count:{count};type:{type}",
                    result.ErrorCode).ConfigureAwait(false);
                return result;
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(
                    account, operatorName, "official-account.comment.list", ex).ConfigureAwait(false);
                throw;
            }
        }

        public Task<WeixinCommentOperationResult> OpenAsync(
            int accountId, uint msgDataId, uint? index, string operatorName)
            => ExecuteAsync(
                accountId,
                msgDataId,
                index,
                0,
                operatorName,
                "official-account.comment.open",
                (account, commentId) => _api.OpenAsync(
                    account.AppId, msgDataId, index, DefaultTimeout));

        public Task<WeixinCommentOperationResult> CloseAsync(
            int accountId, uint msgDataId, uint? index, string operatorName)
            => ExecuteAsync(
                accountId,
                msgDataId,
                index,
                0,
                operatorName,
                "official-account.comment.close",
                (account, commentId) => _api.CloseAsync(
                    account.AppId, msgDataId, index, DefaultTimeout));

        public Task<WeixinCommentOperationResult> MarkAsync(
            int accountId, uint msgDataId, uint? index, uint userCommentId, string operatorName)
            => ExecuteAsync(
                accountId,
                msgDataId,
                index,
                userCommentId,
                operatorName,
                "official-account.comment.mark",
                (account, commentId) => _api.MarkAsync(
                    account.AppId, msgDataId, index, commentId, DefaultTimeout));

        public Task<WeixinCommentOperationResult> UnmarkAsync(
            int accountId, uint msgDataId, uint? index, uint userCommentId, string operatorName)
            => ExecuteAsync(
                accountId,
                msgDataId,
                index,
                userCommentId,
                operatorName,
                "official-account.comment.unmark",
                (account, commentId) => _api.UnmarkAsync(
                    account.AppId, msgDataId, index, commentId, DefaultTimeout));

        public Task<WeixinCommentOperationResult> DeleteAsync(
            int accountId, uint msgDataId, uint? index, uint userCommentId, string operatorName)
            => ExecuteAsync(
                accountId,
                msgDataId,
                index,
                userCommentId,
                operatorName,
                "official-account.comment.delete",
                (account, commentId) => _api.DeleteAsync(
                    account.AppId, msgDataId, index, commentId, DefaultTimeout));

        public Task<WeixinCommentOperationResult> ReplyAsync(
            int accountId,
            uint msgDataId,
            uint? index,
            uint userCommentId,
            string content,
            string operatorName)
        {
            content = ValidateReply(content);
            return ExecuteAsync(
                accountId,
                msgDataId,
                index,
                userCommentId,
                operatorName,
                "official-account.comment.reply",
                (account, commentId) => _api.ReplyAsync(
                    account.AppId, msgDataId, index, commentId, content, DefaultTimeout));
        }

        public Task<WeixinCommentOperationResult> DeleteReplyAsync(
            int accountId, uint msgDataId, uint? index, uint userCommentId, string operatorName)
            => ExecuteAsync(
                accountId,
                msgDataId,
                index,
                userCommentId,
                operatorName,
                "official-account.comment.reply-delete",
                (account, commentId) => _api.DeleteReplyAsync(
                    account.AppId, msgDataId, index, commentId, DefaultTimeout));

        public static void ValidateList(uint msgDataId, uint begin, uint count, uint type)
        {
            ValidateArticle(msgDataId);
            if (count == 0 || count >= MaximumListCountExclusive)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(count), "评论列表每次必须读取 1 到 49 条。");
            }
            if (type > 2)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(type), "评论类型只能是 0（全部）、1（普通）或 2（精选）。");
            }
        }

        public static void ValidateArticle(uint msgDataId)
        {
            if (msgDataId == 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(msgDataId), "群发文章 msg_data_id 必须大于 0。");
            }
        }

        public static string ValidateReply(string content)
        {
            content = content?.Trim();
            if (string.IsNullOrWhiteSpace(content))
            {
                throw new ArgumentException("回复内容不能为空。", nameof(content));
            }
            if (content.Length > MaximumReplyLength)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(content), $"回复内容不能超过 {MaximumReplyLength} 个字符。");
            }
            return content;
        }

        private async Task<WeixinCommentOperationResult> ExecuteAsync(
            int accountId,
            uint msgDataId,
            uint? index,
            uint userCommentId,
            string operatorName,
            string action,
            Func<MpAccount, uint, Task<WxJsonResult>> operation)
        {
            ValidateArticle(msgDataId);
            if (action is not "official-account.comment.open"
                and not "official-account.comment.close"
                && userCommentId == 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(userCommentId), "用户评论 id 必须大于 0。");
            }

            var account = await GetOperationalAccountAsync(accountId).ConfigureAwait(false);
            try
            {
                var response = await operation(account, userCommentId).ConfigureAwait(false);
                var result = ToOperationResult(action, response);
                await RecordAsync(
                    account,
                    operatorName,
                    action,
                    result.Success,
                    $"msg_data_id:{msgDataId};comment_id:{userCommentId}",
                    result.ErrorCode).ConfigureAwait(false);
                return result;
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(account, operatorName, action, ex).ConfigureAwait(false);
                throw;
            }
        }

        private async Task<MpAccount> GetOperationalAccountAsync(int accountId)
        {
            if (accountId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(accountId), "公众号配置必须有效。");
            }

            var account = await _accounts.GetAsync(accountId).ConfigureAwait(false);
            if (account == null)
            {
                throw new InvalidOperationException("公众号配置不存在。");
            }
            if (!account.Enabled)
            {
                throw new InvalidOperationException("公众号已停用。");
            }
            if (string.IsNullOrWhiteSpace(account.AppId))
            {
                throw new InvalidOperationException("公众号 AppId 未配置。");
            }

            await _accounts.EnsureAccessTokenAsync(account).ConfigureAwait(false);
            return account;
        }

        private async Task RecordAsync(
            MpAccount account,
            string operatorName,
            string action,
            bool success,
            string detail,
            string errorCode)
        {
            await _audit.RecordAsync(
                account.Id,
                PlatformType.MP,
                operatorName,
                action,
                success,
                detail,
                errorCode).ConfigureAwait(false);
        }

        private async Task RecordFailureAsync(
            MpAccount account,
            string operatorName,
            string action,
            Exception exception)
        {
            await RecordAsync(
                account,
                operatorName,
                action,
                false,
                exception.Message,
                exception.GetType().Name).ConfigureAwait(false);
        }

        private static WeixinCommentOperationResult ToOperationResult(
            string action, WxJsonResult response)
        {
            if (response == null)
            {
                return new WeixinCommentOperationResult(
                    action, false, "COMMENT_API_EMPTY_RESPONSE", "微信评论接口未返回结果。");
            }

            var success = response.ErrorCodeValue == 0;
            return new WeixinCommentOperationResult(
                action,
                success,
                success ? null : response.ErrorCodeValue.ToString(),
                success ? null : response.errmsg ?? "微信评论操作失败。");
        }

        private static WeixinCommentListResult ToListResult(ListResultJson response)
        {
            if (response == null)
            {
                return new WeixinCommentListResult(
                    false, 0, Array.Empty<WeixinCommentItem>(),
                    "COMMENT_API_EMPTY_RESPONSE", "微信评论列表接口未返回结果。");
            }

            var success = response.ErrorCodeValue == 0;
            if (!success)
            {
                return new WeixinCommentListResult(
                    false,
                    0,
                    Array.Empty<WeixinCommentItem>(),
                    response.ErrorCodeValue.ToString(),
                    response.errmsg ?? "微信评论列表读取失败。");
            }

            var comments = (response.comment ?? Array.Empty<ListResultJson_comment>())
                .Select(comment => new WeixinCommentItem(
                    (uint)Math.Max(0, comment.user_comment_id),
                    comment.create_time,
                    comment.content,
                    comment.comment_type,
                    comment.openid,
                    comment.reply == null
                        ? null
                        : new WeixinCommentReply(
                            comment.reply.content,
                            comment.reply.create_time)))
                .ToList();
            return new WeixinCommentListResult(
                true, response.total, comments, null, null);
        }
    }
}

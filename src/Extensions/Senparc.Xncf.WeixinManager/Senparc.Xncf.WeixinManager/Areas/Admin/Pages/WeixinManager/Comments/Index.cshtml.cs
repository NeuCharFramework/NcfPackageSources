/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Index.cshtml.cs
    File description: Official-account comment moderation administration.

    Created by: Senparc - 20261227

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Service;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager.Comments
{
    public sealed class IndexModel : BaseAdminWeixinManagerModel
    {
        private readonly MpAccountService _accounts;
        private readonly WeixinCommentService _comments;

        public IReadOnlyList<MpAccount> Accounts { get; private set; } = Array.Empty<MpAccount>();
        public int AccountId { get; private set; }

        public IndexModel(
            Lazy<XncfModuleService> xncfModuleService,
            MpAccountService accounts,
            WeixinCommentService comments)
            : base(xncfModuleService)
        {
            _accounts = accounts;
            _comments = comments;
        }

        public async Task OnGetAsync(int accountId = 0)
        {
            Accounts = await _accounts.GetObjectListAsync(
                    0,
                    0,
                    account => account.Enabled,
                    account => account.Id,
                    OrderingType.Descending)
                .ConfigureAwait(false);
            AccountId = accountId > 0
                ? accountId
                : Accounts.FirstOrDefault()?.Id ?? 0;
        }

        public async Task<IActionResult> OnGetListAjaxAsync(
            int accountId,
            uint msgDataId,
            uint? index = null,
            uint begin = 0,
            uint count = 20,
            uint type = 0)
        {
            try
            {
                var result = await _comments.ListAsync(
                        accountId,
                        msgDataId,
                        index,
                        begin,
                        count,
                        type,
                        GetOperatorName())
                    .ConfigureAwait(false);
                return Ok(
                    new
                    {
                        total = result.Total,
                        comments = result.Comments,
                        errorCode = result.ErrorCode
                    },
                    result.Success,
                    result.ErrorMessage ?? "评论列表读取成功。");
            }
            catch (Exception ex)
            {
                return Ok(
                    new { total = 0, comments = Array.Empty<WeixinCommentItem>() },
                    false,
                    ex.Message);
            }
        }

        public Task<IActionResult> OnPostOpenAjaxAsync([FromBody] CommentArticleRequest request)
            => RunArticleActionAsync(request, "open");

        public Task<IActionResult> OnPostCloseAjaxAsync([FromBody] CommentArticleRequest request)
            => RunArticleActionAsync(request, "close");

        public Task<IActionResult> OnPostMarkAjaxAsync([FromBody] CommentRequest request)
            => RunCommentActionAsync(request, "mark");

        public Task<IActionResult> OnPostUnmarkAjaxAsync([FromBody] CommentRequest request)
            => RunCommentActionAsync(request, "unmark");

        public Task<IActionResult> OnPostDeleteAjaxAsync([FromBody] CommentRequest request)
            => RunCommentActionAsync(request, "delete");

        public Task<IActionResult> OnPostReplyAjaxAsync([FromBody] CommentReplyRequest request)
            => RunCommentActionAsync(request, "reply");

        public Task<IActionResult> OnPostDeleteReplyAjaxAsync([FromBody] CommentRequest request)
            => RunCommentActionAsync(request, "reply-delete");

        private async Task<IActionResult> RunArticleActionAsync(
            CommentArticleRequest request,
            string action)
        {
            if (request == null)
            {
                return Failure("评论文章参数不能为空。");
            }

            try
            {
                var result = action == "open"
                    ? await _comments.OpenAsync(
                        request.AccountId,
                        request.MsgDataId,
                        request.Index,
                        GetOperatorName()).ConfigureAwait(false)
                    : await _comments.CloseAsync(
                        request.AccountId,
                        request.MsgDataId,
                        request.Index,
                        GetOperatorName()).ConfigureAwait(false);
                return OperationResponse(result);
            }
            catch (Exception ex)
            {
                return Failure(ex.Message);
            }
        }

        private async Task<IActionResult> RunCommentActionAsync(
            CommentRequest request,
            string action)
        {
            if (request == null)
            {
                return Failure("评论参数不能为空。");
            }

            try
            {
                WeixinCommentOperationResult result;
                switch (action)
                {
                    case "mark":
                        result = await _comments.MarkAsync(
                            request.AccountId,
                            request.MsgDataId,
                            request.Index,
                            request.UserCommentId,
                            GetOperatorName()).ConfigureAwait(false);
                        break;
                    case "unmark":
                        result = await _comments.UnmarkAsync(
                            request.AccountId,
                            request.MsgDataId,
                            request.Index,
                            request.UserCommentId,
                            GetOperatorName()).ConfigureAwait(false);
                        break;
                    case "delete":
                        result = await _comments.DeleteAsync(
                            request.AccountId,
                            request.MsgDataId,
                            request.Index,
                            request.UserCommentId,
                            GetOperatorName()).ConfigureAwait(false);
                        break;
                    case "reply":
                        var reply = request as CommentReplyRequest;
                        if (reply == null)
                        {
                            return Failure("回复内容不能为空。");
                        }
                        result = await _comments.ReplyAsync(
                            reply.AccountId,
                            reply.MsgDataId,
                            reply.Index,
                            reply.UserCommentId,
                            reply.Content,
                            GetOperatorName()).ConfigureAwait(false);
                        break;
                    case "reply-delete":
                        result = await _comments.DeleteReplyAsync(
                            request.AccountId,
                            request.MsgDataId,
                            request.Index,
                            request.UserCommentId,
                            GetOperatorName()).ConfigureAwait(false);
                        break;
                    default:
                        return Failure("不支持的评论操作。");
                }

                return OperationResponse(result);
            }
            catch (Exception ex)
            {
                return Failure(ex.Message);
            }
        }

        private IActionResult OperationResponse(WeixinCommentOperationResult result)
            => Ok(
                new
                {
                    action = result.Action,
                    errorCode = result.ErrorCode
                },
                result.Success,
                result.Success ? "评论操作成功。" : result.ErrorMessage);

        private IActionResult Failure(string message)
            => Ok(new { }, false, message);

        private string GetOperatorName()
            => User?.Identity?.Name;

        public class CommentArticleRequest
        {
            public int AccountId { get; set; }
            public uint MsgDataId { get; set; }
            public uint? Index { get; set; }
        }

        public class CommentRequest : CommentArticleRequest
        {
            public uint UserCommentId { get; set; }
        }

        public sealed class CommentReplyRequest : CommentRequest
        {
            public string Content { get; set; }
        }
    }
}

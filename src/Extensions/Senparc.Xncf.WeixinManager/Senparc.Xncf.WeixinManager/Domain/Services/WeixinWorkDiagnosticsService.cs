/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinWorkDiagnosticsService.cs
    File description: Read-only WeCom directory and application diagnostics.

    Created by: Senparc - 20261226

----------------------------------------------------------------*/

using Senparc.Weixin;
using Senparc.Weixin.Entities;
using Senparc.Weixin.Work.AdvancedAPIs;
using Senparc.Weixin.Work.Containers;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using WorkApp = Senparc.Weixin.Work.AdvancedAPIs.App;
using WorkMailList = Senparc.Weixin.Work.AdvancedAPIs.MailList;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    /// <summary>
    /// Reads the configured WeCom directory and application inventory without
    /// persisting or returning access tokens or other credentials.
    /// </summary>
    public sealed class WeixinWorkDiagnosticsService
    {
        private const int MemberIdPageSize = 1000;
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinAuditLogService _audit;

        public WeixinWorkDiagnosticsService(
            WeixinPlatformAccountService accounts,
            WeixinAuditLogService audit)
        {
            _accounts = accounts ?? throw new ArgumentNullException(nameof(accounts));
            _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        }

        /// <summary>
        /// Reads departments, all member IDs (following the SDK cursor), and the
        /// application list for one enabled Work Weixin account.
        /// </summary>
        public async Task<WeixinWorkDiagnostics> GetDiagnosticsAsync(
            int accountId, string operatorName)
        {
            var account = await _accounts.GetObjectAsync(
                z => z.Id == accountId && z.PlatformType == PlatformType.Work)
                .ConfigureAwait(false);
            if (account == null)
            {
                throw new InvalidOperationException(
                    "未找到企业微信配置，请先在微信统一配置中创建企业微信账号。");
            }

            if (!account.Enabled)
            {
                throw new InvalidOperationException("企业微信配置已停用，无法读取目录诊断。");
            }

            var secret = _accounts.Unprotect(account.WeixinCorpSecretProtected);
            if (string.IsNullOrWhiteSpace(account.WeixinCorpId) ||
                string.IsNullOrWhiteSpace(secret))
            {
                throw new InvalidOperationException(
                    "企业微信配置不完整，请配置 CorpId 和企业微信 Secret。");
            }

            const string action = "work-weixin.diagnostics";
            try
            {
                await AccessTokenContainer.RegisterAsync(account.WeixinCorpId, secret)
                    .ConfigureAwait(false);
                var tokenResult = await AccessTokenContainer.GetTokenResultAsync(
                    account.WeixinCorpId, secret, true).ConfigureAwait(false);
                EnsureToken(tokenResult);

                var departmentsResult = await MailListApi.GetDepartmentListAsync(
                    tokenResult.access_token).ConfigureAwait(false);
                EnsureSuccess(departmentsResult, "部门列表");

                var appsResult = await AppApi.GetAppListAsync(
                    tokenResult.access_token).ConfigureAwait(false);
                EnsureSuccess(appsResult, "应用列表");

                var memberIds = await GetAllMemberIdsAsync(tokenResult.access_token)
                    .ConfigureAwait(false);

                var result = new WeixinWorkDiagnostics(
                    account.Id,
                    account.Name,
                    account.WeixinCorpId,
                    DateTimeOffset.UtcNow,
                    (departmentsResult.department ?? new List<WorkMailList.DepartmentList>())
                        .Select(z => new WeixinWorkDepartment(
                            z.id, z.name, z.parentid, z.order))
                        .ToList(),
                    memberIds,
                    (appsResult.agentlist ?? new List<WorkApp.GetAppList_AppInfo>())
                        .Select(z => new WeixinWorkApplication(
                            z.agentid, z.name, z.square_logo_url))
                        .ToList());

                await RecordAuditAsync(
                    account,
                    operatorName,
                    action,
                    true,
                    $"departments={result.Departments.Count};members={result.MemberIds.Count};apps={result.Applications.Count}",
                    null).ConfigureAwait(false);
                return result;
            }
            catch (Exception ex)
            {
                await RecordAuditAsync(
                    account,
                    operatorName,
                    action,
                    false,
                    null,
                    GetAuditErrorCode(ex)).ConfigureAwait(false);
                throw;
            }
        }

        private static async Task<IReadOnlyList<WeixinWorkMemberId>> GetAllMemberIdsAsync(
            string accessToken)
        {
            var memberIds = new List<WeixinWorkMemberId>();
            var cursor = string.Empty;
            var seenCursors = new HashSet<string>(StringComparer.Ordinal);

            while (true)
            {
                var result = await MailListApi.GetMemberIdListAsync(
                    accessToken, cursor, MemberIdPageSize).ConfigureAwait(false);
                EnsureSuccess(result, "成员 ID 列表");

                if (result.dept_user != null)
                {
                    memberIds.AddRange(result.dept_user.Select(z =>
                        new WeixinWorkMemberId(z.userid, z.department)));
                }

                if (string.IsNullOrWhiteSpace(result.next_cursor))
                {
                    return memberIds;
                }

                if (!seenCursors.Add(result.next_cursor))
                {
                    throw new InvalidOperationException(
                        "企业微信成员 ID 列表返回了重复游标，已停止同步以避免无限请求。");
                }

                cursor = result.next_cursor;
            }
        }

        private static void EnsureToken(IAccessTokenResult tokenResult)
        {
            if (tokenResult == null || string.IsNullOrWhiteSpace(tokenResult.access_token))
            {
                throw new InvalidOperationException(
                    "企业微信访问令牌接口未返回有效 AccessToken。");
            }
        }

        private static void EnsureSuccess(WorkJsonResult result, string operation)
        {
            if (result == null)
            {
                throw new InvalidOperationException(
                    $"企业微信{operation}接口未返回结果。");
            }

            var errorCode = Convert.ToInt32(result.errcode, CultureInfo.InvariantCulture);
            if (errorCode != 0)
            {
                throw new WeixinWorkDiagnosticsException(
                    operation, errorCode, result.errmsg);
            }
        }

        private async Task RecordAuditAsync(
            WeixinPlatformAccount account,
            string operatorName,
            string action,
            bool success,
            string detail,
            string errorCode)
        {
            await _audit.RecordAsync(
                account.Id,
                PlatformType.Work,
                operatorName,
                action,
                success,
                detail,
                errorCode).ConfigureAwait(false);
        }

        private static string GetAuditErrorCode(Exception exception)
            => exception is WeixinWorkDiagnosticsException workException
                ? workException.ErrorCode.ToString(CultureInfo.InvariantCulture)
                : exception.GetType().Name;
    }

    public sealed record WeixinWorkDiagnostics(
        int AccountId,
        string AccountName,
        string CorpId,
        DateTimeOffset CheckedAt,
        IReadOnlyList<WeixinWorkDepartment> Departments,
        IReadOnlyList<WeixinWorkMemberId> MemberIds,
        IReadOnlyList<WeixinWorkApplication> Applications);

    public sealed record WeixinWorkDepartment(
        long Id,
        string Name,
        long ParentId,
        long Order);

    public sealed record WeixinWorkMemberId(
        string UserId,
        int DepartmentId);

    public sealed record WeixinWorkApplication(
        string AgentId,
        string Name,
        string LogoUrl);

    public sealed class WeixinWorkDiagnosticsException : InvalidOperationException
    {
        public WeixinWorkDiagnosticsException(
            string operation, int errorCode, string errorMessage)
            : base(BuildMessage(operation, errorCode, errorMessage))
        {
            Operation = operation;
            ErrorCode = errorCode;
        }

        public string Operation { get; }
        public int ErrorCode { get; }

        private static string BuildMessage(
            string operation, int errorCode, string errorMessage)
            => $"企业微信{operation}失败（错误码 {errorCode}）："
                + (string.IsNullOrWhiteSpace(errorMessage)
                    ? "SDK 未提供错误信息。"
                    : errorMessage);
    }
}

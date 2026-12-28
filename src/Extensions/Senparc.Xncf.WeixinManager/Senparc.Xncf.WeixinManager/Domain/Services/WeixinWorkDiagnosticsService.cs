/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinWorkDiagnosticsService.cs
    File description: Read-only WeCom diagnostics and bounded member/contact operator workflow.

    Created by: Senparc - 20261226

    Modified by: Senparc - 20261226
    Change description: Add audited member detail/list and external-contact inventory operations.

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
    /// persisting or returning access tokens or other credentials. It also
    /// exposes the bounded member/contact operator operations used by the
    /// WorkWeixin administration page.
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

        /// <summary>
        /// Reads the detailed members in one department. The caller must provide
        /// the department explicitly so an operator cannot accidentally request
        /// the entire directory from this workflow.
        /// </summary>
        public async Task<WeixinWorkMemberList> GetMemberListAsync(
            int accountId,
            long departmentId,
            bool includeChildren,
            string operatorName)
        {
            WeixinPlatformAccount account = null;
            const string action = "work-weixin.member-list";
            try
            {
                account = await GetWorkAccountAsync(accountId).ConfigureAwait(false);
                EnsureEnabledWorkAccount(account);
                WeixinWorkOperatorValidation.ValidateDepartmentId(departmentId);
                var accessToken = await GetAccessTokenAsync(account).ConfigureAwait(false);
                var response = await MailListApi.GetDepartmentMemberInfoAsync(
                    accessToken, departmentId, includeChildren ? 1 : 0).ConfigureAwait(false);
                EnsureSuccess(response, "成员列表");

                var members = (response.userlist ?? new List<WorkMailList.GetMemberResult>())
                    .Select(ToMemberSummary)
                    .ToList();
                var result = new WeixinWorkMemberList(
                    account.Id,
                    account.Name,
                    departmentId,
                    includeChildren,
                    DateTimeOffset.UtcNow,
                    members);

                await RecordAuditAsync(
                    account,
                    operatorName,
                    action,
                    true,
                    $"department={departmentId};includeChildren={includeChildren};members={members.Count}",
                    null).ConfigureAwait(false);
                return result;
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(account, accountId, operatorName, action, ex)
                    .ConfigureAwait(false);
                throw;
            }
        }

        /// <summary>
        /// Reads one member's full directory profile.
        /// </summary>
        public async Task<WeixinWorkMemberDetail> GetMemberDetailAsync(
            int accountId,
            string userId,
            string operatorName)
        {
            WeixinPlatformAccount account = null;
            const string action = "work-weixin.member-detail";
            try
            {
                account = await GetWorkAccountAsync(accountId).ConfigureAwait(false);
                EnsureEnabledWorkAccount(account);
                userId = WeixinWorkOperatorValidation.NormalizeUserId(userId, "成员 UserId");
                var accessToken = await GetAccessTokenAsync(account).ConfigureAwait(false);
                var response = await MailListApi.GetMemberAsync(
                    accessToken, userId).ConfigureAwait(false);
                EnsureSuccess(response, "成员详情");
                if (response == null)
                {
                    throw new InvalidOperationException("企业微信成员详情接口未返回成员。");
                }

                var result = ToMemberDetail(account, response);
                await RecordAuditAsync(
                    account,
                    operatorName,
                    action,
                    true,
                    $"userId={userId}",
                    null).ConfigureAwait(false);
                return result;
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(account, accountId, operatorName, action, ex)
                    .ConfigureAwait(false);
                throw;
            }
        }

        /// <summary>
        /// Lists a member's external contacts and reads their current details.
        /// The maximum is deliberately bounded because the SDK's list endpoint
        /// returns identifiers without pagination.
        /// </summary>
        public async Task<WeixinWorkContactInventory> GetContactInventoryAsync(
            int accountId,
            string ownerUserId,
            int maxContacts,
            string operatorName)
        {
            WeixinPlatformAccount account = null;
            const string action = "work-weixin.contact-inventory";
            try
            {
                account = await GetWorkAccountAsync(accountId).ConfigureAwait(false);
                EnsureEnabledWorkAccount(account);
                ownerUserId = WeixinWorkOperatorValidation.NormalizeUserId(ownerUserId, "成员 UserId");
                WeixinWorkOperatorValidation.ValidateContactLimit(maxContacts);

                var accessToken = await GetAccessTokenAsync(account).ConfigureAwait(false);
                var listResponse = await ExternalApi.GetExternalContactListAsync(
                    accessToken, ownerUserId).ConfigureAwait(false);
                EnsureSuccess(listResponse, "客户联系人列表");

                var externalUserIds = listResponse.external_userid
                    ?? new List<string>();
                var truncated = externalUserIds.Count > maxContacts;
                var contacts = new List<WeixinWorkExternalContact>();
                foreach (var externalUserId in externalUserIds.Take(maxContacts))
                {
                    var normalizedExternalUserId = WeixinWorkOperatorValidation.NormalizeUserId(
                        externalUserId, "外部联系人 UserId");
                    var detailResponse = await ExternalApi.GetExternalContactInfoAsync(
                        accessToken, normalizedExternalUserId).ConfigureAwait(false);
                    EnsureSuccess(detailResponse, "客户联系人详情");
                    if (detailResponse?.external_contact == null)
                    {
                        throw new InvalidOperationException(
                            "企业微信客户联系人详情接口未返回联系人。");
                    }

                    var contact = detailResponse.external_contact;
                    var normalizedContactUserId = WeixinWorkOperatorValidation.NormalizeUserId(
                        contact.external_userid, "外部联系人 UserId");
                    var follow = (detailResponse.follow_user ?? Array.Empty<
                        Senparc.Weixin.Work.AdvancedAPIs.External.Follow_User>())
                        .FirstOrDefault(z => z.userid == ownerUserId)
                        ?? detailResponse.follow_user?.FirstOrDefault();
                    contacts.Add(new WeixinWorkExternalContact(
                        normalizedContactUserId,
                        contact.name,
                        contact.avatar,
                        contact.type,
                        contact.gender,
                        contact.unionid,
                        ownerUserId,
                        follow?.remark,
                        follow?.description,
                        follow?.createtime ?? 0,
                        follow?.add_way ?? 0,
                        follow?.remark_corp_name,
                        follow?.oper_userid,
                        follow?.state,
                        follow?.tags?.Where(z => z != null)
                            .Select(z => z.tag_id).Where(z => !string.IsNullOrWhiteSpace(z))
                            .ToArray() ?? Array.Empty<string>()));
                }

                var result = new WeixinWorkContactInventory(
                    account.Id,
                    account.Name,
                    ownerUserId,
                    DateTimeOffset.UtcNow,
                    contacts,
                    truncated);
                await RecordAuditAsync(
                    account,
                    operatorName,
                    action,
                    true,
                    $"owner={ownerUserId};contacts={contacts.Count};truncated={truncated}",
                    null).ConfigureAwait(false);
                return result;
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(account, accountId, operatorName, action, ex)
                    .ConfigureAwait(false);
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

        public async Task<WeixinWorkRecipient[]> GetRecipientsAsync(int accountId, string kind, long departmentId, string operatorName)
        {
            if (kind == "members")
            {
                var list = await GetMemberListAsync(accountId, departmentId, false, operatorName);
                return list.Members.Select(x => new WeixinWorkRecipient(x.UserId, x.Name)).ToArray();
            }
            if (kind != "departments" && kind != "tags")
                throw new ArgumentException(nameof(kind));

            var action = "work.recipients." + kind;
            WeixinPlatformAccount account = null;
            try
            {
                account = await GetWorkAccountAsync(accountId);
                EnsureEnabledWorkAccount(account);
                var token = await GetAccessTokenAsync(account);
                WeixinWorkRecipient[] items;
                if (kind == "departments")
                {
                    var result = await MailListApi.GetDepartmentListAsync(token);
                    EnsureSuccess(result, kind);
                    items = result.department?.Select(x => new WeixinWorkRecipient(x.id.ToString(), x.name)).ToArray();
                }
                else
                {
                    var result = await MailListApi.GetTagListAsync(token);
                    EnsureSuccess(result, kind);
                    items = result.taglist?.Select(x => new WeixinWorkRecipient(x.tagid.ToString(), x.tagname)).ToArray();
                }
                items ??= Array.Empty<WeixinWorkRecipient>();
                await RecordAuditAsync(account, operatorName, action, true, $"count={items.Length}", null);
                return items;
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(account, accountId, operatorName, action, ex);
                throw;
            }
        }

        private async Task<WeixinPlatformAccount> GetWorkAccountAsync(int accountId)
        {
            var account = await _accounts.GetObjectAsync(
                z => z.Id == accountId && z.PlatformType == PlatformType.Work)
                .ConfigureAwait(false);
            if (account == null)
            {
                throw new InvalidOperationException(
                    "未找到企业微信配置，请先在微信统一配置中创建企业微信账号。");
            }

            return account;
        }

        private static void EnsureEnabledWorkAccount(WeixinPlatformAccount account)
        {
            if (!account.Enabled)
            {
                throw new InvalidOperationException("企业微信配置已停用，无法读取目录数据。");
            }
        }

        private async Task<string> GetAccessTokenAsync(WeixinPlatformAccount account)
        {
            var secret = _accounts.Unprotect(account.WeixinCorpSecretProtected);
            if (string.IsNullOrWhiteSpace(account.WeixinCorpId) ||
                string.IsNullOrWhiteSpace(secret))
            {
                throw new InvalidOperationException(
                    "企业微信配置不完整，请配置 CorpId 和企业微信 Secret。");
            }

            await AccessTokenContainer.RegisterAsync(account.WeixinCorpId, secret)
                .ConfigureAwait(false);
            var tokenResult = await AccessTokenContainer.GetTokenResultAsync(
                account.WeixinCorpId, secret, true).ConfigureAwait(false);
            EnsureToken(tokenResult);
            return tokenResult.access_token;
        }

        private async Task RecordFailureAsync(
            WeixinPlatformAccount account,
            int accountId,
            string operatorName,
            string action,
            Exception exception)
        {
            await _audit.RecordAsync(
                account?.Id ?? accountId,
                PlatformType.Work,
                operatorName,
                action,
                false,
                null,
                GetAuditErrorCode(exception)).ConfigureAwait(false);
        }

        private static WeixinWorkMemberSummary ToMemberSummary(
            WorkMailList.GetMemberResult member)
        {
            if (member == null || string.IsNullOrWhiteSpace(member.userid))
            {
                throw new InvalidOperationException("企业微信成员列表返回了无效成员。");
            }

            return new WeixinWorkMemberSummary(
                member.userid,
                member.name,
                member.position,
                member.mobile,
                member.email,
                member.status,
                member.enable,
                member.department ?? Array.Empty<long>());
        }

        private static WeixinWorkMemberDetail ToMemberDetail(
            WeixinPlatformAccount account,
            WorkMailList.GetMemberResult member)
        {
            return new WeixinWorkMemberDetail(
                account.Id,
                account.Name,
                member.userid,
                member.name,
                member.english_name,
                member.position,
                member.mobile,
                member.telephone,
                member.email,
                member.biz_mail,
                member.gender,
                member.status,
                member.enable,
                member.department ?? Array.Empty<long>(),
                member.direct_leader ?? Array.Empty<string>(),
                member.avatar,
                member.alias,
                member.address,
                DateTimeOffset.UtcNow);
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

    /// <summary>
    /// Validation shared by the operator endpoints and their administrative page.
    /// Keeping these limits explicit prevents an accidental unbounded directory
    /// or contact read.
    /// </summary>
    public static class WeixinWorkOperatorValidation
    {
        public const int MaximumContactInventorySize = 200;

        public static void ValidateDepartmentId(long departmentId)
        {
            if (departmentId < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(departmentId), "部门 ID 必须是大于 0 的整数。");
            }
        }

        public static string NormalizeUserId(string userId, string fieldName)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new ArgumentException($"{fieldName}不能为空。", nameof(userId));
            }

            var normalized = userId.Trim();
            if (normalized.Length > 64 ||
                normalized.Any(char.IsWhiteSpace) ||
                normalized.Any(char.IsControl))
            {
                throw new ArgumentException(
                    $"{fieldName}长度不能超过 64 个字符且不能包含空白或控制字符。",
                    nameof(userId));
            }

            return normalized;
        }

        public static void ValidateContactLimit(int maxContacts)
        {
            if (maxContacts < 1 || maxContacts > MaximumContactInventorySize)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxContacts),
                    $"客户联系人库存数量必须在 1 到 {MaximumContactInventorySize} 之间。");
            }
        }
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

    public sealed record WeixinWorkRecipient(string Id, string Name);

    public sealed record WeixinWorkMemberList(
        int AccountId,
        string AccountName,
        long DepartmentId,
        bool IncludeChildren,
        DateTimeOffset RetrievedAt,
        IReadOnlyList<WeixinWorkMemberSummary> Members);

    public sealed record WeixinWorkMemberSummary(
        string UserId,
        string Name,
        string Position,
        string Mobile,
        string Email,
        int Status,
        int Enable,
        IReadOnlyList<long> DepartmentIds);

    public sealed record WeixinWorkMemberDetail(
        int AccountId,
        string AccountName,
        string UserId,
        string Name,
        string EnglishName,
        string Position,
        string Mobile,
        string Telephone,
        string Email,
        string BusinessEmail,
        int Gender,
        int Status,
        int Enable,
        IReadOnlyList<long> DepartmentIds,
        IReadOnlyList<string> DirectLeaders,
        string Avatar,
        string Alias,
        string Address,
        DateTimeOffset RetrievedAt);

    public sealed record WeixinWorkContactInventory(
        int AccountId,
        string AccountName,
        string OwnerUserId,
        DateTimeOffset RetrievedAt,
        IReadOnlyList<WeixinWorkExternalContact> Contacts,
        bool Truncated);

    public sealed record WeixinWorkExternalContact(
        string ExternalUserId,
        string Name,
        string Avatar,
        int Type,
        int Gender,
        string UnionId,
        string OwnerUserId,
        string Remark,
        string Description,
        long CreatedTime,
        int AddWay,
        string RemarkCorpName,
        string OperatorUserId,
        string State,
        IReadOnlyList<string> TagIds);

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

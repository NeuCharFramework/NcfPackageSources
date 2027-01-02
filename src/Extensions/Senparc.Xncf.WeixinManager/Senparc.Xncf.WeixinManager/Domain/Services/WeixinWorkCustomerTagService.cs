/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinWorkCustomerTagService.cs
    File description: WeCom external-contact customer tag operator workflow.

    Created by: Senparc - 20261227

    Modified by: Senparc - 20261227
    Change description: v1.1.0-preview.9 Expand WeixinManager platform administration and operational workflows.

----------------------------------------------------------------*/

using Senparc.Weixin;
using Senparc.Weixin.Entities;
using Senparc.Weixin.Work.AdvancedAPIs.CustomerTag;
using Senparc.Weixin.Work.Containers;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    /// <summary>Provides the configured Work account and an access token for tag operations.</summary>
    public interface IWeixinWorkCustomerTagAccountProvider
    {
        Task<WeixinPlatformAccount> GetAsync(int accountId);

        Task<string> GetAccessTokenAsync(WeixinPlatformAccount account);
    }

    /// <summary>Adapts protected WeixinManager credentials to the Work tag workflow.</summary>
    public sealed class WeixinWorkCustomerTagAccountProvider
        : IWeixinWorkCustomerTagAccountProvider
    {
        private readonly WeixinPlatformAccountService _accounts;

        public WeixinWorkCustomerTagAccountProvider(WeixinPlatformAccountService accounts)
        {
            _accounts = accounts ?? throw new ArgumentNullException(nameof(accounts));
        }

        public Task<WeixinPlatformAccount> GetAsync(int accountId)
            => _accounts.GetObjectAsync(
                z => z.Id == accountId && z.PlatformType == PlatformType.Work);

        public async Task<string> GetAccessTokenAsync(WeixinPlatformAccount account)
        {
            if (account == null)
            {
                throw new InvalidOperationException("企业微信配置不存在。");
            }

            var secret = _accounts.Unprotect(account.WeixinCorpSecretProtected);
            if (string.IsNullOrWhiteSpace(account.WeixinCorpId)
                || string.IsNullOrWhiteSpace(secret))
            {
                throw new InvalidOperationException(
                    "企业微信配置不完整，请配置 CorpId 和企业微信 Secret。");
            }

            await AccessTokenContainer.RegisterAsync(account.WeixinCorpId, secret)
                .ConfigureAwait(false);
            var tokenResult = await AccessTokenContainer.GetTokenResultAsync(
                account.WeixinCorpId, secret, true).ConfigureAwait(false);
            if (tokenResult == null || string.IsNullOrWhiteSpace(tokenResult.access_token))
            {
                throw new InvalidOperationException(
                    "企业微信访问令牌接口未返回有效 AccessToken。");
            }

            return tokenResult.access_token;
        }
    }

    /// <summary>Defines the installed Senparc.Weixin.Work customer-tag API surface.</summary>
    public interface IWeixinWorkCustomerTagApiClient
    {
        Task<GetCorpTagListResult> GetCustomerTagListAsync(
            string accessToken,
            int timeOut);

        Task<AddCorpCustomerTagResult> AddCustomerTagAsync(
            string accessToken,
            CorpTagGroup request,
            int timeOut);

        Task<WorkJsonResult> EditCustomerTagAsync(
            string accessToken,
            EditCorpCustomerTagRequest request,
            int timeOut);

        Task<WorkJsonResult> DeleteCustomerTagAsync(
            string accessToken,
            DeleteCorpCustomerTagRequest request,
            int timeOut);

        Task<WorkJsonResult> MarkTagsAsync(
            string accessToken,
            ExternalContactMarkTagRequest request,
            int timeOut);
    }

    /// <summary>Calls only the customer-tag APIs present in Senparc.Weixin.Work.</summary>
    public sealed class SenparcWeixinWorkCustomerTagApiClient
        : IWeixinWorkCustomerTagApiClient
    {
        public Task<GetCorpTagListResult> GetCustomerTagListAsync(
            string accessToken,
            int timeOut)
            => CustomerTagApi.GetCustomerTagListAsync(accessToken, timeOut);

        public Task<AddCorpCustomerTagResult> AddCustomerTagAsync(
            string accessToken,
            CorpTagGroup request,
            int timeOut)
            => CustomerTagApi.AddCorpCustomerTagAsync(accessToken, request, timeOut);

        public Task<WorkJsonResult> EditCustomerTagAsync(
            string accessToken,
            EditCorpCustomerTagRequest request,
            int timeOut)
            => CustomerTagApi.EditCorpCustomerTagAsync(accessToken, request, timeOut);

        public Task<WorkJsonResult> DeleteCustomerTagAsync(
            string accessToken,
            DeleteCorpCustomerTagRequest request,
            int timeOut)
            => CustomerTagApi.DeleteCorpCustomerTagAsync(accessToken, request, timeOut);

        public Task<WorkJsonResult> MarkTagsAsync(
            string accessToken,
            ExternalContactMarkTagRequest request,
            int timeOut)
            => CustomerTagApi.ExternalContactMarkTagAsync(accessToken, request, timeOut);
    }

    /// <summary>Allows the customer-tag workflow to persist account-scoped audit records.</summary>
    public interface IWeixinWorkCustomerTagAuditSink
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

    /// <summary>Persists customer-tag audit records in the shared Weixin audit table.</summary>
    public sealed class WeixinWorkCustomerTagAuditLogSink
        : IWeixinWorkCustomerTagAuditSink
    {
        private readonly WeixinAuditLogService _audit;

        public WeixinWorkCustomerTagAuditLogSink(WeixinAuditLogService audit)
        {
            _audit = audit ?? throw new ArgumentNullException(nameof(audit));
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

    /// <summary>
    /// Manages the external-contact tag catalog and applies/removes tags for one
    /// external contact. No tag state is persisted locally.
    /// </summary>
    public sealed class WeixinWorkCustomerTagService
    {
        public const int DefaultTimeout = 15000;
        private const string ListAction = "work-weixin.customer-tag.list";
        private const string CreateAction = "work-weixin.customer-tag.create";
        private const string UpdateAction = "work-weixin.customer-tag.update";
        private const string DeleteAction = "work-weixin.customer-tag.delete";
        private const string MarkAction = "work-weixin.customer-tag.mark";

        private readonly IWeixinWorkCustomerTagAccountProvider _accounts;
        private readonly IWeixinWorkCustomerTagApiClient _api;
        private readonly IWeixinWorkCustomerTagAuditSink _audit;

        public WeixinWorkCustomerTagService(
            IWeixinWorkCustomerTagAccountProvider accounts,
            IWeixinWorkCustomerTagApiClient api,
            IWeixinWorkCustomerTagAuditSink audit)
        {
            _accounts = accounts ?? throw new ArgumentNullException(nameof(accounts));
            _api = api ?? throw new ArgumentNullException(nameof(api));
            _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        }

        public async Task<WeixinWorkCustomerTagList> ListAsync(
            int accountId,
            string operatorName)
        {
            WeixinPlatformAccount account = null;
            try
            {
                account = await GetOperationalAccountAsync(accountId).ConfigureAwait(false);
                var accessToken = await _accounts.GetAccessTokenAsync(account)
                    .ConfigureAwait(false);
                var response = await _api.GetCustomerTagListAsync(
                    accessToken, DefaultTimeout).ConfigureAwait(false);
                EnsureSuccess(response, "客户标签列表");

                var groups = (response.tag_group ?? new List<CorpTagGroup>())
                    .Where(z => z != null && !z.deleted)
                    .Select(ToGroup)
                    .ToList();
                var result = new WeixinWorkCustomerTagList(
                    account.Id,
                    account.Name,
                    DateTimeOffset.UtcNow,
                    groups);
                await RecordAsync(
                    account,
                    operatorName,
                    ListAction,
                    true,
                    $"groups={groups.Count};tags={groups.Sum(z => z.Tags.Count)}",
                    null).ConfigureAwait(false);
                return result;
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(account, accountId, operatorName, ListAction, ex)
                    .ConfigureAwait(false);
                throw;
            }
        }

        public async Task<WeixinWorkCustomerTagCreate> CreateAsync(
            int accountId,
            string groupId,
            string groupName,
            IEnumerable<string> tagNames,
            long groupOrder,
            long tagOrder,
            string operatorName)
        {
            WeixinPlatformAccount account = null;
            try
            {
                account = await GetOperationalAccountAsync(accountId).ConfigureAwait(false);
                groupId = WeixinWorkCustomerTagValidation.NormalizeOptionalId(
                    groupId, "标签组 ID");
                groupName = WeixinWorkCustomerTagValidation.NormalizeOptionalName(
                    groupName, "标签组名称");
                if (groupId == null && groupName == null)
                {
                    throw new ArgumentException(
                        "创建新标签组时必须填写标签组名称；向已有标签组添加标签时请选择标签组。");
                }

                var normalizedTagNames =
                    WeixinWorkCustomerTagValidation.NormalizeTagNames(tagNames);
                groupOrder = WeixinWorkCustomerTagValidation.NormalizeOrder(
                    groupOrder, "标签组排序");
                tagOrder = WeixinWorkCustomerTagValidation.NormalizeOrder(
                    tagOrder, "标签排序");

                var accessToken = await _accounts.GetAccessTokenAsync(account)
                    .ConfigureAwait(false);
                var response = await _api.AddCustomerTagAsync(
                    accessToken,
                    new CorpTagGroup
                    {
                        group_id = groupId,
                        group_name = groupName,
                        order = groupOrder,
                        tag = normalizedTagNames
                            .Select(name => new CorpTag { name = name, order = tagOrder })
                            .ToList()
                    },
                    DefaultTimeout).ConfigureAwait(false);
                EnsureSuccess(response, "客户标签创建");
                if (response.tag_group == null)
                {
                    throw new InvalidOperationException(
                        "企业微信客户标签创建接口未返回标签组。");
                }

                var result = new WeixinWorkCustomerTagCreate(
                    account.Id, ToGroup(response.tag_group));
                await RecordAsync(
                    account,
                    operatorName,
                    CreateAction,
                    true,
                    $"group={groupId ?? "(new)"};tags={string.Join(",", normalizedTagNames)}",
                    null).ConfigureAwait(false);
                return result;
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(account, accountId, operatorName, CreateAction, ex)
                    .ConfigureAwait(false);
                throw;
            }
        }

        public async Task<WeixinWorkCustomerTagUpdate> UpdateAsync(
            int accountId,
            string id,
            string name,
            int order,
            string operatorName)
        {
            WeixinPlatformAccount account = null;
            try
            {
                account = await GetOperationalAccountAsync(accountId).ConfigureAwait(false);
                id = WeixinWorkCustomerTagValidation.NormalizeId(id, "标签或标签组 ID");
                name = WeixinWorkCustomerTagValidation.NormalizeOptionalName(
                    name, "标签或标签组名称");
                WeixinWorkCustomerTagValidation.NormalizeOrder(order, "排序");

                var accessToken = await _accounts.GetAccessTokenAsync(account)
                    .ConfigureAwait(false);
                var response = await _api.EditCustomerTagAsync(
                    accessToken,
                    new EditCorpCustomerTagRequest
                    {
                        id = id,
                        name = name,
                        order = order
                    },
                    DefaultTimeout).ConfigureAwait(false);
                EnsureSuccess(response, "客户标签更新");

                var result = new WeixinWorkCustomerTagUpdate(
                    account.Id, id, name, order);
                await RecordAsync(
                    account,
                    operatorName,
                    UpdateAction,
                    true,
                    $"id={id};name={name ?? "(unchanged)"};order={order}",
                    null).ConfigureAwait(false);
                return result;
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(account, accountId, operatorName, UpdateAction, ex)
                    .ConfigureAwait(false);
                throw;
            }
        }

        public async Task<WeixinWorkCustomerTagDelete> DeleteAsync(
            int accountId,
            IEnumerable<string> tagIds,
            IEnumerable<string> groupIds,
            bool confirmed,
            string operatorName)
        {
            WeixinPlatformAccount account = null;
            try
            {
                account = await GetOperationalAccountAsync(accountId).ConfigureAwait(false);
                if (!confirmed)
                {
                    throw new InvalidOperationException(
                        "删除客户标签或标签组前必须明确确认。");
                }

                var normalizedTagIds = WeixinWorkCustomerTagValidation.NormalizeIds(
                    tagIds, "标签 ID");
                var normalizedGroupIds = WeixinWorkCustomerTagValidation.NormalizeIds(
                    groupIds, "标签组 ID");
                WeixinWorkCustomerTagValidation.ValidateDelete(
                    normalizedTagIds, normalizedGroupIds);

                var accessToken = await _accounts.GetAccessTokenAsync(account)
                    .ConfigureAwait(false);
                var response = await _api.DeleteCustomerTagAsync(
                    accessToken,
                    new DeleteCorpCustomerTagRequest
                    {
                        tag_id = normalizedTagIds.ToList(),
                        group_id = normalizedGroupIds.ToList()
                    },
                    DefaultTimeout).ConfigureAwait(false);
                EnsureSuccess(response, "客户标签删除");

                var result = new WeixinWorkCustomerTagDelete(
                    account.Id, normalizedTagIds, normalizedGroupIds);
                await RecordAsync(
                    account,
                    operatorName,
                    DeleteAction,
                    true,
                    $"tags={string.Join(",", normalizedTagIds)};"
                        + $"groups={string.Join(",", normalizedGroupIds)}",
                    null).ConfigureAwait(false);
                return result;
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(account, accountId, operatorName, DeleteAction, ex)
                    .ConfigureAwait(false);
                throw;
            }
        }

        public async Task<WeixinWorkCustomerTagMutation> MarkTagsAsync(
            int accountId,
            string ownerUserId,
            string externalUserId,
            IEnumerable<string> addTagIds,
            IEnumerable<string> removeTagIds,
            string operatorName)
        {
            WeixinPlatformAccount account = null;
            try
            {
                account = await GetOperationalAccountAsync(accountId).ConfigureAwait(false);
                ownerUserId = WeixinWorkCustomerTagValidation.NormalizeId(
                    ownerUserId, "成员 UserId");
                externalUserId = WeixinWorkCustomerTagValidation.NormalizeId(
                    externalUserId, "外部联系人 UserId");
                var addTags = WeixinWorkCustomerTagValidation.NormalizeTagIds(addTagIds);
                var removeTags = WeixinWorkCustomerTagValidation.NormalizeTagIds(removeTagIds);
                WeixinWorkCustomerTagValidation.ValidateMutation(addTags, removeTags);

                var accessToken = await _accounts.GetAccessTokenAsync(account)
                    .ConfigureAwait(false);
                var response = await _api.MarkTagsAsync(
                    accessToken,
                    new ExternalContactMarkTagRequest
                    {
                        userid = ownerUserId,
                        external_userid = externalUserId,
                        add_tag = addTags.ToList(),
                        remove_tag = removeTags.ToList()
                    },
                    DefaultTimeout).ConfigureAwait(false);
                EnsureSuccess(response, "客户联系人标签更新");

                var result = new WeixinWorkCustomerTagMutation(
                    account.Id,
                    ownerUserId,
                    externalUserId,
                    addTags,
                    removeTags);
                await RecordAsync(
                    account,
                    operatorName,
                    MarkAction,
                    true,
                    $"owner={ownerUserId};external={externalUserId};"
                        + $"add={string.Join(",", addTags)};remove={string.Join(",", removeTags)}",
                    null).ConfigureAwait(false);
                return result;
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(account, accountId, operatorName, MarkAction, ex)
                    .ConfigureAwait(false);
                throw;
            }
        }

        private async Task<WeixinPlatformAccount> GetOperationalAccountAsync(int accountId)
        {
            var account = await _accounts.GetAsync(accountId).ConfigureAwait(false);
            if (account == null)
            {
                throw new InvalidOperationException(
                    "未找到企业微信配置，请先在微信统一配置中创建企业微信账号。");
            }

            if (account.PlatformType != PlatformType.Work)
            {
                throw new InvalidOperationException("指定配置不是企业微信账号。");
            }

            if (!account.Enabled)
            {
                throw new InvalidOperationException("企业微信配置已停用，无法执行客户标签操作。");
            }

            return account;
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

        private Task RecordAsync(
            WeixinPlatformAccount account,
            string operatorName,
            string action,
            bool success,
            string detail,
            string errorCode)
            => _audit.RecordAsync(
                account.Id,
                PlatformType.Work,
                operatorName,
                action,
                success,
                detail,
                errorCode);

        private static WeixinWorkCustomerTagGroup ToGroup(CorpTagGroup group)
            => new(
                group.group_id,
                group.group_name,
                group.create_time,
                group.order,
                (group.tag ?? new List<CorpTag>())
                    .Where(z => z != null && !z.deleted)
                    .Select(z => new WeixinWorkCustomerTag(
                        z.id, z.name, z.create_time, z.order))
                    .ToList());

        private static void EnsureSuccess(WorkJsonResult response, string operation)
        {
            if (response == null)
            {
                throw new InvalidOperationException(
                    $"企业微信{operation}接口未返回结果。");
            }

            var errorCode = Convert.ToInt32(response.errcode, CultureInfo.InvariantCulture);
            if (errorCode != 0)
            {
                throw new WeixinWorkCustomerTagException(
                    operation, errorCode, response.errmsg);
            }
        }

        private static string GetAuditErrorCode(Exception exception)
            => exception is WeixinWorkCustomerTagException workException
                ? workException.ErrorCode.ToString(CultureInfo.InvariantCulture)
                : exception.GetType().Name;
    }

    public static class WeixinWorkCustomerTagValidation
    {
        public const int MaximumTagIds = 20;
        public const int MaximumNames = 10000;

        public static string NormalizeId(string value, string fieldName)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException($"{fieldName}不能为空。", nameof(value));
            }

            var normalized = value.Trim();
            if (normalized.Length > 64
                || normalized.Any(char.IsWhiteSpace)
                || normalized.Any(char.IsControl))
            {
                throw new ArgumentException(
                    $"{fieldName}长度不能超过 64 个字符且不能包含空白或控制字符。",
                    nameof(value));
            }

            return normalized;
        }

        public static string NormalizeOptionalId(string value, string fieldName)
            => string.IsNullOrWhiteSpace(value)
                ? null
                : NormalizeId(value, fieldName);

        public static string NormalizeName(string value, string fieldName)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException($"{fieldName}不能为空。", nameof(value));
            }

            var normalized = value.Trim();
            if (normalized.Length > 30
                || normalized.Any(char.IsControl))
            {
                throw new ArgumentException(
                    $"{fieldName}长度不能超过 30 个字符且不能包含控制字符。",
                    nameof(value));
            }

            return normalized;
        }

        public static string NormalizeOptionalName(string value, string fieldName)
            => string.IsNullOrWhiteSpace(value)
                ? null
                : NormalizeName(value, fieldName);

        public static IReadOnlyList<string> NormalizeTagNames(IEnumerable<string> names)
        {
            var normalized = (names ?? Enumerable.Empty<string>())
                .Where(z => !string.IsNullOrWhiteSpace(z))
                .Select(z => NormalizeName(z, "标签名称"))
                .Distinct(StringComparer.Ordinal)
                .ToList();
            if (normalized.Count > MaximumNames)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(names),
                    $"单次最多只能提交 {MaximumNames} 个标签名称。");
            }

            if (normalized.Count == 0)
            {
                throw new ArgumentException("至少填写一个标签名称。", nameof(names));
            }

            return normalized;
        }

        public static long NormalizeOrder(long order, string fieldName)
        {
            if (order < 0 || order > uint.MaxValue)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(order),
                    $"{fieldName}必须在 0 到 {uint.MaxValue} 之间。");
            }

            return order;
        }

        public static IReadOnlyList<string> NormalizeIds(
            IEnumerable<string> ids,
            string fieldName)
        {
            var normalized = (ids ?? Enumerable.Empty<string>())
                .Where(z => !string.IsNullOrWhiteSpace(z))
                .Select(z => NormalizeId(z, fieldName))
                .Distinct(StringComparer.Ordinal)
                .ToList();
            if (normalized.Count > MaximumTagIds)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(ids),
                    $"单次最多只能操作 {MaximumTagIds} 个{fieldName}。");
            }

            return normalized;
        }

        public static IReadOnlyList<string> NormalizeTagIds(IEnumerable<string> tagIds)
            => NormalizeIds(tagIds, "标签 ID");

        public static void ValidateMutation(
            IReadOnlyCollection<string> addTagIds,
            IReadOnlyCollection<string> removeTagIds)
        {
            if (addTagIds == null || removeTagIds == null
                || (addTagIds.Count == 0 && removeTagIds.Count == 0))
            {
                throw new ArgumentException("至少选择一个要添加或移除的客户标签。");
            }

            if (addTagIds.Intersect(removeTagIds, StringComparer.Ordinal).Any())
            {
                throw new ArgumentException("同一个客户标签不能同时添加和移除。");
            }
        }

        public static void ValidateDelete(
            IReadOnlyCollection<string> tagIds,
            IReadOnlyCollection<string> groupIds)
        {
            if (tagIds == null || groupIds == null
                || (tagIds.Count == 0 && groupIds.Count == 0))
            {
                throw new ArgumentException("至少选择一个要删除的客户标签或标签组。");
            }
        }
    }

    public sealed class WeixinWorkCustomerTagException : InvalidOperationException
    {
        public WeixinWorkCustomerTagException(
            string operation,
            int errorCode,
            string errorMessage)
            : base(
                $"企业微信{operation}失败（错误码 {errorCode}）："
                    + (string.IsNullOrWhiteSpace(errorMessage)
                        ? "SDK 未提供错误信息。"
                        : errorMessage))
        {
            Operation = operation;
            ErrorCode = errorCode;
        }

        public string Operation { get; }
        public int ErrorCode { get; }
    }

    public sealed record WeixinWorkCustomerTagList(
        int AccountId,
        string AccountName,
        DateTimeOffset RetrievedAt,
        IReadOnlyList<WeixinWorkCustomerTagGroup> Groups);

    public sealed record WeixinWorkCustomerTagGroup(
        string GroupId,
        string GroupName,
        long CreateTime,
        long Order,
        IReadOnlyList<WeixinWorkCustomerTag> Tags);

    public sealed record WeixinWorkCustomerTag(
        string Id,
        string Name,
        long CreateTime,
        long Order);

    public sealed record WeixinWorkCustomerTagMutation(
        int AccountId,
        string OwnerUserId,
        string ExternalUserId,
        IReadOnlyList<string> AddedTagIds,
        IReadOnlyList<string> RemovedTagIds);

    public sealed record WeixinWorkCustomerTagCreate(
        int AccountId,
        WeixinWorkCustomerTagGroup Group);

    public sealed record WeixinWorkCustomerTagUpdate(
        int AccountId,
        string Id,
        string Name,
        int Order);

    public sealed record WeixinWorkCustomerTagDelete(
        int AccountId,
        IReadOnlyList<string> TagIds,
        IReadOnlyList<string> GroupIds);
}

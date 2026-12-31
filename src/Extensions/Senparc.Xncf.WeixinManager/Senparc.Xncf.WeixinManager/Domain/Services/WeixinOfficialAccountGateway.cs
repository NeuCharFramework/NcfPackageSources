/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinOfficialAccountGateway.cs
    File description: Typed gateway for official-account SDK operations.

    Created by: Senparc - 20261224

    Modified by: Senparc - 20261224
    Change description: Parse loosely typed draft list fields without SDK string binding.

    Modified by: Senparc - 20261224
    Change description: Read draft lists with tolerant JSON handling.

    Modified by: Senparc - 20261227
    Change description: Add official-account AnalysisApi analytics calls.

    Modified by: Copilot - 20261228
    Change description: Preserve the SDK's normalized free-publish task ID.

    Modified by: Senparc - 20261231
    Change description: v1.1.2-preview.12 Project private templates to a safe picker without examples or message content.

    Modified by: Senparc - 20261231
    Change description: Parse free-publish submit responses that return publish_id as a JSON number or string.

    Modified by: Senparc - 20261231
    Change description: Read and update existing WeChat drafts for the draft box editor.

----------------------------------------------------------------*/

using Senparc.Weixin.MP.AdvancedAPIs;
using Senparc.Weixin.MP.AdvancedAPIs.Draft;
using Senparc.Weixin.MP.AdvancedAPIs.Draft.DraftJson;
using Senparc.Weixin.MP.AdvancedAPIs.UserTag;
using Senparc.Weixin.MP.AdvancedAPIs.User;
using Senparc.Weixin.MP.CommonAPIs;
using Senparc.Weixin.MP.Containers;
using Senparc.Weixin.MP;
using Senparc.Weixin;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    public sealed record WeixinGatewayResult(
        bool Success,
        string Value,
        string ErrorCode,
        string ErrorMessage,
        string RemoteUrl = null);

    public sealed record WeixinRemoteTag(int Id, string Name, int Count);

    /// <summary>One article inside a WeChat draft, parsed without SDK string binding.</summary>
    public sealed record WeixinRemoteDraftArticle(
        string Title,
        string Author,
        string Digest,
        string Content,
        string ContentSourceUrl,
        string ThumbMediaId,
        string ShowCoverPic);

    public sealed record WeixinPrivateTemplate(string TemplateId, string Title);

    public sealed record WeixinGroupMessageStatusResult(
        bool Success,
        string MessageId,
        string Status,
        string ErrorCode,
        string ErrorMessage);

    /// <summary>
    /// Owns credential selection and SDK calls for official-account operations.
    /// </summary>
    public sealed class WeixinOfficialAccountGateway : IWeixinAnalyticsApiClient
    {
        private readonly MpAccountService _accounts;
        private readonly IHttpClientFactory _httpClientFactory;

        public WeixinOfficialAccountGateway(MpAccountService accounts, IHttpClientFactory httpClientFactory)
        {
            _accounts = accounts;
            _httpClientFactory = httpClientFactory;
        }

        public async Task<WeixinPrivateTemplate[]> GetPrivateTemplatesAsync(MpAccount account)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await TemplateApi.GetPrivateTemplateAsync(credentials.AppId, 30000).ConfigureAwait(false);
            return ProjectTemplates(result);
        }

        internal static WeixinPrivateTemplate[] ProjectTemplates(
            Senparc.Weixin.MP.AdvancedAPIs.TemplateMessage.GetPrivateTemplateJsonResult result)
        {
            if (result?.errcode != 0 || result.template_list == null)
                throw new InvalidOperationException(WeixinManagerResource.Get("Operations.LoadFailed"));

            return result.template_list.Where(x => !string.IsNullOrWhiteSpace(x?.template_id))
                .DistinctBy(x => x.template_id)
                .Select(x => new WeixinPrivateTemplate(x.template_id, x.title))
                .ToArray();
        }

        public async Task<WeixinGatewayResult> UploadArticleImageAsync(MpAccount account, string filePath)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await MediaApi.UploadImgAsync(credentials.AppId, filePath, 120000).ConfigureAwait(false);
            return new WeixinGatewayResult(
                !string.IsNullOrWhiteSpace(result?.url),
                result?.url,
                result?.errcode.ToString(),
                result?.errmsg);
        }

        public async Task<WeixinGatewayResult> UploadPermanentImageAsync(MpAccount account, string filePath)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await MediaApi.UploadForeverMediaAsync(
                credentials.AppId, filePath, UploadForeverMediaType.image, 120000)
                .ConfigureAwait(false);
            return new WeixinGatewayResult(
                !string.IsNullOrWhiteSpace(result?.media_id),
                result?.media_id,
                result?.errcode.ToString(),
                result?.errmsg,
                result?.url);
        }

        public async Task<WeixinGatewayResult> SaveDraftAsync(MpAccount account, DraftModel draft)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await DraftApi.AddDraftAsync(credentials.AppId, draft: draft).ConfigureAwait(false);
            return new WeixinGatewayResult(
                !string.IsNullOrWhiteSpace(result?.media_id),
                result?.media_id,
                result?.errcode.ToString(),
                result?.errmsg);
        }

        public async Task<WeixinGatewayResult> SaveDraftAsync(MpAccount account, DraftModel[] drafts)
        {
            if (drafts == null || drafts.Length == 0 || drafts.Length > 8)
            {
                throw new InvalidOperationException("微信图文草稿必须包含 1 到 8 篇文章。");
            }

            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await DraftApi.AddDraftAsync(credentials.AppId, draft: drafts).ConfigureAwait(false);
            return new WeixinGatewayResult(
                !string.IsNullOrWhiteSpace(result?.media_id),
                result?.media_id,
                result?.errcode.ToString(),
                result?.errmsg);
        }

        public async Task<IReadOnlyList<JsonElement>> GetDraftListAsync(
            MpAccount account, int offset = 0, int count = 20)
        {
            if (offset < 0 || count < 1 || count > 20)
            {
                throw new ArgumentOutOfRangeException(nameof(count), "微信草稿列表数量必须在 1 到 20 之间。");
            }

            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var accessToken = await AccessTokenContainer.GetAccessTokenAsync(credentials.AppId)
                .ConfigureAwait(false);
            using var client = _httpClientFactory.CreateClient();
            using var content = new StringContent(
                System.Text.Json.JsonSerializer.Serialize(new { offset, count, no_content = 0 }),
                Encoding.UTF8,
                "application/json");
            using var response = await client.PostAsync(
                Config.ApiMpHost + "/cgi-bin/draft/batchget?access_token="
                + Uri.EscapeDataString(accessToken),
                content).ConfigureAwait(false);
            var responseText = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(
                    $"微信草稿列表请求失败，HTTP 状态码：{(int)response.StatusCode}。");
            }

            return ParseDraftListItems(responseText);
        }

        /// <summary>
        /// Reads one WeChat draft. The response is parsed as JSON because
        /// <c>show_cover_pic</c> may be a number or a string.
        /// </summary>
        public async Task<IReadOnlyList<WeixinRemoteDraftArticle>> GetDraftAsync(MpAccount account, string mediaId)
        {
            if (string.IsNullOrWhiteSpace(mediaId))
            {
                throw new ArgumentException("微信草稿 media_id 不能为空。", nameof(mediaId));
            }

            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var accessToken = await AccessTokenContainer.GetAccessTokenAsync(credentials.AppId)
                .ConfigureAwait(false);
            using var client = _httpClientFactory.CreateClient();
            using var content = new StringContent(
                System.Text.Json.JsonSerializer.Serialize(new { media_id = mediaId.Trim() }),
                Encoding.UTF8,
                "application/json");
            using var response = await client.PostAsync(
                Config.ApiMpHost + "/cgi-bin/draft/get?access_token="
                + Uri.EscapeDataString(accessToken),
                content).ConfigureAwait(false);
            var responseText = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(
                    $"微信草稿读取失败，HTTP 状态码：{(int)response.StatusCode}。");
            }

            return ParseDraftDetail(responseText);
        }

        /// <summary>
        /// Updates one article inside an existing WeChat draft.
        /// </summary>
        public async Task<WeixinGatewayResult> UpdateDraftAsync(
            MpAccount account, string mediaId, int index, DraftModel draft)
        {
            if (string.IsNullOrWhiteSpace(mediaId))
            {
                throw new ArgumentException("微信草稿 media_id 不能为空。", nameof(mediaId));
            }
            if (index < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(index), "微信草稿图文序号不能小于 0。");
            }
            if (draft == null)
            {
                throw new ArgumentNullException(nameof(draft));
            }

            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await DraftApi.UpdateDraftAsync(
                credentials.AppId, mediaId.Trim(), index, draft).ConfigureAwait(false);
            return new WeixinGatewayResult(
                result?.errcode == 0,
                mediaId.Trim(),
                result?.errcode.ToString(),
                result?.errmsg);
        }

        /// <summary>
        /// Parses the draft list without binding Weixin's loosely typed fields to SDK
        /// string properties. In particular, show_cover_pic may be returned as either
        /// a number or a string by different Weixin responses.
        /// </summary>
        public static IReadOnlyList<JsonElement> ParseDraftListItems(string responseText)
        {
            using var document = JsonDocument.Parse(responseText);
            var root = document.RootElement;
            if (root.TryGetProperty("errcode", out var errorCode)
                && errorCode.ValueKind != JsonValueKind.Null
                && ReadInteger(errorCode) != 0)
            {
                var errorMessage = root.TryGetProperty("errmsg", out var message)
                    ? message.GetString()
                    : null;
                throw new InvalidOperationException(
                    $"微信草稿列表读取失败：{errorMessage ?? "未知错误"}（错误代码：{ReadInteger(errorCode)}）。");
            }
            if (!root.TryGetProperty("item", out var items)
                || items.ValueKind != JsonValueKind.Array)
            {
                return Array.Empty<JsonElement>();
            }

            return items.EnumerateArray().Select(item => item.Clone()).ToList();
        }

        /// <summary>
        /// Parses a WeChat draft detail payload into editable article fields.
        /// </summary>
        public static IReadOnlyList<WeixinRemoteDraftArticle> ParseDraftDetail(string responseText)
        {
            using var document = JsonDocument.Parse(responseText);
            var root = document.RootElement;
            if (root.TryGetProperty("errcode", out var errorCode)
                && errorCode.ValueKind != JsonValueKind.Null
                && ReadInteger(errorCode) != 0)
            {
                var errorMessage = root.TryGetProperty("errmsg", out var message)
                    ? message.GetString()
                    : null;
                throw new InvalidOperationException(
                    $"微信草稿读取失败：{errorMessage ?? "未知错误"}（错误代码：{ReadInteger(errorCode)}）。");
            }

            if (!root.TryGetProperty("news_item", out var items)
                || items.ValueKind != JsonValueKind.Array)
            {
                return Array.Empty<WeixinRemoteDraftArticle>();
            }

            return items.EnumerateArray().Select(item => new WeixinRemoteDraftArticle(
                ReadText(item, "title"),
                ReadText(item, "author"),
                ReadText(item, "digest"),
                ReadText(item, "content"),
                ReadText(item, "content_source_url"),
                ReadText(item, "thumb_media_id"),
                ReadCoverFlag(item))).ToList();
        }

        private static string ReadText(JsonElement parent, string name)
        {
            if (!parent.TryGetProperty(name, out var value)
                || value.ValueKind == JsonValueKind.Null
                || value.ValueKind == JsonValueKind.Undefined)
            {
                return null;
            }

            return value.ValueKind == JsonValueKind.String ? value.GetString() : value.ToString();
        }

        private static string ReadCoverFlag(JsonElement item)
        {
            if (!item.TryGetProperty("show_cover_pic", out var value)
                || value.ValueKind == JsonValueKind.Null
                || value.ValueKind == JsonValueKind.Undefined)
            {
                return "1";
            }

            if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number))
            {
                return number == 0 ? "0" : "1";
            }

            var text = value.ValueKind == JsonValueKind.String ? value.GetString() : value.ToString();
            return string.Equals(text, "0", StringComparison.OrdinalIgnoreCase) ? "0" : "1";
        }

        private static int ReadInteger(JsonElement value)
        {
            if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number))
            {
                return number;
            }

            if (value.ValueKind == JsonValueKind.String
                && int.TryParse(value.GetString(), out var text))
            {
                return text;
            }

            throw new InvalidOperationException("微信草稿列表错误码格式无效。");
        }

        public async Task<WeixinGatewayResult> CreateMenuAsync(MpAccount account, object menu)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var accessToken = await AccessTokenContainer.GetAccessTokenAsync(credentials.AppId)
                .ConfigureAwait(false);
            var payload = menu is JObject jsonObject
                ? jsonObject.DeepClone()
                : JToken.FromObject(menu);
            RemoveNullValues(payload);

            using var client = _httpClientFactory.CreateClient();
            using var content = new StringContent(
                payload.ToString(Formatting.None),
                Encoding.UTF8,
                "application/json");
            using var response = await client.PostAsync(
                "https://api.weixin.qq.com/cgi-bin/menu/create?access_token="
                + Uri.EscapeDataString(accessToken),
                content).ConfigureAwait(false);
            var responseText = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            var result = JsonConvert.DeserializeObject<MenuCreateResponse>(responseText);
            return new WeixinGatewayResult(
                response.IsSuccessStatusCode && result?.errcode == 0,
                null,
                result?.errcode.ToString(),
                result?.errmsg);
        }

        public async Task<WeixinGatewayResult> GetAsync(
            MpAccount account, string metricType, string beginDate, string endDate)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            object result = WeixinAnalyticsService.ResolveMetric(metricType).Key switch
            {
                "user-summary" => await AnalysisApi.GetUserSummaryAsync(
                    credentials.AppId, beginDate, endDate, 120000).ConfigureAwait(false),
                "user-cumulate" => await AnalysisApi.GetUserCumulateAsync(
                    credentials.AppId, beginDate, endDate, 120000).ConfigureAwait(false),
                "article-summary" => await AnalysisApi.GetArticleSummaryAsync(
                    credentials.AppId, beginDate, endDate, 120000).ConfigureAwait(false),
                "article-total" => await AnalysisApi.GetArticleTotalAsync(
                    credentials.AppId, beginDate, endDate, 120000).ConfigureAwait(false),
                "user-read" => await AnalysisApi.GetUserReadAsync(
                    credentials.AppId, beginDate, endDate, 120000).ConfigureAwait(false),
                "user-share" => await AnalysisApi.GetUserShareAsync(
                    credentials.AppId, beginDate, endDate, 120000).ConfigureAwait(false),
                "interface-summary" => await AnalysisApi.GetInterfaceSummaryAsync(
                    credentials.AppId, beginDate, endDate, 120000).ConfigureAwait(false),
                "upstream-message" => await AnalysisApi.GetUpStreamMsgAsync(
                    credentials.AppId, beginDate, endDate, 120000).ConfigureAwait(false),
                _ => throw new InvalidOperationException("不支持的公众号数据分析指标。")
            };

            if (result == null)
            {
                return new WeixinGatewayResult(
                    false, null, "-1", "微信数据分析接口未返回响应。");
            }

            var payload = JObject.Parse(JsonConvert.SerializeObject(result));
            var errorCode = payload["errcode"]?.Value<int>() ?? 0;
            return new WeixinGatewayResult(
                errorCode == 0,
                payload.ToString(Formatting.None),
                errorCode.ToString(),
                payload["errmsg"]?.Value<string>());
        }

        private static void RemoveNullValues(JToken token)
        {
            if (token is JObject obj)
            {
                foreach (var property in obj.Properties().ToList())
                {
                    if (property.Value.Type == JTokenType.Null)
                    {
                        property.Remove();
                    }
                    else
                    {
                        RemoveNullValues(property.Value);
                    }
                }
            }
            else if (token is JArray array)
            {
                foreach (var item in array)
                {
                    RemoveNullValues(item);
                }
            }
        }

        private sealed class MenuCreateResponse
        {
            public int errcode { get; set; }
            public string errmsg { get; set; }
        }

        public async Task<WeixinGatewayResult> SubmitDraftAsync(MpAccount account, string mediaId)
        {
            if (string.IsNullOrWhiteSpace(mediaId))
            {
                throw new InvalidOperationException("微信草稿 media_id 不能为空。");
            }

            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var accessToken = await AccessTokenContainer.GetAccessTokenAsync(credentials.AppId)
                .ConfigureAwait(false);
            using var client = _httpClientFactory.CreateClient();
            using var content = new StringContent(
                System.Text.Json.JsonSerializer.Serialize(new { media_id = mediaId }),
                Encoding.UTF8,
                "application/json");
            using var response = await client.PostAsync(
                Config.ApiMpHost + "/cgi-bin/freepublish/submit?access_token="
                + Uri.EscapeDataString(accessToken),
                content).ConfigureAwait(false);
            var responseText = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(
                    $"微信发布任务提交失败，HTTP 状态码：{(int)response.StatusCode}。");
            }

            return ParseFreePublishSubmitResponse(responseText);
        }

        /// <summary>
        /// Parses the free-publish submit response without binding Weixin's
        /// loosely typed publish_id. Weixin may return this identifier as either
        /// a JSON number or a string.
        /// </summary>
        public static WeixinGatewayResult ParseFreePublishSubmitResponse(string responseText)
        {
            if (string.IsNullOrWhiteSpace(responseText))
            {
                throw new InvalidOperationException("微信发布任务未返回响应。");
            }

            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(responseText);
            }
            catch (System.Text.Json.JsonException ex)
            {
                throw new InvalidOperationException("微信发布任务响应无法解析。", ex);
            }

            using (document)
            {
                var root = document.RootElement;
                var errorCode = 0;
                if (root.TryGetProperty("errcode", out var errorCodeElement)
                    && errorCodeElement.ValueKind != JsonValueKind.Null)
                {
                    errorCode = ReadPublishInteger(errorCodeElement);
                }

                var errorMessage = root.TryGetProperty("errmsg", out var messageElement)
                    && messageElement.ValueKind == JsonValueKind.String
                    ? messageElement.GetString()
                    : null;
                var publishId = root.TryGetProperty("publish_id", out var publishIdElement)
                    ? ReadPublishId(publishIdElement)
                    : null;
                var success = errorCode == 0 && !string.IsNullOrWhiteSpace(publishId);
                return new WeixinGatewayResult(
                    success,
                    publishId,
                    errorCode.ToString(),
                    errorMessage);
            }
        }

        private static int ReadPublishInteger(JsonElement value)
        {
            if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number))
            {
                return number;
            }

            if (value.ValueKind == JsonValueKind.String
                && int.TryParse(value.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var text))
            {
                return text;
            }

            throw new InvalidOperationException("微信发布任务错误码格式无效。");
        }

        private static string ReadPublishId(JsonElement value)
        {
            if (value.ValueKind == JsonValueKind.Null || value.ValueKind == JsonValueKind.Undefined)
            {
                return null;
            }

            if (value.ValueKind == JsonValueKind.String)
            {
                return value.GetString();
            }

            if (value.ValueKind == JsonValueKind.Number)
            {
                var rawValue = value.GetRawText();
                if (long.TryParse(rawValue, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _))
                {
                    return rawValue;
                }
            }

            throw new InvalidOperationException("微信发布任务 ID 格式无效。");
        }

        public async IAsyncEnumerable<string[]> GetFollowerBatchesAsync(MpAccount account)
        {
            var credentials = await EnsureRegisteredAsync(account);
            var cursors = new HashSet<string>();
            string cursor = null;
            do
            {
                var page = await UserApi.GetAsync(credentials.AppId, cursor);
                if (page == null || page.errcode != 0 || page.count != (page.data?.openid?.Count ?? 0))
                    throw new InvalidOperationException(page?.errmsg ?? WeixinManagerResource.Get("User.SyncFailed", "Follower sync failed."));
                if (page.count == 0) yield break;
                foreach (var batch in page.data.openid.Distinct().Chunk(WeixinUserTagRules.MaxOpenIdsPerRequest))
                    yield return batch;
                cursor = page.next_openid;
            } while (!string.IsNullOrEmpty(cursor) && cursors.Add(cursor));
            if (!string.IsNullOrEmpty(cursor))
                throw new InvalidOperationException(WeixinManagerResource.Get("User.SyncFailed", "Follower sync failed."));
        }

        public async Task<IReadOnlyList<UserInfoJson>> GetFollowerProfilesAsync(MpAccount account, string[] ids)
        {
            var credentials = await EnsureRegisteredAsync(account);
            var response = await UserApi.BatchGetUserInfoAsync(credentials.AppId,
                ids.Select(id => new BatchGetUserInfoData { openid = id, lang = "zh_CN" }).ToList());
            if (response == null || response.errcode != 0 || response.user_info_list == null
                || response.user_info_list.Count != ids.Length
                || response.user_info_list.Any(user => user == null || user.errcode != 0)
                || !ids.ToHashSet().SetEquals(response.user_info_list.Select(user => user.openid)))
                throw new InvalidOperationException(WeixinManagerResource.Get("User.SyncFailed", "Follower sync failed."));
            return response.user_info_list;
        }

        public async Task<IReadOnlyList<WeixinRemoteTag>> GetUserTagsAsync(
            Domain.Models.DatabaseModel.MpAccount account)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await UserTagApi.GetAsync(credentials.AppId).ConfigureAwait(false);
            if (result == null || result.errcode != 0 || result.tags == null)
            {
                throw new InvalidOperationException(result?.errmsg ?? "微信标签列表读取失败。");
            }

            return result.tags
                .Select(z => new WeixinRemoteTag(z.id, z.name, z.count))
                .ToList();
        }

        public async Task<WeixinGatewayResult> UpdateFollowerRemarkAsync(MpAccount account, string openId, string remark)
        {
            var credentials = await EnsureRegisteredAsync(account);
            var response = await UserApi.UpdateRemarkAsync(credentials.AppId, openId, remark);
            return new WeixinGatewayResult(response?.errcode == 0, null,
                response?.errcode.ToString(), response?.errmsg);
        }

        public async Task<WeixinGatewayResult> CreateUserTagAsync(MpAccount account, string name)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await UserTagApi.CreateAsync(credentials.AppId, name, 120000)
                .ConfigureAwait(false);
            return new WeixinGatewayResult(
                result?.errcode == 0 && result.tag != null,
                result?.tag?.id.ToString(),
                result?.errcode.ToString(),
                result?.errmsg);
        }

        public async Task<WeixinGatewayResult> UpdateUserTagAsync(
            MpAccount account, int tagId, string name)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await UserTagApi.UpdateAsync(credentials.AppId, tagId, name, 120000)
                .ConfigureAwait(false);
            return new WeixinGatewayResult(
                result?.errcode == 0,
                tagId.ToString(),
                result?.errcode.ToString(),
                result?.errmsg);
        }

        public async Task<WeixinGatewayResult> DeleteUserTagAsync(MpAccount account, int tagId)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await UserTagApi.DeleteAsync(credentials.AppId, tagId, 120000)
                .ConfigureAwait(false);
            return new WeixinGatewayResult(
                result?.errcode == 0,
                tagId.ToString(),
                result?.errcode.ToString(),
                result?.errmsg);
        }

        public async Task<WeixinGatewayResult> BatchTagUsersAsync(
            MpAccount account, int tagId, IReadOnlyList<string> openIds, bool remove)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var batches = WeixinUserTagRules.ChunkOpenIds(openIds);
            WeixinGatewayResult lastResult = null;
            foreach (var batch in batches)
            {
                var result = remove
                    ? await UserTagApi.BatchUntaggingAsync(
                        credentials.AppId, tagId, batch.ToList(), 120000).ConfigureAwait(false)
                    : await UserTagApi.BatchTaggingAsync(
                        credentials.AppId, tagId, batch.ToList(), 120000).ConfigureAwait(false);
                lastResult = new WeixinGatewayResult(
                    result?.errcode == 0,
                    batch.Count.ToString(),
                    result?.errcode.ToString(),
                    result?.errmsg);
                if (!lastResult.Success)
                {
                    return lastResult;
                }
            }

            return lastResult ?? new WeixinGatewayResult(
                false,
                null,
                "-1",
                WeixinManagerResource.Get("User.NoSelectedUser", "Select at least one followed user."));
        }

        public async Task<WeixinGroupMessageStatusResult> GetGroupMessageStatusAsync(
            MpAccount account, string messageId)
        {
            if (string.IsNullOrWhiteSpace(messageId))
            {
                throw new ArgumentException("微信群发消息 ID 不能为空。", nameof(messageId));
            }

            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await GroupMessageApi.GetGroupMessageResultAsync(
                credentials.AppId, messageId.Trim(), 120000).ConfigureAwait(false);
            var errorCode = result == null ? "-1" : result.ErrorCodeValue.ToString();
            var status = result?.msg_status?.Trim();
            var success = result != null
                && result.errcode == 0
                && !string.IsNullOrWhiteSpace(status);
            var errorMessage = result?.errmsg;
            if (!success && string.IsNullOrWhiteSpace(errorMessage))
            {
                errorMessage = result == null
                    ? "微信群发状态接口未返回响应。"
                    : result.errcode == 0
                        ? "微信群发状态接口未返回 msg_status。"
                        : "微信群发状态接口返回失败。";
            }

            return new WeixinGroupMessageStatusResult(
                success,
                result?.msg_id?.Trim() ?? messageId.Trim(),
                status,
                errorCode,
                errorMessage);
        }

        private async Task<MpAccountCredentials> EnsureRegisteredAsync(MpAccount account)
        {
            var credentials = _accounts.GetCredentials(account);
            if (!await AccessTokenContainer.CheckRegisteredAsync(credentials.AppId).ConfigureAwait(false))
            {
                await _accounts.RegisterAccessTokenAsync(account).ConfigureAwait(false);
            }
            return credentials;
        }
    }
}

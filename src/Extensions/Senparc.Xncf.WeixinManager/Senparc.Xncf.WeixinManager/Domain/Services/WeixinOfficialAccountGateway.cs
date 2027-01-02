/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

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

    Modified by: Senparc - 20261231
    Change description: Parse mass-message submit and status responses with numeric or string IDs.

    Modified by: Senparc - 20261231
    Change description: Return parsed private-template placeholder fields without example text.

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using Senparc.Weixin.MP.AdvancedAPIs;
using Senparc.Weixin.MP.AdvancedAPIs.NewTmpl;
using Senparc.Weixin.Entities.TemplateMessage;
using Senparc.Weixin.MP.AdvancedAPIs.AutoReply;
using Senparc.Weixin.MP.AdvancedAPIs.Draft;
using Senparc.Weixin.MP.AdvancedAPIs.TemplateMessage;
using Senparc.Weixin.MP.AdvancedAPIs.Draft.DraftJson;
using Senparc.Weixin.MP.AdvancedAPIs.UserTag;
using Senparc.Weixin.MP.AdvancedAPIs.User;
using Senparc.Weixin.MP.AdvancedAPIs.CustomService;
using Senparc.Weixin.Entities;
using Senparc.Weixin.MP.CommonAPIs;
using Senparc.Weixin.MP.Entities;
using Senparc.Weixin.MP.Containers;
using Senparc.Weixin.MP;
using Senparc.Weixin;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.IO;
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

    public sealed record WeixinPrivateTemplate(
        string TemplateId,
        string Title,
        IReadOnlyList<WeixinPrivateTemplateField> Fields);

    public sealed record WeixinTemplateIndustry(
        string PrimaryFirstClass,
        string PrimarySecondClass,
        int PrimaryCode,
        string SecondaryFirstClass,
        string SecondarySecondClass,
        int SecondaryCode);

    public sealed record WeixinRemoteAutoReplyRule(
        string RuleName,
        string ReplyMode,
        IReadOnlyList<string> Keywords,
        IReadOnlyList<string> Replies);

    public sealed record WeixinRemoteAutoReply(
        bool AddFriendReplyOpen,
        bool AutoReplyOpen,
        string AddFriendReply,
        string DefaultReply,
        IReadOnlyList<WeixinRemoteAutoReplyRule> KeywordRules);

    public sealed record WeixinConditionalMenuItem(
        string MenuId,
        int ButtonCount,
        string TagId,
        string Sex,
        string Country,
        string Province,
        string City,
        string ClientPlatformType,
        string Language);

    public sealed record WeixinSubscribeCategory(int Id, string Name);

    public sealed record WeixinSubscribeLibraryItem(string Tid, string Title, int Type, string CategoryId);

    public sealed record WeixinSubscribeKeyword(int Kid, string Name, string Example, string Rule);

    public sealed record WeixinSubscribeTemplate(
        string TemplateId,
        string Title,
        string Content,
        int Type,
        IReadOnlyList<WeixinPrivateTemplateField> Fields);

    public sealed record WeixinCallbackCheckResult(
        IReadOnlyList<WeixinCallbackDnsResult> Dns,
        IReadOnlyList<WeixinCallbackPingResult> Ping);

    public sealed record WeixinCallbackDnsResult(string Ip, string RealOperator);

    public sealed record WeixinCallbackPingResult(string Ip, string FromOperator, string PackageLoss, string Time);

    public sealed record WeixinTemporaryMediaDownload(
        bool Success,
        byte[] Content,
        string ContentType,
        string ErrorMessage);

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
                .Select(x => new WeixinPrivateTemplate(
                    x.template_id,
                    x.title,
                    WeixinPrivateTemplateFields.Parse(x.content)))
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
        /// Submits an official-account mass message and parses loosely typed IDs.
        /// </summary>
        public async Task<WeixinGatewayResult> SubmitGroupMessageAsync(
            MpAccount account, WeixinGroupMessageTask task)
        {
            if (task == null)
            {
                throw new ArgumentNullException(nameof(task));
            }

            if (string.IsNullOrWhiteSpace(task.MediaId))
            {
                throw new InvalidOperationException("群发 media_id 不能为空。");
            }

            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var accessToken = await AccessTokenContainer.GetAccessTokenAsync(credentials.AppId)
                .ConfigureAwait(false);
            var payload = BuildGroupMessagePayload(task);
            var path = task.TargetType == "openid"
                ? "/cgi-bin/message/mass/send?access_token="
                : "/cgi-bin/message/mass/sendall?access_token=";
            using var client = _httpClientFactory.CreateClient();
            using var content = new StringContent(
                System.Text.Json.JsonSerializer.Serialize(payload),
                Encoding.UTF8,
                "application/json");
            using var response = await client.PostAsync(
                Config.ApiMpHost + path + Uri.EscapeDataString(accessToken),
                content).ConfigureAwait(false);
            var responseText = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(
                    $"微信群发任务提交失败，HTTP 状态码：{(int)response.StatusCode}。");
            }

            return ParseGroupMessageSubmitResponse(responseText);
        }

        /// <summary>
        /// Parses the mass-message submit response without binding Weixin's
        /// loosely typed msg_id. Weixin may return this identifier as either
        /// a JSON number or a string.
        /// </summary>
        public static WeixinGatewayResult ParseGroupMessageSubmitResponse(string responseText)
        {
            if (string.IsNullOrWhiteSpace(responseText))
            {
                throw new InvalidOperationException("微信群发任务未返回响应。");
            }

            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(responseText);
            }
            catch (System.Text.Json.JsonException ex)
            {
                throw new InvalidOperationException("微信群发任务响应无法解析。", ex);
            }

            using (document)
            {
                var root = document.RootElement;
                var errorCode = 0;
                if (root.TryGetProperty("errcode", out var errorCodeElement)
                    && errorCodeElement.ValueKind != JsonValueKind.Null)
                {
                    errorCode = ReadLooseInteger(errorCodeElement, "微信群发任务错误码格式无效。");
                }

                var errorMessage = root.TryGetProperty("errmsg", out var messageElement)
                    && messageElement.ValueKind == JsonValueKind.String
                    ? messageElement.GetString()
                    : null;
                var messageId = root.TryGetProperty("msg_id", out var messageIdElement)
                    ? ReadLooseId(messageIdElement, "微信群发消息 ID 格式无效。")
                    : null;
                var success = errorCode == 0 && !string.IsNullOrWhiteSpace(messageId);
                return new WeixinGatewayResult(
                    success,
                    messageId,
                    errorCode.ToString(),
                    errorMessage);
            }
        }

        /// <summary>
        /// Parses the mass-message status response with numeric or string msg_id.
        /// </summary>
        public static WeixinGroupMessageStatusResult ParseGroupMessageStatusResponse(
            string responseText, string fallbackMessageId)
        {
            if (string.IsNullOrWhiteSpace(responseText))
            {
                throw new InvalidOperationException("微信群发状态接口未返回响应。");
            }

            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(responseText);
            }
            catch (System.Text.Json.JsonException ex)
            {
                throw new InvalidOperationException("微信群发状态响应无法解析。", ex);
            }

            using (document)
            {
                var root = document.RootElement;
                var errorCode = 0;
                if (root.TryGetProperty("errcode", out var errorCodeElement)
                    && errorCodeElement.ValueKind != JsonValueKind.Null)
                {
                    errorCode = ReadLooseInteger(errorCodeElement, "微信群发状态错误码格式无效。");
                }

                var errorMessage = root.TryGetProperty("errmsg", out var messageElement)
                    && messageElement.ValueKind == JsonValueKind.String
                    ? messageElement.GetString()
                    : null;
                var messageId = root.TryGetProperty("msg_id", out var messageIdElement)
                    ? ReadLooseId(messageIdElement, "微信群发消息 ID 格式无效。")
                    : fallbackMessageId;
                var status = root.TryGetProperty("msg_status", out var statusElement)
                    && statusElement.ValueKind == JsonValueKind.String
                    ? statusElement.GetString()?.Trim()
                    : null;
                var success = errorCode == 0 && !string.IsNullOrWhiteSpace(status);
                if (!success && string.IsNullOrWhiteSpace(errorMessage))
                {
                    errorMessage = errorCode == 0
                        ? "微信群发状态接口未返回 msg_status。"
                        : "微信群发状态接口返回失败。";
                }

                return new WeixinGroupMessageStatusResult(
                    success,
                    string.IsNullOrWhiteSpace(messageId) ? fallbackMessageId : messageId,
                    status,
                    errorCode.ToString(),
                    errorMessage);
            }
        }

        internal static object BuildGroupMessagePayload(WeixinGroupMessageTask task)
        {
            var messageType = (task.MessageType ?? "mpnews").Trim().ToLowerInvariant();
            var media = new Dictionary<string, string> { ["media_id"] = task.MediaId.Trim() };
            var payload = new Dictionary<string, object>
            {
                ["msgtype"] = messageType == "video" ? "mpvideo" : messageType,
                ["send_ignore_reprint"] = task.SendIgnoreReprint ? 1 : 0
            };
            if (!string.IsNullOrWhiteSpace(task.ClientMessageId))
            {
                payload["clientmsgid"] = task.ClientMessageId.Trim();
            }

            switch (messageType)
            {
                case "image":
                    payload["image"] = media;
                    break;
                case "voice":
                    payload["voice"] = media;
                    break;
                case "video":
                    payload["mpvideo"] = media;
                    break;
                default:
                    payload["msgtype"] = "mpnews";
                    payload["mpnews"] = media;
                    break;
            }

            if (task.TargetType == "openid")
            {
                payload["touser"] = WeixinGroupMessageTargetRules.NormalizeOpenIds(task.TargetOpenIds);
                return payload;
            }

            var filter = new Dictionary<string, object>
            {
                ["is_to_all"] = task.TargetType == "all" || task.IsToAll
            };
            if (task.TargetType == "tag")
            {
                filter["tag_id"] = task.TargetValue;
            }

            payload["filter"] = filter;
            return payload;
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

        private static int ReadLooseInteger(JsonElement value, string errorMessage)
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

            throw new InvalidOperationException(errorMessage);
        }

        private static string ReadLooseId(JsonElement value, string errorMessage)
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

            throw new InvalidOperationException(errorMessage);
        }

        public async IAsyncEnumerable<string[]> GetFollowerBatchesAsync(MpAccount account)
        {
            var credentials = await EnsureRegisteredAsync(account);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            string cursor = null;
            while (true)
            {
                var page = await UserApi.GetAsync(credentials.AppId, cursor);
                if (page == null || page.errcode != 0 || page.count != (page.data?.openid?.Count ?? 0))
                {
                    throw new InvalidOperationException(page?.errmsg ?? WeixinManagerResource.Get(
                        "User.SyncFailed", "Follower sync failed."));
                }

                var openIds = (page.data?.openid ?? new List<string>())
                    .Where(id => !string.IsNullOrWhiteSpace(id) && seen.Add(id))
                    .Distinct()
                    .ToArray();
                if (openIds.Length > 0)
                {
                    foreach (var batch in openIds.Chunk(WeixinUserTagRules.MaxOpenIdsPerRequest))
                    {
                        yield return batch;
                    }
                }

                if (!WeixinUserFollowerRules.ShouldFetchNextFollowerPage(
                    page.count > 0 ? page.count : openIds.Length,
                    page.next_openid,
                    cursor,
                    seen.Count,
                    page.total))
                {
                    yield break;
                }

                cursor = page.next_openid;
            }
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

        public async Task<UserInfoJson> GetFollowerProfileAsync(MpAccount account, string openId)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var profile = await UserApi.InfoAsync(credentials.AppId, openId, Language.zh_CN)
                .ConfigureAwait(false);
            if (profile == null || profile.errcode != 0 || string.IsNullOrWhiteSpace(profile.openid))
            {
                throw new InvalidOperationException(profile?.errmsg ?? WeixinManagerResource.Get(
                    "User.LoadFailed", "User not found."));
            }

            return profile;
        }

        public async IAsyncEnumerable<string[]> GetBlacklistBatchesAsync(MpAccount account)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            string cursor = null;
            while (true)
            {
                OpenIdResultJson page;
                try
                {
                    page = await UserApi.GetBlackListAsync(credentials.AppId, cursor, 120000)
                        .ConfigureAwait(false);
                }
                catch (Senparc.Weixin.Exceptions.ErrorJsonResultException ex)
                {
                    throw new InvalidOperationException(
                        ex.JsonResult?.errmsg ?? ex.Message ?? WeixinManagerResource.Get(
                            "Blacklist.LoadFailed", "Failed to load the blacklist."));
                }

                if (page == null || page.errcode != 0)
                {
                    throw new InvalidOperationException(page?.errmsg ?? WeixinManagerResource.Get(
                        "Blacklist.LoadFailed", "Failed to load the blacklist."));
                }

                var openIds = (page.data?.openid ?? new List<string>())
                    .Where(id => !string.IsNullOrWhiteSpace(id) && seen.Add(id))
                    .Distinct()
                    .ToArray();
                if (openIds.Length > 0)
                {
                    foreach (var batch in openIds.Chunk(WeixinUserBlacklistRules.MaxListPageSize))
                    {
                        yield return batch;
                    }
                }

                if (!WeixinUserBlacklistRules.ShouldFetchNextBlacklistPage(
                    page.count > 0 ? page.count : openIds.Length,
                    page.next_openid,
                    cursor,
                    seen.Count,
                    page.total))
                {
                    yield break;
                }

                cursor = page.next_openid;
            }
        }

        public async Task<WeixinGatewayResult> BatchBlacklistUsersAsync(
            MpAccount account, IReadOnlyList<string> openIds, bool remove)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var batches = WeixinUserBlacklistRules.ChunkOpenIds(openIds);
            WeixinGatewayResult lastResult = null;
            foreach (var batch in batches)
            {
                var result = remove
                    ? await UserApi.BatchUnBlackListAsync(credentials.AppId, batch.ToList(), 120000)
                        .ConfigureAwait(false)
                    : await UserApi.BatchBlackListAsync(credentials.AppId, batch.ToList(), 120000)
                        .ConfigureAwait(false);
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
                WeixinManagerResource.Get("Blacklist.NoSelected", "Select at least one user."));
        }

        public async Task<IReadOnlyList<WeixinKfAccountItem>> GetKfAccountsAsync(MpAccount account)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var basic = await CustomServiceApi.GetCustomBasicInfoAsync(credentials.AppId, 120000).ConfigureAwait(false);
            if (basic == null || basic.errcode != 0)
            {
                throw new InvalidOperationException(basic?.errmsg ?? WeixinManagerResource.Get(
                    "Kf.LoadFailed", "Failed to load customer-service accounts."));
            }

            CustomOnlineJson online = null;
            try
            {
                online = await CustomServiceApi.GetCustomOnlineInfoAsync(credentials.AppId, 120000).ConfigureAwait(false);
            }
            catch (Exception)
            {
                online = null;
            }

            var onlineMap = (online?.kf_online_list ?? new List<CustomOnline_Json>())
                .Where(item => !string.IsNullOrWhiteSpace(item?.kf_account))
                .GroupBy(item => item.kf_account)
                .ToDictionary(group => group.Key, group => group.First());

            return (basic.kf_list ?? new List<CustomInfo_Json>())
                .Where(item => !string.IsNullOrWhiteSpace(item?.kf_account))
                .Select(item =>
                {
                    onlineMap.TryGetValue(item.kf_account, out var live);
                    return new WeixinKfAccountItem(
                        item.kf_account,
                        item.kf_nick,
                        item.kf_id.ToString(),
                        item.kf_headimgurl,
                        live?.status,
                        live?.auto_accept,
                        live?.accepted_case);
                })
                .ToList();
        }

        public async Task<WeixinGatewayResult> AddKfAccountAsync(
            MpAccount account, string kfAccount, string nickname, string passwordMd5)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await CustomServiceApi.AddCustomAsync(
                credentials.AppId, kfAccount, nickname, passwordMd5, 120000).ConfigureAwait(false);
            return ToResult(result);
        }

        public async Task<WeixinGatewayResult> UpdateKfAccountAsync(
            MpAccount account, string kfAccount, string nickname, string passwordMd5)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await CustomServiceApi.UpdateCustomAsync(
                credentials.AppId, kfAccount, nickname, passwordMd5, 120000).ConfigureAwait(false);
            return ToResult(result);
        }

        public async Task<WeixinGatewayResult> InviteKfWorkerAsync(MpAccount account, string kfAccount, string inviteWx)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await CustomServiceApi.InviteWorkerAsync(
                credentials.AppId, kfAccount, inviteWx, 120000).ConfigureAwait(false);
            return ToResult(result);
        }

        public async Task<WeixinGatewayResult> DeleteKfAccountAsync(MpAccount account, string kfAccount)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await CustomServiceApi.DeleteCustomAsync(credentials.AppId, kfAccount, 120000)
                .ConfigureAwait(false);
            return ToResult(result);
        }

        public async Task<WeixinGatewayResult> UploadKfHeadimgAsync(MpAccount account, string kfAccount, string filePath)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await CustomServiceApi.UploadCustomHeadimgAsync(
                credentials.AppId, kfAccount, filePath, 120000).ConfigureAwait(false);
            return ToResult(result);
        }

        public async Task<IReadOnlyList<WeixinKfSessionItem>> GetKfSessionsAsync(MpAccount account, string kfAccount)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await CustomServiceApi.GetSessionListAsync(credentials.AppId, kfAccount, 120000)
                .ConfigureAwait(false);
            if (result == null || result.errcode != 0)
            {
                throw new InvalidOperationException(result?.errmsg ?? WeixinManagerResource.Get(
                    "Kf.LoadFailed", "Failed to load customer-service accounts."));
            }

            return (result.sessionlist ?? new List<SingleSessionList>())
                .Select(item => new WeixinKfSessionItem(item.openid, kfAccount, ParseUnixTime(item.createtime)))
                .ToList();
        }

        public async Task<WeixinKfSessionItem> GetKfSessionStateAsync(MpAccount account, string openId)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await CustomServiceApi.GetSessionStateAsync(credentials.AppId, openId, 120000)
                .ConfigureAwait(false);
            if (result == null || result.errcode != 0)
            {
                throw new InvalidOperationException(result?.errmsg ?? WeixinManagerResource.Get(
                    "Kf.LoadFailed", "Failed to load customer-service accounts."));
            }

            return new WeixinKfSessionItem(openId, result.kf_account, ParseUnixTime(result.createtime));
        }

        public async Task<IReadOnlyList<WeixinKfSessionItem>> GetKfWaitCasesAsync(MpAccount account)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await CustomServiceApi.GetWaitCaseAsync(credentials.AppId, 120000).ConfigureAwait(false);
            if (result == null || result.errcode != 0)
            {
                throw new InvalidOperationException(result?.errmsg ?? WeixinManagerResource.Get(
                    "Kf.LoadFailed", "Failed to load customer-service accounts."));
            }

            return (result.waitcaselist ?? new List<SingleWaitCase>())
                .Select(item => new WeixinKfSessionItem(item.openid, item.kf_account, ParseUnixTime(item.createtime)))
                .ToList();
        }

        public async Task<WeixinGatewayResult> CreateKfSessionAsync(
            MpAccount account, string openId, string kfAccount, string text)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await CustomServiceApi.CreateSessionAsync(
                credentials.AppId, openId, kfAccount, text, 120000).ConfigureAwait(false);
            return ToResult(result);
        }

        public async Task<WeixinGatewayResult> CloseKfSessionAsync(
            MpAccount account, string openId, string kfAccount, string text)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await CustomServiceApi.CloseSessionAsync(
                credentials.AppId, openId, kfAccount, text, 120000).ConfigureAwait(false);
            return ToResult(result);
        }

        public async Task<object> GetKfRecordsAsync(MpAccount account, DateTime start, DateTime end, int pageIndex)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await CustomServiceApi.GetRecordAsync(
                credentials.AppId, start, end, 1000, pageIndex, 120000).ConfigureAwait(false);
            if (result == null || result.errcode != 0)
            {
                throw new InvalidOperationException(result?.errmsg ?? WeixinManagerResource.Get(
                    "Kf.LoadFailed", "Failed to load customer-service accounts."));
            }

            return result;
        }

        public async Task<object> GetKfMessagesAsync(MpAccount account, DateTime start, DateTime end, long messageId)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await CustomServiceApi.GetMsgListAsync(
                credentials.AppId, start, end, messageId <= 0 ? 1 : messageId, 1000, 120000)
                .ConfigureAwait(false);
            if (result == null || result.errcode != 0)
            {
                throw new InvalidOperationException(result?.errmsg ?? WeixinManagerResource.Get(
                    "Kf.LoadFailed", "Failed to load customer-service accounts."));
            }

            return result;
        }

        public async Task<WeixinGatewayResult> PreviewGroupMessageAsync(
            MpAccount account, string messageType, string mediaId, string openId)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            if (!Enum.TryParse<GroupMessageType>(messageType, true, out var type))
            {
                type = GroupMessageType.mpnews;
            }

            var result = await GroupMessageApi.SendGroupMessagePreviewAsync(
                credentials.AppId, type, mediaId, openId, null, 120000).ConfigureAwait(false);
            return ToResult(result);
        }

        public async Task<WeixinGatewayResult> DeleteGroupMessageAsync(
            MpAccount account, string messageId, int? articleIndex)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await GroupMessageApi.DeleteSendMessageAsync(
                credentials.AppId, messageId, articleIndex, 120000).ConfigureAwait(false);
            return ToResult(result);
        }

        public async Task<object> GetGroupMessageSpeedAsync(MpAccount account)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await GroupMessageApi.GetSendSpeedAsync(credentials.AppId, 120000).ConfigureAwait(false);
            if (result == null || result.errcode != 0)
            {
                throw new InvalidOperationException(result?.errmsg ?? WeixinManagerResource.Get(
                    "Operations.GroupSubmitFailed", "Failed to submit the group task."));
            }

            return result;
        }

        public async Task<WeixinGatewayResult> SetGroupMessageSpeedAsync(MpAccount account, int speed)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await GroupMessageApi.SetSendSpeedAsync(credentials.AppId, speed, 120000)
                .ConfigureAwait(false);
            return ToResult(result);
        }

        public async Task<WeixinTemplateIndustry> GetTemplateIndustryAsync(MpAccount account)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await TemplateApi.GetIndustryAsync(credentials.AppId, 30000).ConfigureAwait(false);
            if (result == null || result.errcode != 0)
            {
                throw new InvalidOperationException(result?.errmsg ?? WeixinManagerResource.Get(
                    "Operations.LoadFailed", "Failed to load official-account operations."));
            }

            return new WeixinTemplateIndustry(
                result.primary_industry?.first_class,
                result.primary_industry?.second_class,
                result.primary_industry?.ConvertToIndustryCode() is IndustryCode primary ? (int)primary : 0,
                result.secondary_industry?.first_class,
                result.secondary_industry?.second_class,
                result.secondary_industry?.ConvertToIndustryCode() is IndustryCode secondary ? (int)secondary : 0);
        }

        public async Task<WeixinGatewayResult> SetTemplateIndustryAsync(
            MpAccount account, int primaryIndustry, int secondaryIndustry)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await TemplateApi.SetIndustryAsync(
                    credentials.AppId,
                    (IndustryCode)WeixinTemplateAdminRules.NormalizeIndustry(primaryIndustry),
                    (IndustryCode)WeixinTemplateAdminRules.NormalizeIndustry(secondaryIndustry),
                    30000)
                .ConfigureAwait(false);
            return ToResult(result);
        }

        public async Task<WeixinGatewayResult> AddPrivateTemplateAsync(MpAccount account, string templateIdShort)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await TemplateApi.AddTemplateAsync(
                    credentials.AppId, WeixinTemplateAdminRules.NormalizeShortId(templateIdShort), 30000)
                .ConfigureAwait(false);
            return new WeixinGatewayResult(
                result?.errcode == 0 && !string.IsNullOrWhiteSpace(result.template_id),
                result?.template_id,
                result?.errcode.ToString(),
                result?.errmsg);
        }

        public async Task<WeixinGatewayResult> DeletePrivateTemplateAsync(MpAccount account, string templateId)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await TemplateApi.DelPrivateTemplateAsync(
                    credentials.AppId, WeixinTemplateAdminRules.NormalizeTemplateId(templateId), 30000)
                .ConfigureAwait(false);
            return ToResult(result);
        }

        public async Task<WeixinRemoteAutoReply> GetRemoteAutoReplyAsync(MpAccount account)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await AutoReplyApi.GetCurrentAutoreplyInfoAsync(credentials.AppId).ConfigureAwait(false);
            if (result == null || result.errcode != 0)
            {
                throw new InvalidOperationException(result?.errmsg ?? WeixinManagerResource.Get(
                    "Operations.LoadFailed", "Failed to load official-account operations."));
            }

            var keywords = (result.keyword_autoreply_info?.list ?? new List<KeywordAutoReplyInfo_Item>())
                .Select(item => new WeixinRemoteAutoReplyRule(
                    item.rule_name,
                    item.reply_mode.ToString(),
                    (item.keyword_list_info ?? new List<KeywordListInfoItem>())
                        .Select(keyword => keyword.content)
                        .Where(content => !string.IsNullOrWhiteSpace(content))
                        .ToArray(),
                    (item.reply_list_info ?? new List<ReplyListInfoItem>())
                        .Select(reply => reply.content)
                        .Where(content => !string.IsNullOrWhiteSpace(content))
                        .ToArray()))
                .ToArray();

            return new WeixinRemoteAutoReply(
                result.is_add_friend_reply_open == 1,
                result.is_autoreply_open == 1,
                result.add_friend_autoreply_info?.content,
                result.message_default_autoreply_info?.content,
                keywords);
        }

        public async Task<IReadOnlyList<string>> GetCallbackIpsAsync(MpAccount account)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await CommonApi.GetCallBackIpAsync(credentials.AppId).ConfigureAwait(false);
            if (result == null || result.errcode != 0)
            {
                throw new InvalidOperationException(result?.errmsg ?? WeixinManagerResource.Get(
                    "Account.CallbackIpsFailed", "Failed to load WeChat callback IPs."));
            }

            return (result.ip_list ?? Array.Empty<string>())
                .Where(ip => !string.IsNullOrWhiteSpace(ip))
                .Distinct(StringComparer.Ordinal)
                .ToArray();
        }

        public async Task<WeixinGatewayResult> ClearQuotaAsync(MpAccount account)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await CommonApi.ClearQuotaAsync(credentials.AppId, credentials.AppId, 30000)
                .ConfigureAwait(false);
            return ToResult(result);
        }

        public async Task<IReadOnlyList<WeixinConditionalMenuItem>> GetConditionalMenusAsync(MpAccount account)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            GetMenuResult menuResult;
            try
            {
                menuResult = CommonApi.GetMenu(credentials.AppId);
            }
            catch (Senparc.Weixin.Exceptions.WeixinMenuException ex)
            {
                throw new InvalidOperationException(ex.Message);
            }

            if (menuResult == null || (menuResult.errcode != 0 && menuResult.conditionalmenu == null))
            {
                throw new InvalidOperationException(menuResult?.errmsg ?? WeixinManagerResource.Get(
                    "Menu.LoadFailed", "Failed to load the official-account menu."));
            }

            return (menuResult.conditionalmenu ?? new List<Senparc.Weixin.MP.Entities.Menu.ConditionalButtonGroup>())
                .Select(menu => new WeixinConditionalMenuItem(
                    menu.menuid.ToString(),
                    menu.button?.Count ?? 0,
                    menu.matchrule?.tag_id,
                    menu.matchrule?.sex,
                    menu.matchrule?.country,
                    menu.matchrule?.province,
                    menu.matchrule?.city,
                    menu.matchrule?.client_platform_type,
                    menu.matchrule?.language))
                .ToArray();
        }

        public async Task<WeixinGatewayResult> CreateConditionalMenuAsync(
            MpAccount account, object menu, WeixinConditionalMenuMatchRule matchRule)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var accessToken = await AccessTokenContainer.GetAccessTokenAsync(credentials.AppId)
                .ConfigureAwait(false);
            var payload = menu is JObject jsonObject
                ? (JObject)jsonObject.DeepClone()
                : JObject.FromObject(menu);
            RemoveNullValues(payload);
            payload["matchrule"] = new JObject
            {
                ["tag_id"] = matchRule.TagId,
                ["sex"] = matchRule.Sex,
                ["country"] = matchRule.Country,
                ["province"] = matchRule.Province,
                ["city"] = matchRule.City,
                ["client_platform_type"] = matchRule.ClientPlatformType,
                ["language"] = matchRule.Language
            };
            RemoveNullValues(payload);

            using var client = _httpClientFactory.CreateClient();
            using var content = new StringContent(
                payload.ToString(Formatting.None),
                Encoding.UTF8,
                "application/json");
            using var response = await client.PostAsync(
                "https://api.weixin.qq.com/cgi-bin/menu/addconditional?access_token="
                + Uri.EscapeDataString(accessToken),
                content).ConfigureAwait(false);
            var responseText = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            var result = JsonConvert.DeserializeObject<CreateMenuConditionalResult>(responseText);
            return new WeixinGatewayResult(
                response.IsSuccessStatusCode && result?.errcode == 0 && result.menuid > 0,
                result?.menuid.ToString(),
                result?.errcode.ToString(),
                result?.errmsg);
        }

        public async Task<WeixinGatewayResult> DeleteConditionalMenuAsync(MpAccount account, string menuId)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = CommonApi.DeleteMenuConditional(
                credentials.AppId, WeixinConditionalMenuRules.RequireMenuId(menuId));
            return ToResult(result);
        }

        public async Task<object> TryMatchMenuAsync(MpAccount account, string userId)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = CommonApi.TryMatch(
                credentials.AppId, WeixinConditionalMenuRules.RequireUserId(userId));
            if (result == null || result.errcode != 0)
            {
                throw new InvalidOperationException(result?.errmsg ?? WeixinManagerResource.Get(
                    "Menu.MatchFailed", "Failed to match the personalized menu."));
            }

            return new
            {
                buttons = result.button?.Select(button => button.name).ToArray() ?? Array.Empty<string>()
            };
        }

        public async Task<WeixinGatewayResult> ShortenUrlAsync(MpAccount account, string longUrl)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await UrlApi.ShortUrlAsync(credentials.AppId, "long2short", longUrl, 120000)
                .ConfigureAwait(false);
            return new WeixinGatewayResult(
                result?.errcode == 0 && !string.IsNullOrWhiteSpace(result.short_url),
                result?.short_url,
                result?.errcode.ToString(),
                result?.errmsg);
        }

        public async Task<IReadOnlyList<string>> GetApiDomainIpsAsync(MpAccount account)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await CommonApi.GetApiDomainIpAsync(credentials.AppId, 30000).ConfigureAwait(false);
            if (result == null || result.errcode != 0)
            {
                throw new InvalidOperationException(result?.errmsg ?? WeixinManagerResource.Get(
                    "Account.ApiDomainIpsFailed", "Failed to load WeChat API domain IPs."));
            }

            return (result.ip_list ?? Array.Empty<string>())
                .Where(ip => !string.IsNullOrWhiteSpace(ip))
                .Distinct(StringComparer.Ordinal)
                .ToArray();
        }

        public async Task<WeixinCallbackCheckResult> CheckCallbackAsync(
            MpAccount account, string action, string checkOperator)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await CommonApi.CallbackCheckAsync(
                    credentials.AppId,
                    Enum.Parse<Senparc.Weixin.MP.Entities.CallbackCheckAction>(
                        WeixinCallbackCheckRules.NormalizeAction(action)),
                    Enum.Parse<Senparc.Weixin.MP.Entities.CallbackCheckOperator>(
                        WeixinCallbackCheckRules.NormalizeOperator(checkOperator)),
                    30000)
                .ConfigureAwait(false);
            if (result == null || result.errcode != 0)
            {
                throw new InvalidOperationException(result?.errmsg ?? WeixinManagerResource.Get(
                    "Account.CallbackCheckFailed", "Failed to check callback connectivity."));
            }

            return new WeixinCallbackCheckResult(
                (result.dns ?? Array.Empty<Senparc.Weixin.MP.Entities.CallbackCheckDnsResult>())
                    .Select(item => new WeixinCallbackDnsResult(item.ip, item.real_operator))
                    .ToArray(),
                (result.ping ?? Array.Empty<Senparc.Weixin.MP.Entities.CallbackCheckPingResult>())
                    .Select(item => new WeixinCallbackPingResult(
                        item.ip, item.from_operator, item.package_loss, item.time))
                    .ToArray());
        }

        public async Task<IReadOnlyList<WeixinSubscribeCategory>> GetSubscribeCategoriesAsync(MpAccount account)
        {
            var accessToken = await GetAccessTokenAsync(account).ConfigureAwait(false);
            var result = await NewTmplApi.GetCategoryAsync(accessToken, 30000).ConfigureAwait(false);
            EnsureSubscribeSuccess(result?.errcode == 0, result?.errmsg);
            return (result.data ?? new List<Senparc.Weixin.MP.AdvancedAPIs.NewTmpl.NewTmplJson.GetCategoryJsonResultt_data>())
                .Select(item => new WeixinSubscribeCategory(item.id, item.name))
                .ToArray();
        }

        public async Task<(IReadOnlyList<WeixinSubscribeLibraryItem> Items, int Total)> GetSubscribeLibraryAsync(
            MpAccount account, string categoryIds, int start, int limit)
        {
            var accessToken = await GetAccessTokenAsync(account).ConfigureAwait(false);
            var ids = (categoryIds ?? string.Empty).Trim();
            if (ids.Length == 0)
            {
                var categories = await GetSubscribeCategoriesAsync(account).ConfigureAwait(false);
                ids = string.Join(",", categories.Select(item => item.Id));
            }

            if (string.IsNullOrWhiteSpace(ids))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Operations.SubscribeCategoryRequired", "Configure the official-account service category first."));
            }

            var result = await NewTmplApi.GetPubTemplateTitlesAsync(
                    accessToken, ids, Math.Max(0, start), Math.Clamp(limit <= 0 ? 20 : limit, 1, 30), 30000)
                .ConfigureAwait(false);
            EnsureSubscribeSuccess(result?.errcode == 0, result?.errmsg);
            var items = (result.data ?? new List<Senparc.Weixin.MP.AdvancedAPIs.NewTmpl.NewTmplJson.GetPubTemplateTitlesJsonResult_Data>())
                .Select(item => new WeixinSubscribeLibraryItem(item.tid, item.title, item.type, item.categoryId))
                .ToArray();
            return (items, result.count);
        }

        public async Task<IReadOnlyList<WeixinSubscribeKeyword>> GetSubscribeKeywordsAsync(MpAccount account, string tid)
        {
            var accessToken = await GetAccessTokenAsync(account).ConfigureAwait(false);
            var result = await NewTmplApi.GetPubTemplateKeyWordsByIdAsync(
                    accessToken, WeixinOfficialSubscribeRules.RequireTid(tid), 30000)
                .ConfigureAwait(false);
            EnsureSubscribeSuccess(result?.errcode == 0, result?.errmsg);
            return (result.data ?? new List<Senparc.Weixin.MP.AdvancedAPIs.NewTmpl.NewTmplJson.GetPubTemplateKeyWordsByIdJsonResult_Data>())
                .Select(item => new WeixinSubscribeKeyword(item.kid, item.name, item.example, item.rule))
                .ToArray();
        }

        public async Task<IReadOnlyList<WeixinSubscribeTemplate>> GetSubscribeTemplatesAsync(MpAccount account)
        {
            var accessToken = await GetAccessTokenAsync(account).ConfigureAwait(false);
            var result = await NewTmplApi.GetTemplateListAsync(accessToken, 30000).ConfigureAwait(false);
            EnsureSubscribeSuccess(result?.errcode == 0, result?.errmsg);
            return (result.data ?? new List<Senparc.Weixin.MP.AdvancedAPIs.NewTmpl.NewTmplJson.GetTemplateListJsonResult_data>())
                .Where(item => !string.IsNullOrWhiteSpace(item.priTmplId))
                .Select(item => new WeixinSubscribeTemplate(
                    item.priTmplId,
                    item.title,
                    item.content,
                    item.type,
                    WeixinPrivateTemplateFields.Parse(item.content)))
                .ToArray();
        }

        public async Task<WeixinGatewayResult> InstallSubscribeTemplateAsync(
            MpAccount account, string tid, int[] keywords, string sceneDesc)
        {
            var accessToken = await GetAccessTokenAsync(account).ConfigureAwait(false);
            var result = await NewTmplApi.AddTemplateAsync(
                    accessToken,
                    WeixinOfficialSubscribeRules.RequireTid(tid),
                    WeixinOfficialSubscribeRules.RequireKeywords(keywords),
                    WeixinOfficialSubscribeRules.RequireSceneDesc(sceneDesc),
                    30000)
                .ConfigureAwait(false);
            return new WeixinGatewayResult(
                result?.errcode == 0 && !string.IsNullOrWhiteSpace(result.priTmplId),
                result?.priTmplId,
                result?.errcode.ToString(),
                result?.errmsg);
        }

        public async Task<WeixinGatewayResult> DeleteSubscribeTemplateAsync(MpAccount account, string templateId)
        {
            var accessToken = await GetAccessTokenAsync(account).ConfigureAwait(false);
            var result = await NewTmplApi.DelTemplateAsync(
                    accessToken, WeixinTemplateAdminRules.NormalizeTemplateId(templateId), 30000)
                .ConfigureAwait(false);
            return ToResult(result);
        }

        public async Task<WeixinGatewayResult> SendSubscribeNoticeAsync(
            MpAccount account, string openId, string templateId, string page, string dataJson)
        {
            WeixinOfficialSubscribeRules.RequireSend(openId, templateId, dataJson);
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var payload = JObject.Parse(dataJson);
            var data = new TemplateMessageData();
            foreach (var property in payload.Properties())
            {
                data[property.Name] = new TemplateMessageDataValue(property.Value?["value"]?.ToString());
            }

            var result = await NewTmplApi.BizSendAsync(
                    credentials.AppId,
                    openId.Trim(),
                    templateId.Trim(),
                    data,
                    string.IsNullOrWhiteSpace(page) ? null : page.Trim(),
                    null,
                    30000)
                .ConfigureAwait(false);
            return ToResult(result);
        }

        public async Task<WeixinGatewayResult> UploadTemporaryMediaAsync(
            MpAccount account, string mediaType, Stream content, string fileName, long length)
        {
            WeixinTemporaryMediaRules.ValidateUpload(mediaType, fileName, length);
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var extension = Path.GetExtension(fileName);
            var tempPath = Path.Combine(Path.GetTempPath(), "ncf-wx-temp-" + Guid.NewGuid().ToString("N") + extension);
            try
            {
                await using (var file = File.Create(tempPath))
                {
                    if (content.CanSeek)
                    {
                        content.Position = 0;
                    }

                    await content.CopyToAsync(file).ConfigureAwait(false);
                }

                var type = Enum.Parse<UploadMediaFileType>(WeixinTemporaryMediaRules.NormalizeType(mediaType), true);
                var result = await MediaApi.UploadTemporaryMediaAsync(credentials.AppId, type, tempPath, 120000)
                    .ConfigureAwait(false);
                var mediaId = type == UploadMediaFileType.thumb ? result?.thumb_media_id : result?.media_id;
                if (string.IsNullOrWhiteSpace(mediaId))
                {
                    mediaId = result?.media_id ?? result?.thumb_media_id;
                }

                return new WeixinGatewayResult(
                    result?.errcode == 0 && !string.IsNullOrWhiteSpace(mediaId),
                    mediaId,
                    result?.errcode.ToString(),
                    result?.errmsg);
            }
            finally
            {
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
        }

        public async Task<WeixinTemporaryMediaDownload> DownloadTemporaryMediaAsync(MpAccount account, string mediaId)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            await using var stream = new MemoryStream();
            await MediaApi.GetAsync(credentials.AppId, WeixinTemporaryMediaRules.RequireMediaId(mediaId), stream)
                .ConfigureAwait(false);
            var content = stream.ToArray();
            if (content.Length == 0)
            {
                return new WeixinTemporaryMediaDownload(
                    false, Array.Empty<byte>(), null,
                    WeixinManagerResource.Get("Media.TemporaryDownloadFailed", "Failed to download the temporary media."));
            }

            if (content[0] == (byte)'{')
            {
                try
                {
                    var json = JObject.Parse(Encoding.UTF8.GetString(content));
                    if (json["errcode"] != null && json.Value<int>("errcode") != 0)
                    {
                        return new WeixinTemporaryMediaDownload(
                            false, Array.Empty<byte>(), null,
                            json.Value<string>("errmsg") ?? WeixinManagerResource.Get(
                                "Media.TemporaryDownloadFailed", "Failed to download the temporary media."));
                    }
                }
                catch (Newtonsoft.Json.JsonException)
                {
                }
            }

            return new WeixinTemporaryMediaDownload(true, content, "application/octet-stream", null);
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
            var accessToken = await AccessTokenContainer.GetAccessTokenAsync(credentials.AppId)
                .ConfigureAwait(false);
            using var client = _httpClientFactory.CreateClient();
            using var content = new StringContent(
                System.Text.Json.JsonSerializer.Serialize(new { msg_id = messageId.Trim() }),
                Encoding.UTF8,
                "application/json");
            using var response = await client.PostAsync(
                Config.ApiMpHost + "/cgi-bin/message/mass/get?access_token="
                + Uri.EscapeDataString(accessToken),
                content).ConfigureAwait(false);
            var responseText = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(
                    $"微信群发状态查询失败，HTTP 状态码：{(int)response.StatusCode}。");
            }

            return ParseGroupMessageStatusResponse(responseText, messageId.Trim());
        }

        private static WeixinGatewayResult ToResult(WxJsonResult result)
            => new(result?.errcode == 0, null, result?.errcode.ToString(), result?.errmsg);

        private static long ParseUnixTime(string value)
            => long.TryParse(value, out var parsed) ? parsed : 0;

        private async Task<MpAccountCredentials> EnsureRegisteredAsync(MpAccount account)
        {
            var credentials = _accounts.GetCredentials(account);
            if (!await AccessTokenContainer.CheckRegisteredAsync(credentials.AppId).ConfigureAwait(false))
            {
                await _accounts.RegisterAccessTokenAsync(account).ConfigureAwait(false);
            }
            return credentials;
        }

        private async Task<string> GetAccessTokenAsync(MpAccount account)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            return await AccessTokenContainer.GetAccessTokenAsync(credentials.AppId).ConfigureAwait(false);
        }

        private static void EnsureSubscribeSuccess(bool success, string errorMessage)
        {
            if (!success)
            {
                throw new InvalidOperationException(errorMessage ?? WeixinManagerResource.Get(
                    "Operations.LoadFailed", "Failed to load official-account operations."));
            }
        }
    }
}

/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinOfficialAccountGateway.cs
    File description: Typed gateway for official-account SDK operations.

    Created by: Senparc - 20261224

----------------------------------------------------------------*/

using Senparc.Weixin.MP.AdvancedAPIs;
using Senparc.Weixin.MP.AdvancedAPIs.Draft;
using Senparc.Weixin.MP.AdvancedAPIs.Draft.DraftJson;
using Senparc.Weixin.MP.CommonAPIs;
using Senparc.Weixin.MP.Containers;
using Senparc.Weixin.MP;
using System.Net.Http;
using System.Net.Http.Json;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using System;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    public sealed record WeixinGatewayResult(bool Success, string Value, string ErrorCode, string ErrorMessage);

    /// <summary>
    /// Owns credential selection and SDK calls for official-account operations.
    /// </summary>
    public sealed class WeixinOfficialAccountGateway
    {
        private readonly MpAccountService _accounts;
        private readonly IHttpClientFactory _httpClientFactory;

        public WeixinOfficialAccountGateway(MpAccountService accounts, IHttpClientFactory httpClientFactory)
        {
            _accounts = accounts;
            _httpClientFactory = httpClientFactory;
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
                result?.errmsg);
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

        public async Task<WeixinGatewayResult> CreateMenuAsync(MpAccount account, object menu)
        {
            var credentials = await EnsureRegisteredAsync(account).ConfigureAwait(false);
            var result = await Task.Run(() => CommonApi.CreateMenu(credentials.AppId, menu)).ConfigureAwait(false);
            return new WeixinGatewayResult(
                string.Equals(result?.errmsg, "ok", StringComparison.OrdinalIgnoreCase),
                null,
                result?.errcode.ToString(),
                result?.errmsg);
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
            var client = _httpClientFactory.CreateClient();
            using var response = await client.PostAsJsonAsync(
                "https://api.weixin.qq.com/cgi-bin/freepublish/submit?access_token="
                + Uri.EscapeDataString(accessToken),
                new { media_id = mediaId }).ConfigureAwait(false);
            var payload = await response.Content.ReadFromJsonAsync<FreePublishResponse>()
                .ConfigureAwait(false);
            var success = response.IsSuccessStatusCode && payload?.errcode == 0;
            return new WeixinGatewayResult(
                success,
                payload?.publish_id?.ToString(),
                payload?.errcode.ToString(),
                payload?.errmsg);
        }

        private sealed class FreePublishResponse
        {
            public int errcode { get; set; }
            public string errmsg { get; set; }
            public long? publish_id { get; set; }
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

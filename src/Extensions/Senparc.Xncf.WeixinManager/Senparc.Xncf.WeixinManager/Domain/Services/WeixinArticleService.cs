/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinArticleService.cs
    File description: Application service for official-account article workflows.

    Created by: Senparc - 20261224

    Modified by: Senparc - 20261231
    Change description: Import remote drafts into the article editor and update existing WeChat drafts.

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Http;
using Senparc.CO2NET.Trace;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Service;
using Senparc.Weixin;
using Senparc.Weixin.MP.AdvancedAPIs.Draft;
using Senparc.Weixin.MP.AdvancedAPIs.Draft.DraftJson;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    /// <summary>
    /// Coordinates local article versions, Weixin article-image uploads, and draft synchronization.
    /// </summary>
    public sealed class WeixinArticleService
    {
        private const long ArticleImageLimit = 1024 * 1024;

        private readonly MpAccountService _accounts;
        private readonly ServiceBase<WeixinArticle> _articles;
        private readonly ServiceBase<WeixinArticleVersion> _versions;
        private readonly ServiceBase<WeixinMediaAsset> _assets;
        private readonly ServiceBase<WeixinArticlePublishRecord> _publishRecords;
        private readonly WeixinAuditLogService _audit;
        private readonly WeixinOfficialAccountGateway _gateway;
        private readonly WeixinMediaSyncService _mediaSync;

        public WeixinArticleService(
            MpAccountService accounts,
            ServiceBase<WeixinArticle> articles,
            ServiceBase<WeixinArticleVersion> versions,
            ServiceBase<WeixinMediaAsset> assets,
            ServiceBase<WeixinArticlePublishRecord> publishRecords,
            WeixinAuditLogService audit,
            WeixinOfficialAccountGateway gateway,
            WeixinMediaSyncService mediaSync)
        {
            _accounts = accounts;
            _articles = articles;
            _versions = versions;
            _assets = assets;
            _publishRecords = publishRecords;
            _audit = audit;
            _gateway = gateway;
            _mediaSync = mediaSync;
        }

        public async Task<WeixinArticlePageResult> SearchAsync(int accountId, int pageIndex, int pageSize, string keyword)
        {
            EnsurePageArguments(ref pageIndex, ref pageSize);
            var normalized = keyword?.Trim();
            var result = await _articles.GetObjectListAsync(
                pageIndex,
                pageSize,
                z => z.MpAccountId == accountId
                    && (string.IsNullOrWhiteSpace(normalized) || z.Title.Contains(normalized)),
                z => z.LastUpdateTime,
                OrderingType.Descending).ConfigureAwait(false);

            return new WeixinArticlePageResult
            {
                TotalCount = result.TotalCount,
                PageIndex = result.PageIndex,
                PageCount = result.PageCount,
                Items = result.Select(ToListDto).ToList()
            };
        }

        public async Task<WeixinArticleEditDto> GetEditDtoAsync(int accountId, int articleId)
        {
            var article = await _articles.GetObjectAsync(z => z.Id == articleId && z.MpAccountId == accountId)
                .ConfigureAwait(false);
            if (article == null)
            {
                return null;
            }

            var version = await _versions.GetObjectAsync(
                z => z.WeixinArticleId == article.Id && z.VersionNo == article.CurrentVersionNo)
                .ConfigureAwait(false);
            if (version == null)
            {
                version = (await _versions.GetFullListAsync(
                    z => z.WeixinArticleId == article.Id,
                    z => z.VersionNo,
                    OrderingType.Descending).ConfigureAwait(false)).FirstOrDefault();
            }

            return new WeixinArticleEditDto
            {
                Id = article.Id,
                AccountId = article.MpAccountId,
                GroupKey = article.GroupKey,
                SortOrder = article.SortOrder,
                Title = version?.Title ?? article.Title,
                Author = version?.Author ?? article.Author,
                Digest = version?.Digest ?? article.Digest,
                ContentSourceUrl = article.ContentSourceUrl,
                ContentHtml = version?.ContentHtml ?? string.Empty,
                CoverMediaId = version?.CoverMediaId,
                ChangeNote = version?.ChangeNote
            };
        }

        public async Task<IReadOnlyList<WeixinArticleEditDto>> GetGroupEditDtosAsync(int accountId, int articleId)
        {
            var article = await _articles.GetObjectAsync(z => z.Id == articleId && z.MpAccountId == accountId)
                .ConfigureAwait(false);
            if (article == null)
            {
                return Array.Empty<WeixinArticleEditDto>();
            }

            var group = string.IsNullOrWhiteSpace(article.GroupKey)
                ? new[] { article }
                : (await _articles.GetFullListAsync(
                    z => z.MpAccountId == accountId && z.GroupKey == article.GroupKey,
                    z => z.SortOrder,
                    OrderingType.Ascending).ConfigureAwait(false)).ToArray();
            var result = new List<WeixinArticleEditDto>();
            foreach (var item in group)
            {
                var dto = await GetEditDtoAsync(accountId, item.Id).ConfigureAwait(false);
                if (dto != null) result.Add(dto);
            }
            return result;
        }

        /// <summary>
        /// Opens a remote WeChat draft in the local article editor.
        /// Existing local articles with the same media_id are reused; otherwise the
        /// remote draft is imported as a local article group.
        /// </summary>
        public async Task<int> OpenRemoteDraftAsync(int accountId, string mediaId, string operatorName)
        {
            if (string.IsNullOrWhiteSpace(mediaId))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Mp.Draft.MediaIdRequired", "Draft parameters are incomplete."));
            }

            var account = await _accounts.GetObjectAsync(z => z.Id == accountId).ConfigureAwait(false);
            EnsureAccount(account);
            var normalizedMediaId = mediaId.Trim();
            var existing = (await _articles.GetFullListAsync(
                z => z.MpAccountId == accountId && z.RemoteMediaId == normalizedMediaId,
                z => z.SortOrder,
                OrderingType.Ascending).ConfigureAwait(false)).FirstOrDefault();
            if (existing != null)
            {
                SenparcTrace.SendCustomLog("WeixinManager.Draft",
                    $"reuse local article {existing.Id} for media {normalizedMediaId}");
                return existing.Id;
            }

            var remoteArticles = await _gateway.GetDraftAsync(account, normalizedMediaId).ConfigureAwait(false);
            if (remoteArticles == null || remoteArticles.Count == 0)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Mp.Draft.ImportEmpty", "The WeChat draft has no editable articles."));
            }
            if (remoteArticles.Count > 8)
            {
                throw new InvalidOperationException("一次微信图文草稿最多包含 8 篇文章。");
            }

            var groupKey = Guid.NewGuid().ToString("N");
            WeixinArticle first = null;
            for (var index = 0; index < remoteArticles.Count; index++)
            {
                var remote = remoteArticles[index];
                var saved = await SaveAsync(new WeixinArticleEditDto
                {
                    AccountId = accountId,
                    GroupKey = groupKey,
                    SortOrder = index,
                    Title = string.IsNullOrWhiteSpace(remote.Title)
                        ? WeixinManagerResource.Get("Article.Untitled", "Untitled")
                        : remote.Title,
                    Author = remote.Author,
                    Digest = remote.Digest,
                    ContentSourceUrl = remote.ContentSourceUrl,
                    ContentHtml = string.IsNullOrWhiteSpace(remote.Content) ? "<p></p>" : remote.Content,
                    CoverMediaId = remote.ThumbMediaId,
                    ChangeNote = WeixinManagerResource.Get(
                        "Mp.Draft.ImportedChangeNote", "Imported from WeChat draft.")
                }, operatorName).ConfigureAwait(false);
                saved.MarkDraftSynced(normalizedMediaId);
                await _articles.SaveObjectAsync(saved).ConfigureAwait(false);
                first ??= saved;
            }

            await _audit.RecordAsync(accountId, PlatformType.MP, operatorName,
                "article.draft.import", true, $"media:{normalizedMediaId};article:{first.Id}")
                .ConfigureAwait(false);
            SenparcTrace.SendCustomLog("WeixinManager.Draft",
                $"imported media {normalizedMediaId} as article {first.Id} count={remoteArticles.Count}");
            return first.Id;
        }

        public async Task<WeixinArticle> SaveAsync(WeixinArticleEditDto dto, string operatorName)
        {
            ValidateArticle(dto);
            var account = await _accounts.GetObjectAsync(z => z.Id == dto.AccountId).ConfigureAwait(false);
            EnsureAccount(account);

            var article = dto.Id > 0
                ? await _articles.GetObjectAsync(z => z.Id == dto.Id && z.MpAccountId == dto.AccountId).ConfigureAwait(false)
                : new WeixinArticle(dto.AccountId, dto.Title);
            if (article == null)
            {
                throw new InvalidOperationException("文章不存在或不属于当前公众号。");
            }

            article.UpdateProfile(dto.Title, dto.Author, dto.Digest, dto.ContentSourceUrl);
            article.SetGroup(dto.GroupKey ?? article.GroupKey, dto.SortOrder);
            await _articles.SaveObjectAsync(article).ConfigureAwait(false);

            var latestVersion = (await _versions.GetFullListAsync(
                z => z.WeixinArticleId == article.Id,
                z => z.VersionNo,
                OrderingType.Descending).ConfigureAwait(false)).FirstOrDefault();
            var version = new WeixinArticleVersion(
                article.Id,
                (latestVersion?.VersionNo ?? 0) + 1,
                dto.Title,
                dto.Author,
                dto.Digest,
                SanitizeContentHtml(dto.ContentHtml),
                dto.CoverMediaId,
                operatorName,
                dto.ChangeNote);
            await _versions.SaveObjectAsync(version).ConfigureAwait(false);
            article.SetCurrentVersion(version.VersionNo);
            await _articles.SaveObjectAsync(article).ConfigureAwait(false);
            await _audit.RecordAsync(article.MpAccountId, PlatformType.MP, operatorName,
                "article.save", true, $"article:{article.Id};version:{version.VersionNo}").ConfigureAwait(false);
            return article;
        }

        public async Task<WeixinMediaAsset> UploadArticleImageAsync(
            int accountId, Stream input, string fileName, string contentType, long length)
        {
            if (input == null)
            {
                throw new ArgumentNullException(nameof(input));
            }

            if (length > ArticleImageLimit)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Article.ImageLimit", "Article images must be 1 MB or smaller."));
            }
            if (!string.Equals(contentType, "image/jpeg", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(contentType, "image/png", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Article.ImageFormat", "Article images must be JPG or PNG."));
            }

            var account = await _accounts.GetObjectAsync(z => z.Id == accountId).ConfigureAwait(false);
            EnsureAccount(account);
            var temporaryPath = Path.Combine(
                Path.GetTempPath(),
                $"ncf-weixin-{Guid.NewGuid():N}{GetImageExtension(fileName, contentType)}");
            try
            {
                await CopyWithLimitAsync(input, temporaryPath, ArticleImageLimit).ConfigureAwait(false);
                var result = await _gateway.UploadArticleImageAsync(account, temporaryPath).ConfigureAwait(false);
                if (!result.Success)
                {
                    throw new InvalidOperationException(result.ErrorMessage ?? "微信未返回正文图片地址。");
                }

                var asset = new WeixinMediaAsset(
                    accountId,
                    "article-image",
                    Path.GetFileNameWithoutExtension(fileName) ?? "正文图片",
                    fileName,
                    contentType,
                    new FileInfo(temporaryPath).Length,
                    null,
                    result.Value,
                    true);
                await _assets.SaveObjectAsync(asset).ConfigureAwait(false);
                await _mediaSync.CacheUploadedFileAsync(asset, temporaryPath).ConfigureAwait(false);
                await _audit.RecordAsync(accountId, PlatformType.MP, null,
                    "article.image.upload", true, $"asset:{asset.Id}").ConfigureAwait(false);
                return asset;
            }
            catch (Exception ex)
            {
                await _audit.RecordAsync(accountId, PlatformType.MP, null,
                    "article.image.upload", false, ex.GetType().Name).ConfigureAwait(false);
                throw;
            }
            finally
            {
                if (File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }
            }
        }

        public async Task<WeixinMediaAsset> UploadCoverImageAsync(
            int accountId, Stream input, string fileName, string contentType, long length,
            string mediaType = "article-cover")
        {
            const long coverLimit = 10 * 1024 * 1024;
            if (input == null)
            {
                throw new ArgumentNullException(nameof(input));
            }
            if (length > coverLimit)
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Article.CoverLimit", "Cover images must be 10 MB or smaller."));
            }
            if (!IsSupportedPermanentImage(contentType))
            {
                throw new InvalidOperationException(WeixinManagerResource.Get(
                    "Article.CoverFormat", "Cover images support BMP, PNG, JPEG, JPG, and GIF."));
            }

            var account = await _accounts.GetObjectAsync(z => z.Id == accountId).ConfigureAwait(false);
            EnsureAccount(account);
            var temporaryPath = Path.Combine(
                Path.GetTempPath(),
                $"ncf-weixin-cover-{Guid.NewGuid():N}{GetImageExtension(fileName, contentType)}");
            try
            {
                await CopyWithLimitAsync(input, temporaryPath, coverLimit).ConfigureAwait(false);
                var result = await _gateway.UploadPermanentImageAsync(account, temporaryPath).ConfigureAwait(false);
                if (!result.Success)
                {
                    throw new InvalidOperationException(result.ErrorMessage ?? "微信未返回封面 media_id。");
                }

                var asset = new WeixinMediaAsset(
                    accountId,
                    mediaType,
                    Path.GetFileNameWithoutExtension(fileName) ?? "文章封面",
                    fileName,
                    contentType,
                    new FileInfo(temporaryPath).Length,
                    result.Value,
                    result.RemoteUrl,
                    false);
                await _assets.SaveObjectAsync(asset).ConfigureAwait(false);
                await _mediaSync.CacheUploadedFileAsync(asset, temporaryPath).ConfigureAwait(false);
                return asset;
            }
            finally
            {
                if (File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }
            }
        }

        public async Task<WeixinArticlePublishRecord> SaveDraftAsync(int accountId, int articleId,
            string operatorName)
        {
            var account = await _accounts.GetObjectAsync(z => z.Id == accountId).ConfigureAwait(false);
            EnsureAccount(account);
            var article = await _articles.GetObjectAsync(z => z.Id == articleId && z.MpAccountId == accountId)
                .ConfigureAwait(false);
            if (article == null)
            {
                throw new InvalidOperationException("文章不存在或不属于当前公众号。");
            }

            var version = await _versions.GetObjectAsync(
                z => z.WeixinArticleId == article.Id && z.VersionNo == article.CurrentVersionNo)
                .ConfigureAwait(false);
            if (version == null) throw new InvalidOperationException("文章版本不存在。");

            var groupArticles = string.IsNullOrWhiteSpace(article.GroupKey)
                ? new[] { article }
                : (await _articles.GetFullListAsync(
                    z => z.MpAccountId == accountId && z.GroupKey == article.GroupKey,
                    z => z.SortOrder,
                    OrderingType.Ascending).ConfigureAwait(false)).ToArray();
            if (groupArticles.Length > 8)
            {
                throw new InvalidOperationException("一次微信图文草稿最多包含 8 篇文章。");
            }

            var drafts = new List<DraftModel>();
            foreach (var groupArticle in groupArticles)
            {
                var groupVersion = await _versions.GetObjectAsync(
                    z => z.WeixinArticleId == groupArticle.Id && z.VersionNo == groupArticle.CurrentVersionNo)
                    .ConfigureAwait(false);
                if (groupVersion == null || string.IsNullOrWhiteSpace(groupVersion.CoverMediaId))
                {
                    throw new InvalidOperationException("图文合集中的每篇文章都必须设置封面 media_id。");
                }
                drafts.Add(new DraftModel
                {
                    title = groupVersion.Title,
                    author = groupVersion.Author,
                    digest = groupVersion.Digest,
                    content = groupVersion.ContentHtml,
                    content_source_url = groupArticle.ContentSourceUrl,
                    thumb_media_id = groupVersion.CoverMediaId,
                    show_cover_pic = "1"
                });
            }

            var record = new WeixinArticlePublishRecord(
                accountId, article.Id, version.Id, "draft", operatorName);
            await _publishRecords.SaveObjectAsync(record).ConfigureAwait(false);
            try
            {
                var remoteMediaId = WeixinDraftSyncRules.ResolveRemoteMediaId(
                    groupArticles.Select(item => item.RemoteMediaId));
                var result = await SaveOrUpdateRemoteDraftAsync(account, remoteMediaId, drafts)
                    .ConfigureAwait(false);
                if (!result.Success)
                {
                    record.MarkFailed(result.ErrorCode, result.ErrorMessage ?? "微信未返回草稿 media_id。");
                    await _publishRecords.SaveObjectAsync(record).ConfigureAwait(false);
                    throw new InvalidOperationException(record.ErrorMessage);
                }

                record.MarkSucceeded(result.Value);
                foreach (var groupArticle in groupArticles)
                {
                    var groupVersion = await _versions.GetObjectAsync(
                        z => z.WeixinArticleId == groupArticle.Id && z.VersionNo == groupArticle.CurrentVersionNo)
                        .ConfigureAwait(false);
                    if (groupVersion != null)
                    {
                        groupVersion.MarkRemoteDraft();
                        await _versions.SaveObjectAsync(groupVersion).ConfigureAwait(false);
                    }
                    groupArticle.MarkDraftSynced(result.Value);
                    await _articles.SaveObjectAsync(groupArticle).ConfigureAwait(false);
                }
                await _publishRecords.SaveObjectAsync(record).ConfigureAwait(false);
                await _audit.RecordAsync(accountId, PlatformType.MP, operatorName,
                    "article.draft.save", true, $"article:{article.Id};media:{result.Value}").ConfigureAwait(false);
                SenparcTrace.SendCustomLog("WeixinManager.Draft",
                    $"saved article {article.Id} to media {result.Value}");
                return record;
            }
            catch (Exception ex)
            {
                record.MarkFailed(ex.GetType().Name, ex.Message);
                await _publishRecords.SaveObjectAsync(record).ConfigureAwait(false);
                await _audit.RecordAsync(accountId, PlatformType.MP, operatorName,
                    "article.draft.save", false, ex.GetType().Name).ConfigureAwait(false);
                throw;
            }
        }

        public async Task<WeixinArticlePublishRecord> SubmitPublishAsync(
            int accountId, int articleId, string operatorName)
        {
            var account = await _accounts.GetObjectAsync(z => z.Id == accountId).ConfigureAwait(false);
            EnsureAccount(account);
            var article = await _articles.GetObjectAsync(z => z.Id == articleId && z.MpAccountId == accountId)
                .ConfigureAwait(false);
            if (article == null || string.IsNullOrWhiteSpace(article.RemoteMediaId))
            {
                throw new InvalidOperationException("请先将文章保存到微信草稿箱。");
            }

            var version = await _versions.GetObjectAsync(
                z => z.WeixinArticleId == article.Id && z.VersionNo == article.CurrentVersionNo)
                .ConfigureAwait(false);
            var record = new WeixinArticlePublishRecord(
                accountId, article.Id, version?.Id ?? 0, "publish", operatorName);
            await _publishRecords.SaveObjectAsync(record).ConfigureAwait(false);
            try
            {
                var result = await _gateway.SubmitDraftAsync(account, article.RemoteMediaId)
                    .ConfigureAwait(false);
                if (!result.Success)
                {
                    record.MarkFailed(result.ErrorCode, result.ErrorMessage ?? "微信发布任务提交失败。");
                    await _publishRecords.SaveObjectAsync(record).ConfigureAwait(false);
                    throw new InvalidOperationException(record.ErrorMessage);
                }

                record.MarkSubmitted(result.Value);
                article.MarkPublishSubmitted(result.Value);
                await _publishRecords.SaveObjectAsync(record).ConfigureAwait(false);
                await _articles.SaveObjectAsync(article).ConfigureAwait(false);
                await _audit.RecordAsync(accountId, PlatformType.MP, operatorName,
                    "article.publish.submit", true, $"article:{article.Id};publish:{result.Value}")
                    .ConfigureAwait(false);
                return record;
            }
            catch (Exception ex)
            {
                record.MarkFailed(ex.GetType().Name, ex.Message);
                await _publishRecords.SaveObjectAsync(record).ConfigureAwait(false);
                await _audit.RecordAsync(accountId, PlatformType.MP, operatorName,
                    "article.publish.submit", false, ex.GetType().Name).ConfigureAwait(false);
                throw;
            }
        }

        private async Task<WeixinGatewayResult> SaveOrUpdateRemoteDraftAsync(
            MpAccount account, string remoteMediaId, IReadOnlyList<DraftModel> drafts)
        {
            if (WeixinDraftSyncRules.ShouldUpdateExistingDraft(remoteMediaId))
            {
                IReadOnlyList<WeixinRemoteDraftArticle> remoteArticles;
                try
                {
                    remoteArticles = await _gateway.GetDraftAsync(account, remoteMediaId).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    SenparcTrace.SendCustomLog("WeixinManager.Draft",
                        $"read media {remoteMediaId} failed, adding a new draft: {ex.Message}");
                    remoteArticles = Array.Empty<WeixinRemoteDraftArticle>();
                }
                if (remoteArticles.Count == drafts.Count)
                {
                    WeixinGatewayResult lastResult = null;
                    for (var index = 0; index < drafts.Count; index++)
                    {
                        lastResult = await _gateway.UpdateDraftAsync(
                            account, remoteMediaId, index, drafts[index]).ConfigureAwait(false);
                        if (!lastResult.Success)
                        {
                            SenparcTrace.SendCustomLog("WeixinManager.Draft",
                                $"update media {remoteMediaId} index {index} failed: {lastResult.ErrorMessage}");
                            break;
                        }
                    }

                    if (lastResult?.Success == true)
                    {
                        return new WeixinGatewayResult(true, remoteMediaId, "0", lastResult.ErrorMessage);
                    }
                }
                else
                {
                    SenparcTrace.SendCustomLog("WeixinManager.Draft",
                        $"media {remoteMediaId} article count changed from {remoteArticles.Count} to {drafts.Count}; adding a new draft");
                }
            }

            return await _gateway.SaveDraftAsync(account, drafts.ToArray()).ConfigureAwait(false);
        }

        private static WeixinArticleListDto ToListDto(WeixinArticle item)
            => new()
            {
                Id = item.Id,
                AccountId = item.MpAccountId,
                Title = item.Title,
                Author = item.Author,
                Status = item.Status,
                CurrentVersionNo = item.CurrentVersionNo,
                RemoteMediaId = item.RemoteMediaId,
                LastUpdateTime = item.LastUpdateTime,
                LastPublishedAt = item.LastPublishedAt
            };

        private static void ValidateArticle(WeixinArticleEditDto dto)
        {
            if (dto == null || dto.AccountId <= 0)
            {
                throw new InvalidOperationException("文章参数不完整。");
            }

            if (string.IsNullOrWhiteSpace(dto.Title) || dto.Title.Trim().Length > 120)
            {
                throw new InvalidOperationException("文章标题不能为空且不能超过 120 个字符。");
            }
            if (string.IsNullOrWhiteSpace(dto.ContentHtml))
            {
                throw new InvalidOperationException("文章正文不能为空。");
            }
        }

        private static string SanitizeContentHtml(string html)
        {
            var sanitized = Regex.Replace(
                html ?? string.Empty,
                @"<\s*(script|style|iframe|object|embed|form)\b[^>]*>.*?<\s*/\s*\1\s*>",
                string.Empty,
                RegexOptions.IgnoreCase | RegexOptions.Singleline);
            sanitized = Regex.Replace(
                sanitized,
                @"\s+on[a-z]+\s*=\s*(?:""[^""]*""|'[^']*'|[^\s>]+)",
                string.Empty,
                RegexOptions.IgnoreCase);
            sanitized = Regex.Replace(
                sanitized,
                @"(?<attribute>\b(?:src|href)\s*=\s*[""'])\s*(?:javascript:|data:)[^""']*(?=[""'])",
                "${attribute}#",
                RegexOptions.IgnoreCase);
            return sanitized;
        }

        private static bool IsSupportedPermanentImage(string contentType)
        {
            var normalized = contentType?.Split(';')[0].Trim();
            return string.Equals(normalized, "image/bmp", StringComparison.OrdinalIgnoreCase)
                || string.Equals(normalized, "image/png", StringComparison.OrdinalIgnoreCase)
                || string.Equals(normalized, "image/jpeg", StringComparison.OrdinalIgnoreCase)
                || string.Equals(normalized, "image/gif", StringComparison.OrdinalIgnoreCase);
        }

        private static string GetImageExtension(string fileName, string contentType)
        {
            var normalized = contentType?.Split(';')[0].Trim().ToLowerInvariant();
            return normalized switch
            {
                "image/png" => ".png",
                "image/bmp" => ".bmp",
                "image/gif" => ".gif",
                "image/jpeg" => ".jpg",
                _ => Path.GetExtension(fileName)?.ToLowerInvariant() switch
                {
                    ".png" => ".png",
                    ".bmp" => ".bmp",
                    ".gif" => ".gif",
                    ".jpeg" => ".jpg",
                    ".jpg" => ".jpg",
                    _ => ".jpg"
                }
            };
        }

        private static void EnsureAccount(MpAccount account)
        {
            if (account == null)
            {
                throw new InvalidOperationException("公众号配置不存在。");
            }
            if (!account.Enabled)
            {
                throw new InvalidOperationException("公众号已停用。");
            }
        }

        private static async Task CopyWithLimitAsync(Stream input, string path, long limit)
        {
            var total = 0L;
            var buffer = new byte[81920];
            await using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, buffer.Length, true);
            int read;
            while ((read = await input.ReadAsync(buffer.AsMemory(0, buffer.Length)).ConfigureAwait(false)) > 0)
            {
                total += read;
                if (total > limit)
                {
                    throw new InvalidOperationException("正文图片不能超过 1 MB。");
                }
                await output.WriteAsync(buffer.AsMemory(0, read)).ConfigureAwait(false);
            }
        }

        private static void EnsurePageArguments(ref int pageIndex, ref int pageSize)
        {
            pageIndex = Math.Max(1, pageIndex);
            pageSize = Math.Clamp(pageSize, 1, 100);
        }
    }
}

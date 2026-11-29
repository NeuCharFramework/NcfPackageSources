/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NcfFileService.cs
    File description: Related implementation.

    Created by: Senparc - 20250112

    Modified by: Senparc - 20260813
    Change description: v0.6.0-preview1 Updated module behavior and related support.

    Modified by: Senparc - 20260915
    Change description: v0.7.0 Updated module behavior and related support.

    Modified by: Senparc - 20261005
    Change description: v0.7.3 0.7.3 Merge branch 'Developer-MAF-V3-Spark' of https://github.com/NeuCharFramework/NcfPackageSources into Developer-MAF-V3-Spark

    Modified by: Senparc - 20261021
    Change description: v0.8.0 Updated module behavior and related support.

    Modified by: Senparc - 20261103
    Change description: v0.8.1 add FileId reference to AIFineTuningDataset and implement FineTuningFileReferenceProvider

    Modified by: Senparc - 20261119
    Change description: v0.8.5 Localized file management and upload surfaces

    Modified by: Senparc - 20261127
    Change description: v0.8.5.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preivew.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Senparc.CO2NET.Trace;
using Senparc.Xncf.FileManager.Abstractions;
using Senparc.Ncf.Core.Cache;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Repository;
using Senparc.Ncf.Service;
using Senparc.Xncf.FileManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.FileManager.Domain.Models.DatabaseModel.Dto;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.FileManager.Domain.Services;

/// <summary>
/// Holds file metadata together with an owned readable stream.
/// </summary>
public sealed class NcfFileReadResult
{
    /// <summary>
    /// Initializes a file read result.
    /// </summary>
    /// <param name="file">The persisted file metadata.</param>
    /// <param name="stream">The readable stream owned by the caller.</param>
    public NcfFileReadResult(NcfFile file, Stream stream)
    {
        File = file;
        Stream = stream;
    }

    public NcfFile File { get; }
    public Stream Stream { get; }
}

public sealed record FileManagerReferenceScanResult(
    int PageIndex,
    int PageSize,
    int InspectedFileCount,
    bool HasMore,
    IReadOnlyList<FileManagerReferenceReport> Items);

public class NcfFileService : ServiceBase<NcfFile>
{
    public const long MaxFileSizeBytes = 50L * 1024 * 1024;
    public const long MaxTotalUploadBytes = 100L * 1024 * 1024;
    public const int MaxFilesPerUpload = 20;

    private readonly string _baseFilePath;

    /// <summary>
    /// Initializes the file service and creates the configured physical storage root.
    /// </summary>
    /// <param name="repo">Repository for file metadata.</param>
    /// <param name="serviceProvider">Provider used to resolve caches, reference providers, and guards.</param>
    public NcfFileService(IRepositoryBase<NcfFile> repo, IServiceProvider serviceProvider)
        : base(repo, serviceProvider)
    {
        _baseFilePath = Path.Combine(Senparc.CO2NET.Config.RootDirectoryPath, "App_Data", "NcfFiles");
        Directory.CreateDirectory(_baseFilePath);
    }

    /// <summary>
    /// Lists only one resource scope. This is intentional: an asset picker must
    /// never accidentally show documents that are meant for a knowledge base.
    /// </summary>
    /// <param name="page">The one-based page index.</param>
    /// <param name="pageSize">The requested page size.</param>
    /// <param name="folderId">Optional folder identifier.</param>
    /// <param name="resourceScope">The resource boundary to list.</param>
    /// <returns>A paged list of file DTOs with public URLs where applicable.</returns>
    public async Task<PagedList<NcfFileDto>> GetFilesAsync(
        int page,
        int pageSize,
        int? folderId,
        NcfFileResourceScope resourceScope = NcfFileResourceScope.KnowledgeBase)
    {
        EnsureValidScope(resourceScope);
        var result = (await GetObjectListAsync(
                page,
                pageSize,
                z => z.FolderId == folderId && z.ResourceScope == resourceScope,
                z => z.Id,
                OrderingType.Descending,
                null))
            .ToDtoPagedList<NcfFile, NcfFileDto>(this);

        foreach (var dto in result)
        {
            dto.PublicUrl = GetPublicAssetUrl(dto);
        }

        return result;
    }

    /// <summary>
    /// Scans file references for the admin report using bounded paging and provider lookups.
    /// </summary>
    /// <param name="page">One-based report page number.</param>
    /// <param name="pageSize">Requested report page size, capped at 100.</param>
    /// <param name="resourceScope">Optional resource scope filter.</param>
    /// <param name="onlyUnreferenced">When <see langword="true"/>, excludes files with references.</param>
    /// <returns>A task containing the report page, inspected count, and continuation flag.</returns>
    public async Task<FileManagerReferenceScanResult> ScanReferenceReportAsync(
        int page = 1,
        int pageSize = 50,
        NcfFileResourceScope? resourceScope = null,
        bool onlyUnreferenced = false)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var filesToSkip = (page - 1) * pageSize;
        var skipped = 0;
        var inspected = 0;
        var sourcePage = 1;
        var reports = new List<FileManagerReferenceReport>(pageSize);
        var hasMore = false;

        while (inspected < 10_000)
        {
            var files = await GetObjectListAsync(
                sourcePage,
                pageSize,
                file => resourceScope == null || file.ResourceScope == resourceScope,
                file => file.Id,
                OrderingType.Ascending,
                null);
            if (files.Count == 0)
            {
                break;
            }

            foreach (var file in files)
            {
                inspected++;
                var references = new List<FileManagerReference>();
                foreach (var provider in ServiceProvider.GetServices<IFileManagerReferenceProvider>())
                {
                    references.AddRange(await provider.GetReferencesAsync(file.Id));
                }

                if (onlyUnreferenced && references.Count > 0)
                {
                    continue;
                }

                if (skipped < filesToSkip)
                {
                    skipped++;
                    continue;
                }

                reports.Add(new FileManagerReferenceReport(
                    file.Id,
                    file.FileName,
                    file.FileSize,
                    file.ResourceScope.ToString(),
                    GetPhysicalState(file),
                    references));
                if (reports.Count == pageSize)
                {
                    hasMore = files.Count == pageSize || inspected == 10_000;
                    return new FileManagerReferenceScanResult(page, pageSize, inspected, hasMore, reports);
                }
            }

            if (files.Count < pageSize)
            {
                break;
            }

            sourcePage++;
        }

        hasMore = inspected >= 10_000;
        return new FileManagerReferenceScanResult(page, pageSize, inspected, hasMore, reports);
    }

    /// <summary>
    /// Aggregates enterprise-document (knowledge-base) usage for the admin dashboard.
    /// </summary>
    /// <param name="startDate">Optional inclusive start date for the trend.</param>
    /// <param name="endDate">Optional inclusive end date for the trend.</param>
    /// <returns>A dashboard payload containing totals, category slices, and daily trend data.</returns>
    public async Task<object> GetDashboardStatsAsync(DateTime? startDate = null, DateTime? endDate = null)
    {
        var scope = NcfFileResourceScope.KnowledgeBase;
        var files = await GetObjectListAsync(
            0,
            0,
            z => z.ResourceScope == scope,
            z => z.UploadTime,
            OrderingType.Ascending,
            null);

        var end = (endDate ?? DateTime.Today).Date;
        var start = (startDate ?? end.AddDays(-6)).Date;
        if (start > end)
        {
            (start, end) = (end, start);
        }

        // Cap trend points to avoid huge payloads for long ranges.
        var daySpan = (int)(end - start).TotalDays + 1;
        if (daySpan > 366)
        {
            start = end.AddDays(-365);
            daySpan = 366;
        }

        var trend = new List<object>(daySpan);
        for (var day = start; day <= end; day = day.AddDays(1))
        {
            var dayEnd = day.AddDays(1);
            var cum = files.Where(f => f.UploadTime < dayEnd).ToList();
            trend.Add(new
            {
                date = day.ToString("MM-dd"),
                fullDate = day.ToString("yyyy-MM-dd"),
                fileCount = cum.Count,
                totalSizeBytes = cum.Sum(f => f.FileSize)
            });
        }

        /// <summary>
        /// Classifies a stored file for aggregate statistics using its normalized
        /// extension and, when available, the persisted <see cref="FileType"/>.
        /// </summary>
        /// <param name="file">The file entity to classify.</param>
        /// <returns>A stable category label such as image, video, audio, document, or other.</returns>
        static string CategoryOf(NcfFile file)
        {
            var ext = (file.FileExtension ?? string.Empty).Trim().ToLowerInvariant();
            if (ext is ".jpg" or ".jpeg" or ".png" or ".gif" or ".webp" or ".bmp" or ".ico" or ".avif")
                return "图片";
            if (ext is ".mp4" or ".avi" or ".mov" or ".wmv" or ".mkv" or ".webm")
                return "视频";
            if (ext is ".mp3" or ".wav" or ".flac" or ".aac" or ".ogg" or ".m4a")
                return "音频";
            if (file.FileType is FileType.Text or FileType.Word or FileType.PowerPoint or FileType.Excel or FileType.Code
                || ext is ".pdf" or ".doc" or ".docx" or ".xls" or ".xlsx" or ".ppt" or ".pptx" or ".txt" or ".md" or ".json" or ".xml" or ".csv")
                return "文档";
            return "其他";
        }

        var groups = files
            .GroupBy(CategoryOf)
            .Select(g => new { name = g.Key, count = g.Count(), sizeBytes = g.Sum(x => x.FileSize) })
            .ToList();

        var colors = new Dictionary<string, string>
        {
            ["文档"] = "#95de64",
            ["图片"] = "#597ef7",
            ["视频"] = "#ffd666",
            ["音频"] = "#ff9c6e",
            ["其他"] = "#91d5ff"
        };

        var order = new[] { "文档", "图片", "视频", "音频", "其他" };
        var sizeSlices = order.Select(name =>
        {
            var g = groups.FirstOrDefault(x => x.name == name);
            var bytes = g?.sizeBytes ?? 0L;
            return new
            {
                name,
                value = Math.Round(bytes / (1024d * 1024d), 2), // MB for chart readability
                sizeBytes = bytes,
                color = colors[name]
            };
        }).Where(x => x.sizeBytes > 0 || x.name == "文档" || x.name == "其他").ToList();

        var countSlices = order.Select(name =>
        {
            var g = groups.FirstOrDefault(x => x.name == name);
            return new
            {
                name,
                value = g?.count ?? 0,
                color = colors[name]
            };
        }).Where(x => x.value > 0 || x.name == "文档" || x.name == "其他").ToList();

        var totalBytes = files.Sum(f => f.FileSize);
        var totalCount = files.Count;
        var systemName = ResolveSystemName();

        string FormatSize(long bytes)
        {
            if (bytes < 1024) return $"{bytes}B";
            if (bytes < 1024 * 1024) return $"{bytes / 1024d:F2}KB";
            if (bytes < 1024L * 1024 * 1024) return $"{bytes / (1024d * 1024d):F2}MB";
            return $"{bytes / (1024d * 1024d * 1024d):F2}GB";
        }

        return new
        {
            statsCutoff = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            systemName,
            totalCount,
            totalSizeBytes = totalBytes,
            totalSizeLabel = FormatSize(totalBytes),
            enterpriseUsed = FormatSize(totalBytes),
            orgUsages = new[]
            {
                new { name = systemName, size = FormatSize(totalBytes) },
                new { name = "企业文档根目录", size = FormatSize(0) },
                new { name = "知识库资料", size = FormatSize(totalBytes) }
            },
            sizeTotalLabel = FormatSize(totalBytes).Replace(" ", ""),
            countTotalLabel = totalCount.ToString(),
            sizeSlices,
            countSlices,
            capacityTrend = trend
        };
    }

    /// <summary>
    /// Reads the configured site name from SystemConfig (via FullSystemConfigCache).
    /// </summary>
    private string ResolveSystemName()
    {
        try
        {
            var cache = _serviceProvider.GetService<FullSystemConfigCache>();
            var systemName = cache?.Data?.SystemName;
            if (!string.IsNullOrWhiteSpace(systemName))
            {
                return systemName.Trim();
            }
        }
        catch (Exception ex)
        {
            SenparcTrace.BaseExceptionLog(ex);
        }

        return "NCF";
    }

    /// <summary>
    /// Backward-compatible overload: callers predating the resource boundary
    /// keep creating knowledge-base sources.
    /// </summary>
    public Task<NcfFile> UploadFileAsync(IFormFile file, int? folderId = null)
    {
        return UploadFileAsync(file, NcfFileResourceScope.KnowledgeBase, folderId);
    }

    /// <summary>
    /// Validates, stores, hashes, and persists one uploaded form file.
    /// </summary>
    /// <param name="file">The uploaded form file.</param>
    /// <param name="resourceScope">The resource boundary controlling allowed extensions and storage root.</param>
    /// <param name="folderId">Optional destination folder identifier.</param>
    /// <returns>A task containing the persisted file metadata.</returns>
    /// <exception cref="ArgumentException">Thrown when the upload is empty.</exception>
    /// <exception cref="InvalidOperationException">Thrown when size, scope, folder, or extension rules fail.</exception>
    public async Task<NcfFile> UploadFileAsync(
        IFormFile file,
        NcfFileResourceScope resourceScope,
        int? folderId = null)
    {
        if (file == null || file.Length <= 0)
        {
            throw new ArgumentException("上传文件不能为空。", nameof(file));
        }

        if (file.Length > MaxFileSizeBytes)
        {
            throw new InvalidOperationException($"单个文件不能超过 {MaxFileSizeBytes / 1024 / 1024} MB。");
        }

        EnsureValidScope(resourceScope);
        await ValidateFolderAsync(folderId, resourceScope);

        var originalFileName = Path.GetFileName((file.FileName ?? string.Empty).Replace('\\', '/'));
        var fileExtension = NcfFileResourcePolicy.NormalizeExtension(originalFileName);
        if (!NcfFileResourcePolicy.IsAllowedExtension(resourceScope, fileExtension))
        {
            throw new InvalidOperationException(GetUnsupportedExtensionMessage(resourceScope));
        }

        if (string.IsNullOrWhiteSpace(originalFileName))
        {
            originalFileName = $"upload{fileExtension}";
        }
        if (originalFileName.Length > 250)
        {
            originalFileName = originalFileName[..250];
        }

        var now = DateTime.Now;
        var datePath = string.Join('/', NcfFileResourcePolicy.GetStorageRoot(resourceScope), now.Year.ToString(), now.Month.ToString("00"));
        var fullPath = Path.Combine(_baseFilePath, datePath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(fullPath);

        var storageFileName = Guid.NewGuid().ToString("N");
        var physicalPath = Path.Combine(fullPath, storageFileName + fileExtension);

        try
        {
            var contentHash = await CopyAndHashAsync(file, physicalPath);
            var ncfFile = new NcfFile
            {
                FileName = originalFileName,
                StorageFileName = storageFileName,
                FilePath = datePath,
                FileSize = file.Length,
                FileExtension = fileExtension,
                FileType = GetFileType(fileExtension),
                ContentType = NcfFileResourcePolicy.GetContentType(fileExtension),
                ContentHash = contentHash,
                ResourceScope = resourceScope,
                AccessLevel = NcfFileAccessLevel.Private,
                UploadTime = now,
                FolderId = folderId
            };

            await SaveObjectAsync(ncfFile);
            return ncfFile;
        }
        catch (Exception ex)
        {
            if (File.Exists(physicalPath))
            {
                File.Delete(physicalPath);
            }
            SenparcTrace.BaseExceptionLog(ex);
            throw;
        }
    }

    /// <summary>
    /// Validates, streams, hashes, and persists file content without requiring an <see cref="IFormFile"/>.
    /// </summary>
    /// <param name="content">The readable source stream.</param>
    /// <param name="fileName">The original file name used to determine extension and display name.</param>
    /// <param name="contentType">The optional content type stored with the file.</param>
    /// <param name="length">The declared content length.</param>
    /// <param name="resourceScope">The resource boundary controlling allowed extensions and storage root.</param>
    /// <param name="folderId">Optional destination folder identifier.</param>
    /// <param name="cancellationToken">Token used to cancel copying and hashing.</param>
    /// <param name="maxFileSizeBytes">Optional per-call size limit overriding the default.</param>
    /// <returns>A task containing the persisted file metadata.</returns>
    /// <exception cref="ArgumentException">Thrown when the stream or declared length is invalid.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maxFileSizeBytes"/> is not positive.</exception>
    /// <exception cref="InvalidOperationException">Thrown when size, scope, folder, or extension rules fail.</exception>
    public async Task<NcfFile> UploadStreamAsync(
        Stream content,
        string fileName,
        string contentType,
        long length,
        NcfFileResourceScope resourceScope,
        int? folderId = null,
        CancellationToken cancellationToken = default,
        long? maxFileSizeBytes = null)
    {
        if (content == null || !content.CanRead)
        {
            throw new ArgumentException("上传内容不能为空。", nameof(content));
        }

        if (length <= 0)
        {
            throw new ArgumentException("上传文件不能为空。", nameof(length));
        }

        var effectiveMaxFileSizeBytes = maxFileSizeBytes ?? MaxFileSizeBytes;
        if (effectiveMaxFileSizeBytes < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxFileSizeBytes));
        }

        if (length > effectiveMaxFileSizeBytes)
        {
            throw new InvalidOperationException($"单个文件不能超过 {effectiveMaxFileSizeBytes / 1024 / 1024} MB。");
        }

        EnsureValidScope(resourceScope);
        await ValidateFolderAsync(folderId, resourceScope);

        var originalFileName = Path.GetFileName((fileName ?? string.Empty).Replace('\\', '/'));
        var fileExtension = NcfFileResourcePolicy.NormalizeExtension(originalFileName);
        if (!NcfFileResourcePolicy.IsAllowedExtension(resourceScope, fileExtension))
        {
            throw new InvalidOperationException(GetUnsupportedExtensionMessage(resourceScope));
        }

        if (string.IsNullOrWhiteSpace(originalFileName))
        {
            originalFileName = $"upload{fileExtension}";
        }
        if (originalFileName.Length > 250)
        {
            originalFileName = originalFileName[..250];
        }

        if (content.CanSeek)
        {
            content.Position = 0;
        }

        var now = DateTime.Now;
        var datePath = string.Join('/', NcfFileResourcePolicy.GetStorageRoot(resourceScope), now.Year.ToString(), now.Month.ToString("00"));
        var fullPath = Path.Combine(_baseFilePath, datePath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(fullPath);

        var storageFileName = Guid.NewGuid().ToString("N");
        var physicalPath = Path.Combine(fullPath, storageFileName + fileExtension);

        try
        {
            var contentHash = await CopyAndHashAsync(content, physicalPath, cancellationToken);
            var ncfFile = new NcfFile
            {
                FileName = originalFileName,
                StorageFileName = storageFileName,
                FilePath = datePath,
                FileSize = length,
                FileExtension = fileExtension,
                FileType = GetFileType(fileExtension),
                ContentType = string.IsNullOrWhiteSpace(contentType)
                    ? NcfFileResourcePolicy.GetContentType(fileExtension)
                    : contentType,
                ContentHash = contentHash,
                ResourceScope = resourceScope,
                AccessLevel = NcfFileAccessLevel.Private,
                UploadTime = now,
                FolderId = folderId
            };

            await SaveObjectAsync(ncfFile);
            return ncfFile;
        }
        catch (Exception ex)
        {
            if (File.Exists(physicalPath))
            {
                File.Delete(physicalPath);
            }
            SenparcTrace.BaseExceptionLog(ex);
            throw;
        }
    }

    /// <summary>
    /// Updates the administrator note for a persisted file.
    /// </summary>
    /// <param name="id">The file identifier.</param>
    /// <param name="note">The new note, or <see langword="null"/> to clear it.</param>
    /// <returns>A task that completes after the metadata is saved.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the file does not exist.</exception>
    /// <exception cref="ArgumentException">Thrown when the note exceeds 300 characters.</exception>
    public async Task UpdateFileNoteAsync(int id, string note)
    {
        var file = await GetObjectAsync(z => z.Id == id);
        if (file == null)
        {
            throw new InvalidOperationException($"文件不存在：{id}");
        }

        note = note?.Trim();
        if (note?.Length > 300)
        {
            throw new ArgumentException("文件备注不能超过 300 个字符。", nameof(note));
        }

        file.Description = note;
        await SaveObjectAsync(file);
    }

    /// <summary>
    /// Changes the public/private access state of a site asset.
    /// </summary>
    /// <param name="id">The file identifier.</param>
    /// <param name="publish">Whether the site asset should be publicly accessible.</param>
    /// <returns>A task that completes after the access state is saved.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the file is missing or cannot be published as a site asset.</exception>
    public async Task SetSiteAssetPublicationAsync(int id, bool publish)
    {
        var file = await GetObjectAsync(z => z.Id == id)
            ?? throw new InvalidOperationException($"文件不存在：{id}");

        if (publish)
        {
            NcfFileResourcePolicy.EnsureCanPublish(file);
        }
        else if (file.ResourceScope != NcfFileResourceScope.SiteAsset)
        {
            throw new InvalidOperationException("只有站点静态资源可以修改公开状态。");
        }

        file.AccessLevel = publish ? NcfFileAccessLevel.Public : NcfFileAccessLevel.Private;
        await SaveObjectAsync(file);
    }

    /// <summary>
    /// Deletes a file after reference-provider and deletion-guard checks, staging the physical file
    /// so failed metadata deletion can restore it.
    /// </summary>
    /// <param name="id">The file identifier.</param>
    /// <returns>A task that completes after metadata and physical content are deleted.</returns>
    /// <exception cref="InvalidOperationException">Thrown when active references or deletion guards reject deletion.</exception>
    public async Task DeleteFileAsync(int id)
    {
        var file = await GetObjectAsync(z => z.Id == id);
        if (file == null)
        {
            return;
        }

        foreach (var provider in ServiceProvider.GetServices<IFileManagerReferenceProvider>())
        {
            var references = await provider.GetReferencesAsync(file.Id);
            if (references.Count > 0)
            {
                var referenceSummary = string.Join("、", references.Take(5).Select(reference =>
                    $"{reference.ReferenceType}:{reference.ReferenceId}"));
                if (references.Count > 5)
                {
                    referenceSummary += $" 等 {references.Count} 项";
                }

                throw new InvalidOperationException(
                    $"文件“{file.FileName}”仍被引用，不能删除：{referenceSummary}。请先解除业务引用。");
            }
        }

        // Consumers own their references. Run their guards before moving the
        // physical file so a rejected deletion cannot leave a broken source.
        foreach (var guard in ServiceProvider.GetServices<INcfFileDeletionGuard>())
        {
            await guard.EnsureCanDeleteAsync(file);
        }

        var fullPath = ResolvePhysicalPath(file);
        string stagedPath = null;
        if (File.Exists(fullPath))
        {
            stagedPath = fullPath + $".deleting-{Guid.NewGuid():N}";
            File.Move(fullPath, stagedPath);
        }

        try
        {
            await DeleteObjectAsync(file);
            if (stagedPath != null && File.Exists(stagedPath))
            {
                File.Delete(stagedPath);
            }
        }
        catch
        {
            if (stagedPath != null && File.Exists(stagedPath) && !File.Exists(fullPath))
            {
                File.Move(stagedPath, fullPath);
            }
            throw;
        }
    }

    /// <summary>
    /// Reports whether a file's validated physical path exists.
    /// </summary>
    /// <param name="file">The file metadata.</param>
    /// <returns><c>Present</c>, <c>Missing</c>, or <c>InvalidMetadata</c>.</returns>
    private string GetPhysicalState(NcfFile file)
    {
        try
        {
            return File.Exists(ResolvePhysicalPath(file)) ? "Present" : "Missing";
        }
        catch (InvalidOperationException)
        {
            return "InvalidMetadata";
        }
    }

    /// <summary>
    /// Reads a file's physical bytes and display name.
    /// </summary>
    /// <param name="id">The file identifier.</param>
    /// <returns>A task containing the bytes and name, or an empty byte array when metadata/content is missing.</returns>
    public async Task<(byte[] FileBytes, string FileName)> GetFileBytes(int id)
    {
        var file = await GetObjectAsync(z => z.Id == id);
        if (file == null)
        {
            return (Array.Empty<byte>(), "文件不存在！");
        }

        var fullPath = ResolvePhysicalPath(file);
        if (!File.Exists(fullPath))
        {
            return (Array.Empty<byte>(), "文件不存在！");
        }

        var bytes = await File.ReadAllBytesAsync(fullPath);
        return (bytes, file.FileName);
    }

    /// <summary>
    /// Opens a file only after its metadata and resource boundary have been
    /// validated. The caller owns the returned stream and must let ASP.NET Core
    /// dispose it after the response completes.
    /// </summary>
    public async Task<NcfFileReadResult> OpenReadAsync(int id, bool requirePublicSiteAsset = false)
    {
        var file = await GetObjectAsync(z => z.Id == id);
        if (file == null || (requirePublicSiteAsset &&
                             (file.ResourceScope != NcfFileResourceScope.SiteAsset ||
                              file.AccessLevel != NcfFileAccessLevel.Public)))
        {
            return null;
        }

        var fullPath = ResolvePhysicalPath(file);
        if (!File.Exists(fullPath))
        {
            return null;
        }

        var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 64 * 1024, useAsync: true);
        return new NcfFileReadResult(file, stream);
    }

    /// <summary>
    /// Resolves a validated physical path for direct file serving (e.g. PhysicalFileResult),
    /// avoiding chunked Transfer-Encoding on HTTP/2 responses.
    /// </summary>
    public async Task<(NcfFile File, string FullPath)?> TryGetPhysicalPathAsync(int id, bool requirePublicSiteAsset = false)
    {
        var file = await GetObjectAsync(z => z.Id == id);
        if (file == null || (requirePublicSiteAsset &&
                             (file.ResourceScope != NcfFileResourceScope.SiteAsset ||
                              file.AccessLevel != NcfFileAccessLevel.Public)))
        {
            return null;
        }

        var fullPath = ResolvePhysicalPath(file);
        if (!File.Exists(fullPath))
        {
            return null;
        }

        return (file, fullPath);
    }

    /// <summary>
    /// Reads and extracts plain text only from knowledge-base sources.
    /// </summary>
    public async Task<NcfFileTextExtractionResult> GetExtractedTextAsync(int id)
    {
        var file = await GetObjectAsync(z => z.Id == id);
        if (file == null)
        {
            throw new FileNotFoundException($"文件记录不存在：{id}");
        }

        if (file.ResourceScope != NcfFileResourceScope.KnowledgeBase)
        {
            throw new InvalidOperationException("站点静态资源不能作为知识库来源。");
        }

        var fileInfo = await GetFileBytes(id);
        if (fileInfo.FileBytes.Length == 0)
        {
            throw new FileNotFoundException($"文件物理内容不存在：{file.FileName}");
        }

        return NcfFileTextExtractor.Extract(fileInfo.FileBytes, file.FileExtension, file.FileName);
    }

    /// <summary>
    /// Extracts preview text for admin inline preview. Unlike knowledge-base ingestion,
    /// this does not enforce the KnowledgeBase resource scope restriction.
    /// </summary>
    public async Task<NcfFileTextExtractionResult> GetPreviewTextAsync(int id)
    {
        var file = await GetObjectAsync(z => z.Id == id);
        if (file == null)
        {
            throw new FileNotFoundException($"文件记录不存在：{id}");
        }

        var fileInfo = await GetFileBytes(id);
        if (fileInfo.FileBytes.Length == 0)
        {
            throw new FileNotFoundException($"文件物理内容不存在：{file.FileName}");
        }

        return NcfFileTextExtractor.Extract(fileInfo.FileBytes, file.FileExtension, file.FileName);
    }

    /// <summary>
    /// Builds a cache-busting public URL for a published site asset.
    /// </summary>
    /// <param name="file">The file metadata to inspect.</param>
    /// <returns>The public asset URL, or <see langword="null"/> when the file is not a published site asset.</returns>
    public static string GetPublicAssetUrl(NcfFile file)
    {
        return file == null
            ? null
            : GetPublicAssetUrl(file.Id, file.ResourceScope, file.AccessLevel, file.ContentHash);
    }

    /// <summary>
    /// Builds a cache-busting public URL for a published site asset DTO.
    /// </summary>
    /// <param name="file">The file DTO to inspect.</param>
    /// <returns>The public asset URL, or <see langword="null"/> when the DTO is not a published site asset.</returns>
    public static string GetPublicAssetUrl(NcfFileDto file)
    {
        return file == null
            ? null
            : GetPublicAssetUrl(file.Id, file.ResourceScope, file.AccessLevel, file.ContentHash);
    }

    /// <summary>
    /// Builds a public asset URL only for public SiteAsset files with a usable content hash.
    /// </summary>
    /// <param name="id">The file identifier.</param>
    /// <param name="resourceScope">The resource scope.</param>
    /// <param name="accessLevel">The access level.</param>
    /// <param name="contentHash">The content hash used for cache busting.</param>
    /// <returns>The public URL, or <see langword="null"/> when the file is not publishable.</returns>
    private static string GetPublicAssetUrl(
        int id,
        NcfFileResourceScope resourceScope,
        NcfFileAccessLevel accessLevel,
        string contentHash)
    {
        if (resourceScope != NcfFileResourceScope.SiteAsset ||
            accessLevel != NcfFileAccessLevel.Public ||
            string.IsNullOrWhiteSpace(contentHash) || contentHash.Length < 16)
        {
            return null;
        }

        return $"/assets/{id}/{contentHash[..16].ToLowerInvariant()}";
    }

    /// <summary>
    /// Validates that an optional folder exists and belongs to the requested resource scope.
    /// </summary>
    /// <param name="folderId">The optional folder identifier.</param>
    /// <param name="resourceScope">The upload resource scope.</param>
    /// <exception cref="InvalidOperationException">Thrown when the folder is missing or scope-mismatched.</exception>
    private async Task ValidateFolderAsync(int? folderId, NcfFileResourceScope resourceScope)
    {
        if (!folderId.HasValue)
        {
            return;
        }

        var folderService = ServiceProvider.GetRequiredService<NcfFolderService>();
        var folder = await folderService.GetObjectAsync(z => z.Id == folderId.Value);
        if (folder == null)
        {
            throw new InvalidOperationException($"目标文件夹不存在：{folderId.Value}");
        }

        if (folder.ResourceScope != resourceScope)
        {
            throw new InvalidOperationException("目标文件夹的资源用途与当前上传用途不一致。");
        }
    }

    /// <summary>
    /// Copies an uploaded form file to disk while calculating SHA-256.
    /// </summary>
    /// <param name="file">The uploaded file.</param>
    /// <param name="physicalPath">The destination path.</param>
    /// <returns>A task containing the uppercase hexadecimal SHA-256 hash.</returns>
    private static async Task<string> CopyAndHashAsync(IFormFile file, string physicalPath)
    {
        await using var input = file.OpenReadStream();
        return await CopyAndHashAsync(input, physicalPath, CancellationToken.None);
    }

    /// <summary>
    /// Copies a stream to a new file while calculating SHA-256.
    /// </summary>
    /// <param name="input">The source stream.</param>
    /// <param name="physicalPath">The destination path.</param>
    /// <param name="cancellationToken">Token used to cancel copying.</param>
    /// <returns>A task containing the uppercase hexadecimal SHA-256 hash.</returns>
    private static async Task<string> CopyAndHashAsync(
        Stream input,
        string physicalPath,
        CancellationToken cancellationToken)
    {
        using var sha256 = SHA256.Create();
        await using var output = new FileStream(physicalPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 64 * 1024, useAsync: true);
        await using var hashStream = new CryptoStream(output, sha256, CryptoStreamMode.Write, leaveOpen: false);
        await input.CopyToAsync(hashStream, cancellationToken);
        hashStream.FlushFinalBlock();
        return Convert.ToHexString(sha256.Hash!);
    }

    /// <summary>
    /// Validates stored file metadata and resolves a physical path below the configured root.
    /// </summary>
    /// <param name="file">The persisted file metadata.</param>
    /// <returns>The validated absolute physical path.</returns>
    /// <exception cref="InvalidOperationException">Thrown when metadata is invalid or path traversal is detected.</exception>
    private string ResolvePhysicalPath(NcfFile file)
    {
        if (file == null || string.IsNullOrWhiteSpace(file.FilePath) ||
            string.IsNullOrWhiteSpace(file.StorageFileName) || string.IsNullOrWhiteSpace(file.FileExtension) ||
            !NcfFileResourcePolicy.IsValidScope(file.ResourceScope))
        {
            throw new InvalidOperationException("文件物理路径信息无效。");
        }

        var pathParts = file.FilePath.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        var expectedRoot = NcfFileResourcePolicy.GetStorageRoot(file.ResourceScope);
        var isLegacyKnowledgeBasePath = file.ResourceScope == NcfFileResourceScope.KnowledgeBase && pathParts.Length == 2;
        var isScopedPath = pathParts.Length == 3 && string.Equals(pathParts[0], expectedRoot, StringComparison.Ordinal);
        var yearIndex = isScopedPath ? 1 : 0;

        if ((!isLegacyKnowledgeBasePath && !isScopedPath) ||
            pathParts[yearIndex].Length != 4 ||
            !int.TryParse(pathParts[yearIndex], out _) ||
            !int.TryParse(pathParts[yearIndex + 1], out var month) ||
            month is < 1 or > 12 ||
            !Guid.TryParseExact(file.StorageFileName, "N", out _) ||
            !NcfFileResourcePolicy.IsAllowedStoredExtension(file.ResourceScope, file.FileExtension))
        {
            throw new InvalidOperationException("文件物理路径元数据非法。");
        }

        var basePath = Path.GetFullPath(_baseFilePath);
        var fullPath = Path.GetFullPath(Path.Combine(
            basePath,
            file.FilePath.Replace('/', Path.DirectorySeparatorChar),
            file.StorageFileName + file.FileExtension));
        var expectedPrefix = basePath.EndsWith(Path.DirectorySeparatorChar)
            ? basePath
            : basePath + Path.DirectorySeparatorChar;

        var pathComparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;
        if (!fullPath.StartsWith(expectedPrefix, pathComparison))
        {
            throw new InvalidOperationException("文件物理路径越界。");
        }

        return fullPath;
    }

    /// <summary>
    /// Validates that a resource scope is one of the supported policy values.
    /// </summary>
    /// <param name="resourceScope">The resource scope.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the scope is invalid.</exception>
    private static void EnsureValidScope(NcfFileResourceScope resourceScope)
    {
        if (!NcfFileResourcePolicy.IsValidScope(resourceScope))
        {
            throw new ArgumentOutOfRangeException(nameof(resourceScope));
        }
    }

    /// <summary>
    /// Gets the user-facing explanation for an extension rejected by a resource scope.
    /// </summary>
    /// <param name="resourceScope">The resource scope.</param>
    /// <returns>The localized safety message.</returns>
    private static string GetUnsupportedExtensionMessage(NcfFileResourceScope resourceScope)
    {
        return resourceScope switch
        {
            NcfFileResourceScope.KnowledgeBase => "知识库文件仅支持可安全提取的文本和 Office Open XML 格式。",
            NcfFileResourceScope.SiteAsset => "站点静态资源仅支持图片、音视频和字体格式；不接受 HTML、SVG、JavaScript 或压缩包。",
            NcfFileResourceScope.PrivateAttachment => "私有附件的文件格式不在安全允许列表中。",
            _ => "不支持当前文件资源用途。"
        };
    }

    /// <summary>
    /// Maps a file extension to the legacy FileType classification.
    /// </summary>
    /// <param name="extension">The normalized file extension.</param>
    /// <returns>The corresponding file type.</returns>
    private static FileType GetFileType(string extension)
    {
        return extension.ToLowerInvariant() switch
        {
            ".txt" or ".log" or ".md" or ".markdown" or ".csv" or ".tsv" or ".yaml" or ".yml" => FileType.Text,
            ".doc" or ".docx" => FileType.Word,
            ".ppt" or ".pptx" => FileType.PowerPoint,
            ".xls" or ".xlsx" => FileType.Excel,
            ".cs" or ".js" or ".html" or ".htm" or ".css" or ".xml" or ".json" or ".ts" or ".sql" => FileType.Code,
            _ => FileType.Other,
        };
    }
}

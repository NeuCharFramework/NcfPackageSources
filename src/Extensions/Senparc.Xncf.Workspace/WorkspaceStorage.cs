/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WorkspaceStorage.cs
    File description: Workspace file and command storage

    Created by: Senparc - 20261015

    Modified by: Senparc - 20261021
    Change description: v0.1.1 enforce policy-based Workspace file access and commands

    Modified by: Senparc - 20261028
    Change description: restore request tenant context in an isolated scope for multi-tenant metadata access

    Modified by: Senparc - 20261102
    Change description: add streamed upload persistence and tenant visibility checks

    Modified by: Senparc - 20261103
    Change description: v0.2.2 add streamed large-file Workspace uploads with tenant-aware ownership checks

    Modified by: Senparc - 20261109
    Change description: add Workspace usage statistics and content clearing while retaining the directory

    Modified by: Senparc - 20261111
    Change description: v0.2.7 improve Workspace Agent, file storage, and module registration compatibility

    Modified by: Senparc - 20261119
    Change description: v0.2.9 Localized workspace management and runtime surfaces

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261203
    Change description: v1.0.1-preview.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.1-preview.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261205
    Change description: v1.1.0-preview.3 Increase the default Workspace complete-file read limit to 10 MiB

    Modified by: Senparc - 20261206
    Change description: v1.1.0-preview.3 chore: update package versions and release notes across multiple projects

----------------------------------------------------------------*/

using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Senparc.Xncf.Workspace.Abstractions;
using Senparc.Ncf.Core.MultiTenant;
using Senparc.Xncf.Workspace.Domain.Services;
using System.Text;

namespace Senparc.Xncf.Workspace;

public sealed class WorkspaceStorage : IWorkspaceStorage
{
    private const string ManifestName = ".workspace.json";
    private readonly WorkspaceOptions _options;
    private readonly string _rootPath;
    private readonly ILogger<WorkspaceStorage> _logger;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly WorkspaceAgentConnectionPool _agentPool;
    private readonly WorkspaceChangeHub _changeHub;
    private readonly WorkspaceVersionStore _versionStore;
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _streamWriteLocks = new(StringComparer.Ordinal);
    private readonly IHttpContextAccessor? _httpContextAccessor;
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Initializes tenant-aware workspace storage and creates the configured physical root.
    /// </summary>
    /// <param name="options">Workspace storage and quota options.</param>
    /// <param name="environment">Host environment used to resolve relative roots.</param>
    /// <param name="logger">Logger for storage and cleanup operations.</param>
    /// <param name="scopeFactory">Factory used to restore tenant context and resolve metadata services.</param>
    /// <param name="agentPool">Pool used to execute isolated workspace operations.</param>
    /// <param name="changeHub">Hub used to publish workspace changes.</param>
    /// <param name="httpContextAccessor">Optional accessor used to capture the current tenant.</param>
    public WorkspaceStorage(
        IOptions<WorkspaceOptions> options,
        IHostEnvironment environment,
        ILogger<WorkspaceStorage> logger,
        IServiceScopeFactory scopeFactory,
        WorkspaceAgentConnectionPool agentPool,
        WorkspaceChangeHub changeHub,
        WorkspaceVersionStore versionStore,
        IHttpContextAccessor? httpContextAccessor = null)
    {
        _options = options.Value;
        _rootPath = Path.GetFullPath(Path.IsPathRooted(_options.RootPath)
            ? _options.RootPath
            : Path.Combine(environment.ContentRootPath, _options.RootPath));
        Directory.CreateDirectory(_rootPath);
        _logger = logger;
        _scopeFactory = scopeFactory;
        _agentPool = agentPool;
        _changeHub = changeHub;
        _versionStore = versionStore;
        _httpContextAccessor = httpContextAccessor;
    }

    /// <summary>
    /// Captures the current request tenant snapshot, failing closed outside an HTTP request.
    /// </summary>
    /// <returns>The captured tenant snapshot, or <see cref="RequestTenantSnapshot.Unmatched"/> outside a request.</returns>
    private RequestTenantSnapshot CaptureCurrentTenant()
    {
        var httpContext = _httpContextAccessor?.HttpContext;
        return httpContext == null
            ? RequestTenantSnapshot.Unmatched
            : RequestTenantSnapshot.Capture(httpContext.RequestServices);
    }

    /// <inheritdoc />
    public async Task<WorkspaceDescriptor> CreateAsync(
        WorkspaceCreateRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.OwnerId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(request.OwnerId));
        }

        var name = NormalizeName(request.Name);
        var id = $"ws_{Guid.NewGuid():N}";
        var path = GetWorkspaceRoot(id);
        Directory.CreateDirectory(path);
        Directory.CreateDirectory(Path.Combine(path, "input"));
        Directory.CreateDirectory(Path.Combine(path, "output"));
        Directory.CreateDirectory(Path.Combine(path, "logs"));
        Directory.CreateDirectory(Path.Combine(path, ".workspace"));

        var now = DateTime.UtcNow;
        var descriptor = new WorkspaceDescriptor(
            id,
            request.OwnerId,
            name,
            path,
            now,
            now,
            request.OwnerType,
            request.AgentTemplateId);
        await WriteManifestAsync(path, descriptor, cancellationToken).ConfigureAwait(false);
        await PersistMetadataAsync(descriptor, cancellationToken).ConfigureAwait(false);
        _logger.LogInformation("Workspace created: {WorkspaceId}, OwnerId={OwnerId}", id, request.OwnerId);
        return descriptor;
    }

    /// <inheritdoc />
    public async Task<WorkspaceDescriptor?> GetAsync(
        string workspaceId,
        CancellationToken cancellationToken = default)
    {
        var path = GetWorkspaceRoot(workspaceId);
        EnsureWorkspaceExists(path);
        var manifestPath = Path.Combine(path, ManifestName);
        if (!File.Exists(manifestPath))
        {
            return null;
        }

        await using var stream = File.OpenRead(manifestPath);
        var descriptor = await JsonSerializer.DeserializeAsync<WorkspaceDescriptor>(
            stream, _jsonOptions, cancellationToken).ConfigureAwait(false);
        if (descriptor == null)
        {
            return null;
        }

        using var scope = _scopeFactory.CreateScope();
        CaptureCurrentTenant().Restore(scope.ServiceProvider);
        var metadataStore = scope.ServiceProvider.GetRequiredService<IWorkspaceMetadataStore>();
        return await metadataStore.IsVisibleAsync(workspaceId, cancellationToken).ConfigureAwait(false)
            ? descriptor
            : null;
    }

    /// <summary>
    /// Persists a workspace descriptor through the tenant-restored metadata store.
    /// </summary>
    /// <param name="descriptor">The descriptor to insert or update.</param>
    /// <param name="cancellationToken">Token used to cancel metadata persistence.</param>
    /// <returns>A task that completes after the metadata store has saved the descriptor.</returns>
    private async Task PersistMetadataAsync(WorkspaceDescriptor descriptor, CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        CaptureCurrentTenant().Restore(scope.ServiceProvider);
        var metadataStore = scope.ServiceProvider.GetRequiredService<IWorkspaceMetadataStore>();
        await metadataStore.UpsertAsync(descriptor, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<WorkspaceDescriptor>> ListWorkspacesAsync(
        CancellationToken cancellationToken = default)
    {
        var result = new List<WorkspaceDescriptor>();
        foreach (var directory in Directory.EnumerateDirectories(_rootPath, "ws_*"))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var descriptor = await GetAsync(Path.GetFileName(directory), cancellationToken).ConfigureAwait(false);
            if (descriptor != null)
            {
                result.Add(descriptor);
            }
        }

        return result
            .OrderByDescending(item => item.LastAccessedUtc)
            .ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<WorkspaceEntry>> ListAsync(
        string workspaceId,
        string relativePath = "",
        CancellationToken cancellationToken = default)
    {
        var workspaceRoot = GetWorkspaceRoot(workspaceId);
        EnsureWorkspaceExists(workspaceRoot);
        return await _agentPool
            .InvokeAsync<WorkspaceAgentListRequest, WorkspaceEntry[]>(
                workspaceId,
                workspaceRoot,
                WorkspaceAgentOperations.List,
                new WorkspaceAgentListRequest(relativePath),
                cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Rejects direct physical-path resolution so callers must use policy-bound file operations.
    /// </summary>
    /// <param name="workspaceId">The workspace identifier to validate.</param>
    /// <param name="relativePath">The workspace-relative path that would have been resolved.</param>
    /// <param name="cancellationToken">Token used to cancel the validation.</param>
    /// <returns>This method never returns successfully.</returns>
    /// <exception cref="NotSupportedException">Always thrown because physical paths are not exposed.</exception>
    public Task<string> ResolveFilePathAsync(
        string workspaceId,
        string relativePath,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _ = GetWorkspaceRoot(workspaceId);
        throw new NotSupportedException(
            "Workspace physical paths are not exposed. Use IWorkspaceClient file operations.");
    }

    /// <inheritdoc />
    public async Task<string> ReadFileAsync(
        string workspaceId,
        string relativePath,
        int maxBytes = Abstractions.WorkspaceLimits.DefaultMaxFileReadBytes,
        CancellationToken cancellationToken = default)
    {
        var file = await ReadFileBytesAsync(
            workspaceId,
            relativePath,
            maxBytes,
            cancellationToken).ConfigureAwait(false);
        return Encoding.UTF8.GetString(file.Content);
    }

    /// <inheritdoc />
    public async Task<WorkspaceFileMetadata> GetFileInfoAsync(
        string workspaceId,
        string relativePath,
        CancellationToken cancellationToken = default)
    {
        var workspaceRoot = GetWorkspaceRoot(workspaceId);
        EnsureWorkspaceExists(workspaceRoot);
        return await _agentPool
            .InvokeAsync<WorkspaceAgentPathRequest, WorkspaceFileMetadata>(
                workspaceId,
                workspaceRoot,
                WorkspaceAgentOperations.Stat,
                new WorkspaceAgentPathRequest(relativePath),
                cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<WorkspaceFileContent> ReadFileBytesAsync(
        string workspaceId,
        string relativePath,
        int maxBytes = Abstractions.WorkspaceLimits.DefaultMaxFileReadBytes,
        CancellationToken cancellationToken = default)
    {
        var workspaceRoot = GetWorkspaceRoot(workspaceId);
        EnsureWorkspaceExists(workspaceRoot);
        return await _agentPool
            .InvokeAsync<WorkspaceAgentReadRequest, WorkspaceFileContent>(
                workspaceId,
                workspaceRoot,
                WorkspaceAgentOperations.Read,
                new WorkspaceAgentReadRequest(relativePath, maxBytes),
                cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<WorkspaceTextWindow> ReadTextWindowAsync(
        string workspaceId,
        WorkspaceTextWindowRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var workspaceRoot = GetWorkspaceRoot(workspaceId);
        EnsureWorkspaceExists(workspaceRoot);
        return await _agentPool
            .InvokeAsync<WorkspaceTextWindowRequest, WorkspaceTextWindow>(
                workspaceId,
                workspaceRoot,
                WorkspaceAgentOperations.ReadTextWindow,
                request,
                cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task WriteFileAsync(
        string workspaceId,
        string relativePath,
        string content,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        await WriteFileBytesAsync(
            workspaceId,
            new WorkspaceWriteFileRequest(relativePath, Encoding.UTF8.GetBytes(content)),
            cancellationToken).ConfigureAwait(false);
        _logger.LogInformation("Workspace file written: {WorkspaceId}, RelativePath={RelativePath}", workspaceId, relativePath);
    }

    /// <inheritdoc />
    public async Task<WorkspaceWriteFileResult> WriteFileBytesAsync(
        string workspaceId,
        WorkspaceWriteFileRequest request,
        CancellationToken cancellationToken = default)
    {
        var workspaceRoot = GetWorkspaceRoot(workspaceId);
        EnsureWorkspaceExists(workspaceRoot);
        if (request.Overwrite)
        {
            await CapturePreviousVersionAsync(workspaceId, request.RelativePath, "changed", cancellationToken)
                .ConfigureAwait(false);
        }
        var result = await _agentPool
            .InvokeAsync<WorkspaceWriteFileRequest, WorkspaceWriteFileResult>(
                workspaceId,
                workspaceRoot,
                WorkspaceAgentOperations.Write,
                request,
                cancellationToken)
            .ConfigureAwait(false);
        _changeHub.Publish(
            workspaceId,
            request.RelativePath,
            result.Created ? "created" : "changed",
            etag: result.Metadata.ETag);
        await CaptureCurrentVersionAsync(
            workspaceId,
            request.RelativePath,
            request.Content,
            result.Created ? "created" : "changed",
            cancellationToken).ConfigureAwait(false);
        _logger.LogInformation(
            "Workspace file written through Agent: {WorkspaceId}, RelativePath={RelativePath}",
            workspaceId,
            request.RelativePath);
        return result;
    }

    /// <inheritdoc />
    public async Task<WorkspaceWriteFileResult> WriteFileStreamAsync(
        string workspaceId,
        WorkspaceStreamWriteRequest request,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(content);
        if (!content.CanRead)
        {
            throw new ArgumentException("Workspace upload stream must be readable.", nameof(content));
        }

        var workspaceRoot = GetWorkspaceRoot(workspaceId);
        EnsureWorkspaceExists(workspaceRoot);
        if (request.ContentLength is < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(request.ContentLength));
        }

        if (request.ContentLength is > 0 && request.ContentLength > _options.MaxUploadFileBytes)
        {
            throw new InvalidOperationException(
                $"Workspace upload exceeds the {_options.MaxUploadFileBytes} byte upload limit.");
        }

        var writeLock = _streamWriteLocks.GetOrAdd(workspaceId, _ => new SemaphoreSlim(1, 1));
        await writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var path = ResolvePath(workspaceRoot, request.RelativePath);
            EnsureNoSymlink(workspaceRoot, path);
            var directory = Path.GetDirectoryName(path)
                ?? throw new InvalidOperationException("Workspace file has no parent directory.");
            EnsureNoSymlink(workspaceRoot, directory);

            var exists = File.Exists(path);
            if (Directory.Exists(path))
            {
                throw new IOException("Workspace upload target is a directory.");
            }

            if (!exists && !request.Create)
            {
                throw new FileNotFoundException("Workspace file does not exist.", request.RelativePath);
            }

            if (exists && !request.Overwrite)
            {
                throw new IOException("Workspace file already exists.");
            }

            if (exists && !string.IsNullOrWhiteSpace(request.ExpectedETag))
            {
                var current = await CreateFileMetadataAsync(workspaceRoot, path, cancellationToken)
                    .ConfigureAwait(false);
                if (!string.Equals(current.ETag, request.ExpectedETag, StringComparison.Ordinal))
                {
                    throw new WorkspaceConflictException(
                        "Workspace file changed after it was read. Reload the file before saving.");
                }
            }

            if (exists && request.Overwrite)
            {
                await CapturePreviousVersionAsync(
                    workspaceId,
                    request.RelativePath,
                    "changed",
                    cancellationToken).ConfigureAwait(false);
            }

            var existingLength = exists ? new FileInfo(path).Length : 0;
            var currentBytes = GetWorkspaceBytes(workspaceRoot);
            if (request.ContentLength is { } declaredLength
                && currentBytes - existingLength + declaredLength > _options.MaxWorkspaceBytes)
            {
                throw new InvalidOperationException("Workspace quota exceeded.");
            }

            Directory.CreateDirectory(directory);
            var temporaryPath = Path.Combine(
                directory,
                $".{Path.GetFileName(path)}.{Guid.NewGuid():N}.ncf-upload-tmp");
            long totalBytes = 0;
            try
            {
                await using (var target = new FileStream(
                    temporaryPath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None,
                    128 * 1024,
                    FileOptions.Asynchronous | FileOptions.SequentialScan))
                {
                    var buffer = new byte[128 * 1024];
                    int read;
                    while ((read = await content.ReadAsync(buffer.AsMemory(), cancellationToken).ConfigureAwait(false)) > 0)
                    {
                        totalBytes += read;
                        if (totalBytes > _options.MaxUploadFileBytes)
                        {
                            throw new InvalidOperationException(
                                $"Workspace upload exceeds the {_options.MaxUploadFileBytes} byte upload limit.");
                        }

                        await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
                    }

                    await target.FlushAsync(cancellationToken).ConfigureAwait(false);
                }

                if (request.ContentLength is { } expectedLength && totalBytes != expectedLength)
                {
                    throw new InvalidDataException(
                        $"Workspace upload length mismatch: expected {expectedLength}, received {totalBytes}.");
                }

                if (request.ContentLength is null
                    && currentBytes - existingLength + totalBytes > _options.MaxWorkspaceBytes)
                {
                    throw new InvalidOperationException("Workspace quota exceeded.");
                }

                File.Move(temporaryPath, path, overwrite: request.Overwrite);
                var metadata = await CreateFileMetadataAsync(workspaceRoot, path, cancellationToken)
                    .ConfigureAwait(false);
                _changeHub.Publish(
                    workspaceId,
                    request.RelativePath,
                    exists ? "changed" : "created",
                    etag: metadata.ETag);
                await CaptureCurrentVersionAsync(
                    workspaceId,
                    request.RelativePath,
                    metadata,
                    "created",
                    cancellationToken).ConfigureAwait(false);
                _logger.LogInformation(
                    "Workspace stream file written: {WorkspaceId}, RelativePath={RelativePath}, Bytes={Bytes}",
                    workspaceId,
                    request.RelativePath,
                    totalBytes);
                return new WorkspaceWriteFileResult(metadata, !exists);
            }
            finally
            {
                if (File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }
            }
        }
        finally
        {
            writeLock.Release();
        }
    }

    /// <inheritdoc />
    public async Task CreateDirectoryAsync(
        string workspaceId,
        string relativePath,
        CancellationToken cancellationToken = default)
    {
        var workspaceRoot = GetWorkspaceRoot(workspaceId);
        EnsureWorkspaceExists(workspaceRoot);
        await _agentPool
            .InvokeAsync<WorkspaceAgentPathRequest, WorkspaceAgentEmptyResult>(
                workspaceId,
                workspaceRoot,
                WorkspaceAgentOperations.CreateDirectory,
                new WorkspaceAgentPathRequest(relativePath),
                cancellationToken)
            .ConfigureAwait(false);
        _changeHub.Publish(workspaceId, relativePath, "created");
        _logger.LogInformation("Workspace directory created: {WorkspaceId}, RelativePath={RelativePath}", workspaceId, relativePath);
    }

    /// <inheritdoc />
    public async Task DeleteEntryAsync(
        string workspaceId,
        WorkspaceDeleteEntryRequest request,
        CancellationToken cancellationToken = default)
    {
        var workspaceRoot = GetWorkspaceRoot(workspaceId);
        EnsureWorkspaceExists(workspaceRoot);
        await CaptureEntryVersionsAsync(workspaceId, request.RelativePath, "deleted", cancellationToken)
            .ConfigureAwait(false);
        await _agentPool
            .InvokeAsync<WorkspaceDeleteEntryRequest, WorkspaceAgentEmptyResult>(
                workspaceId,
                workspaceRoot,
                WorkspaceAgentOperations.Delete,
                request,
                cancellationToken)
            .ConfigureAwait(false);
        _changeHub.Publish(workspaceId, request.RelativePath, "deleted");
        _logger.LogWarning(
            "Workspace entry deleted through Agent: {WorkspaceId}, RelativePath={RelativePath}",
            workspaceId,
            request.RelativePath);
    }

    /// <inheritdoc />
    public async Task MoveEntryAsync(
        string workspaceId,
        WorkspaceMoveEntryRequest request,
        CancellationToken cancellationToken = default)
    {
        var workspaceRoot = GetWorkspaceRoot(workspaceId);
        EnsureWorkspaceExists(workspaceRoot);
        await CaptureEntryVersionsAsync(workspaceId, request.SourceRelativePath, "renamed", cancellationToken)
            .ConfigureAwait(false);
        await CapturePreviousVersionAsync(workspaceId, request.TargetRelativePath, "changed", cancellationToken)
            .ConfigureAwait(false);
        await _agentPool
            .InvokeAsync<WorkspaceMoveEntryRequest, WorkspaceAgentEmptyResult>(
                workspaceId,
                workspaceRoot,
                WorkspaceAgentOperations.Move,
                request,
                cancellationToken)
            .ConfigureAwait(false);
        _changeHub.Publish(
            workspaceId,
            request.TargetRelativePath,
            "renamed",
            request.SourceRelativePath);
        await CaptureCurrentVersionAsync(
            workspaceId,
            request.TargetRelativePath,
            "renamed",
            cancellationToken).ConfigureAwait(false);
        _logger.LogInformation(
            "Workspace entry moved through Agent: {WorkspaceId}, Source={Source}, Target={Target}",
            workspaceId,
            request.SourceRelativePath,
            request.TargetRelativePath);
    }

    /// <inheritdoc />
    public async Task CopyEntryAsync(
        string workspaceId,
        WorkspaceCopyEntryRequest request,
        CancellationToken cancellationToken = default)
    {
        var workspaceRoot = GetWorkspaceRoot(workspaceId);
        EnsureWorkspaceExists(workspaceRoot);
        await CapturePreviousVersionAsync(workspaceId, request.TargetRelativePath, "changed", cancellationToken)
            .ConfigureAwait(false);
        await _agentPool
            .InvokeAsync<WorkspaceCopyEntryRequest, WorkspaceAgentEmptyResult>(
                workspaceId,
                workspaceRoot,
                WorkspaceAgentOperations.Copy,
                request,
                cancellationToken)
            .ConfigureAwait(false);
        _changeHub.Publish(workspaceId, request.TargetRelativePath, "created");
        await CaptureCurrentVersionAsync(
            workspaceId,
            request.TargetRelativePath,
            "created",
            cancellationToken).ConfigureAwait(false);
        _logger.LogInformation(
            "Workspace entry copied through Agent: {WorkspaceId}, Source={Source}, Target={Target}",
            workspaceId,
            request.SourceRelativePath,
            request.TargetRelativePath);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<WorkspaceSearchResult>> SearchAsync(
        string workspaceId,
        WorkspaceSearchRequest request,
        CancellationToken cancellationToken = default)
    {
        var workspaceRoot = GetWorkspaceRoot(workspaceId);
        EnsureWorkspaceExists(workspaceRoot);
        return await _agentPool
            .InvokeAsync<WorkspaceSearchRequest, WorkspaceSearchResult[]>(
                workspaceId,
                workspaceRoot,
                WorkspaceAgentOperations.Search,
                request,
                cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<WorkspacePatchResult> ApplyPatchAsync(
        string workspaceId,
        WorkspacePatchRequest request,
        CancellationToken cancellationToken = default)
    {
        var workspaceRoot = GetWorkspaceRoot(workspaceId);
        EnsureWorkspaceExists(workspaceRoot);
        await CapturePreviousVersionAsync(workspaceId, request.RelativePath, "changed", cancellationToken)
            .ConfigureAwait(false);
        var result = await _agentPool
            .InvokeAsync<WorkspacePatchRequest, WorkspacePatchResult>(
                workspaceId,
                workspaceRoot,
                WorkspaceAgentOperations.Patch,
                request,
                cancellationToken)
            .ConfigureAwait(false);
        if (result.Applied)
        {
            _changeHub.Publish(workspaceId, request.RelativePath, "changed");
            await CaptureCurrentVersionAsync(
                workspaceId,
                request.RelativePath,
                "changed",
                cancellationToken).ConfigureAwait(false);
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<WorkspaceCommandResult> ExecuteCommandAsync(
        string workspaceId,
        WorkspaceCommandRequest request,
        CancellationToken cancellationToken = default)
    {
        var workspaceRoot = GetWorkspaceRoot(workspaceId);
        EnsureWorkspaceExists(workspaceRoot);
        var result = await _agentPool
            .InvokeAsync<WorkspaceCommandRequest, WorkspaceCommandResult>(
                workspaceId,
                workspaceRoot,
                WorkspaceAgentOperations.ExecuteCommand,
                request,
                cancellationToken)
            .ConfigureAwait(false);
        await CaptureCommandVersionsAsync(workspaceId, result, cancellationToken).ConfigureAwait(false);
        return result;
    }

    /// <inheritdoc />
    public async Task<WorkspaceCommandResult> ExecutePythonAsync(
        string workspaceId,
        WorkspacePythonRequest request,
        CancellationToken cancellationToken = default)
    {
        var workspaceRoot = GetWorkspaceRoot(workspaceId);
        EnsureWorkspaceExists(workspaceRoot);
        var result = await _agentPool
            .InvokeAsync<WorkspacePythonRequest, WorkspaceCommandResult>(
                workspaceId,
                workspaceRoot,
                WorkspaceAgentOperations.ExecutePython,
                request,
                cancellationToken)
            .ConfigureAwait(false);
        await CaptureCommandVersionsAsync(workspaceId, result, cancellationToken).ConfigureAwait(false);
        return result;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<WorkspaceVersionInfo>> ListVersionsAsync(
        string workspaceId,
        string relativePath,
        CancellationToken cancellationToken = default)
        => _versionStore.ListAsync(workspaceId, relativePath, cancellationToken);

    /// <inheritdoc />
    public Task<WorkspaceVersionContent> ReadVersionAsync(
        string workspaceId,
        string relativePath,
        string versionId,
        CancellationToken cancellationToken = default)
        => _versionStore.ReadAsync(workspaceId, relativePath, versionId, cancellationToken);

    /// <inheritdoc />
    public async Task<WorkspaceWriteFileResult> RestoreVersionAsync(
        string workspaceId,
        string relativePath,
        string versionId,
        string expectedCurrentETag = "",
        CancellationToken cancellationToken = default)
    {
        var version = await _versionStore.ReadAsync(
            workspaceId,
            relativePath,
            versionId,
            cancellationToken).ConfigureAwait(false);
        return await WriteFileBytesAsync(
            workspaceId,
            new WorkspaceWriteFileRequest(
                relativePath,
                version.Content,
                Create: true,
                Overwrite: true,
                ExpectedETag: expectedCurrentETag ?? string.Empty),
            cancellationToken).ConfigureAwait(false);
    }

    private async Task CapturePreviousVersionAsync(
        string workspaceId,
        string relativePath,
        string changeType,
        CancellationToken cancellationToken)
    {
        try
        {
            var metadata = await GetFileInfoAsync(workspaceId, relativePath, cancellationToken)
                .ConfigureAwait(false);
            if (metadata.IsDirectory || metadata.Length > _options.MaxVersionFileBytes)
            {
                return;
            }

            var content = await ReadFileBytesAsync(
                workspaceId,
                relativePath,
                checked((int)Math.Min(int.MaxValue, _options.MaxVersionFileBytes)),
                cancellationToken).ConfigureAwait(false);
            await _versionStore.SaveAsync(
                workspaceId,
                relativePath,
                content.Content,
                changeType,
                "application/octet-stream",
                cancellationToken).ConfigureAwait(false);
        }
        catch (FileNotFoundException)
        {
        }
        catch (DirectoryNotFoundException)
        {
        }
    }

    private async Task CaptureCurrentVersionAsync(
        string workspaceId,
        string relativePath,
        byte[] content,
        string changeType,
        CancellationToken cancellationToken)
    {
        await _versionStore.SaveAsync(
            workspaceId,
            relativePath,
            content,
            changeType,
            "application/octet-stream",
            cancellationToken).ConfigureAwait(false);
    }

    private async Task CaptureCurrentVersionAsync(
        string workspaceId,
        string relativePath,
        WorkspaceFileMetadata metadata,
        string changeType,
        CancellationToken cancellationToken)
    {
        if (metadata.IsDirectory || metadata.Length > _options.MaxVersionFileBytes)
        {
            return;
        }

        var content = await ReadFileBytesAsync(
            workspaceId,
            relativePath,
            checked((int)Math.Min(int.MaxValue, _options.MaxVersionFileBytes)),
            cancellationToken).ConfigureAwait(false);
        await CaptureCurrentVersionAsync(
            workspaceId,
            relativePath,
            content.Content,
            changeType,
            cancellationToken).ConfigureAwait(false);
    }

    private async Task CaptureCurrentVersionAsync(
        string workspaceId,
        string relativePath,
        string changeType,
        CancellationToken cancellationToken)
    {
        var metadata = await GetFileInfoAsync(workspaceId, relativePath, cancellationToken)
            .ConfigureAwait(false);
        await CaptureCurrentVersionAsync(
            workspaceId,
            relativePath,
            metadata,
            changeType,
            cancellationToken).ConfigureAwait(false);
    }

    private async Task CaptureEntryVersionsAsync(
        string workspaceId,
        string relativePath,
        string changeType,
        CancellationToken cancellationToken)
    {
        var metadata = await GetFileInfoAsync(workspaceId, relativePath, cancellationToken)
            .ConfigureAwait(false);
        if (!metadata.IsDirectory)
        {
            await CapturePreviousVersionAsync(workspaceId, relativePath, changeType, cancellationToken)
                .ConfigureAwait(false);
            return;
        }

        var entries = await ListAsync(workspaceId, relativePath, cancellationToken).ConfigureAwait(false);
        foreach (var entry in entries)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (entry.IsDirectory)
            {
                await CaptureEntryVersionsAsync(workspaceId, entry.RelativePath, changeType, cancellationToken)
                    .ConfigureAwait(false);
            }
            else
            {
                await CapturePreviousVersionAsync(workspaceId, entry.RelativePath, changeType, cancellationToken)
                    .ConfigureAwait(false);
            }
        }
    }

    private async Task CaptureCommandVersionsAsync(
        string workspaceId,
        WorkspaceCommandResult result,
        CancellationToken cancellationToken)
    {
        foreach (var change in result.Changes ?? Array.Empty<WorkspaceCommandChange>())
        {
            if (!string.IsNullOrWhiteSpace(change.BeforeContentBase64))
            {
                try
                {
                    var content = Convert.FromBase64String(change.BeforeContentBase64);
                    await _versionStore.SaveAsync(
                        workspaceId,
                        change.RelativePath,
                        content,
                        change.ChangeType,
                        "application/octet-stream",
                        cancellationToken).ConfigureAwait(false);
                }
                catch (FormatException)
                {
                    _logger.LogWarning(
                        "Workspace command version content was invalid: WorkspaceId={WorkspaceId}, Path={Path}",
                        workspaceId,
                        change.RelativePath);
                }
            }

            if (!string.Equals(change.ChangeType, "deleted", StringComparison.OrdinalIgnoreCase))
            {
                await CaptureCurrentVersionAsync(
                    workspaceId,
                    change.RelativePath,
                    "changed",
                    cancellationToken).ConfigureAwait(false);
            }
        }
    }

    /// <inheritdoc />
    public async Task DeleteAsync(
        string workspaceId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = GetWorkspaceRoot(workspaceId);
        EnsureWorkspaceExists(path);
        var descriptor = await GetAsync(workspaceId, cancellationToken).ConfigureAwait(false);
        using (var referenceScope = _scopeFactory.CreateScope())
        {
            CaptureCurrentTenant().Restore(referenceScope.ServiceProvider);
            foreach (var provider in referenceScope.ServiceProvider.GetServices<IWorkspaceReferenceProvider>())
            {
                var references = await provider.GetReferencesAsync(workspaceId, cancellationToken)
                    .ConfigureAwait(false);
                if (references.Count == 0)
                {
                    continue;
                }

                var referenceSummary = string.Join(", ", references.Take(5).Select(reference =>
                    $"{reference.ReferenceType}:{reference.ReferenceId}"));
                if (references.Count > 5)
                {
                    referenceSummary += $" and {references.Count - 5} more";
                }

                throw new InvalidOperationException(
                    $"Workspace “{workspaceId}” is still referenced and cannot be deleted: {referenceSummary}. Remove the business references first.");
            }
        }

        await _agentPool.StopAsync(workspaceId).ConfigureAwait(false);

        var stagedPath = path + $".deleting-{Guid.NewGuid():N}";
        Directory.Move(path, stagedPath);
        var metadataDeleted = false;
        try
        {
            using var scope = _scopeFactory.CreateScope();
            CaptureCurrentTenant().Restore(scope.ServiceProvider);
            var metadataStore = scope.ServiceProvider.GetRequiredService<IWorkspaceMetadataStore>();
            await metadataStore.DeleteAsync(workspaceId, cancellationToken).ConfigureAwait(false);
            metadataDeleted = true;

            Directory.Delete(stagedPath, recursive: true);
            _logger.LogWarning("Workspace deleted: {WorkspaceId}", workspaceId);
        }
        catch
        {
            if (metadataDeleted && descriptor != null)
            {
                try
                {
                    await PersistMetadataAsync(descriptor, CancellationToken.None).ConfigureAwait(false);
                }
                catch (Exception restoreException)
                {
                    _logger.LogError(
                        restoreException,
                        "Failed to restore workspace metadata after deletion rollback: {WorkspaceId}",
                        workspaceId);
                }
            }

            if (Directory.Exists(stagedPath) && !Directory.Exists(path))
            {
                Directory.Move(stagedPath, path);
            }

            throw;
        }
    }

    /// <inheritdoc />
    public async Task<WorkspaceUsageStatistics> GetUsageAsync(
        string workspaceId,
        CancellationToken cancellationToken = default)
    {
        var path = GetWorkspaceRoot(workspaceId);
        EnsureWorkspaceExists(path);
        var descriptor = await GetAsync(workspaceId, cancellationToken).ConfigureAwait(false);
        if (descriptor == null)
        {
            throw new DirectoryNotFoundException("Workspace does not exist.");
        }

        return await Task.Run(
            () => WorkspaceDirectoryMaintenance.Measure(path, _options.MaxWorkspaceBytes, cancellationToken),
            cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task ClearContentAsync(
        string workspaceId,
        CancellationToken cancellationToken = default)
    {
        var path = GetWorkspaceRoot(workspaceId);
        EnsureWorkspaceExists(path);
        var descriptor = await GetAsync(workspaceId, cancellationToken).ConfigureAwait(false);
        if (descriptor == null)
        {
            throw new DirectoryNotFoundException("Workspace does not exist.");
        }

        var writeLock = _streamWriteLocks.GetOrAdd(workspaceId, _ => new SemaphoreSlim(1, 1));
        await writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await _agentPool.StopAsync(workspaceId).ConfigureAwait(false);
            await Task.Run(
                () => WorkspaceDirectoryMaintenance.ResetToInitialLayout(path, cancellationToken),
                cancellationToken).ConfigureAwait(false);
            await _agentPool.StopAsync(workspaceId).ConfigureAwait(false);

            using var scope = _scopeFactory.CreateScope();
            CaptureCurrentTenant().Restore(scope.ServiceProvider);
            var metadataStore = scope.ServiceProvider.GetRequiredService<IWorkspaceMetadataStore>();
            await metadataStore.TouchAsync(workspaceId, DateTime.UtcNow, cancellationToken).ConfigureAwait(false);
            _logger.LogWarning(
                "Workspace content cleared back to the initial layout: {WorkspaceId}, OwnerId={OwnerId}",
                workspaceId,
                descriptor.OwnerId);
        }
        finally
        {
            writeLock.Release();
        }
    }

    /// <summary>
    /// Resolves a validated workspace identifier to a child directory under the configured root.
    /// </summary>
    /// <param name="workspaceId">The workspace identifier in the <c>ws_</c> format.</param>
    /// <returns>The physical workspace directory path.</returns>
    /// <exception cref="ArgumentException">Thrown when the identifier is malformed.</exception>
    private string GetWorkspaceRoot(string workspaceId)
    {
        if (string.IsNullOrWhiteSpace(workspaceId)
            || !workspaceId.StartsWith("ws_", StringComparison.Ordinal)
            || workspaceId.Length != 35
            || workspaceId.Any(character => !(char.IsAsciiLetterOrDigit(character) || character == '_')))
        {
            throw new ArgumentException("Invalid workspace identifier.", nameof(workspaceId));
        }

        return Path.Combine(_rootPath, workspaceId);
    }

    /// <summary>
    /// Resolves a workspace-relative path while rejecting traversal, internal metadata, and root escapes.
    /// </summary>
    /// <param name="workspaceRoot">The already validated physical workspace root.</param>
    /// <param name="relativePath">The caller-supplied workspace-relative path.</param>
    /// <returns>The normalized physical path under <paramref name="workspaceRoot"/>.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the path is rooted, traverses, escapes, or targets metadata.</exception>
    private static string ResolvePath(string workspaceRoot, string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            throw new InvalidOperationException("Workspace root cannot be modified as a file entry.");
        }

        if (Path.IsPathRooted(relativePath))
        {
            throw new InvalidOperationException("Workspace paths must be relative.");
        }

        var normalized = relativePath.Replace('\\', '/').TrimStart('/');
        if (normalized.Split('/', StringSplitOptions.RemoveEmptyEntries)
            .Any(segment => segment is "." or ".."))
        {
            throw new InvalidOperationException("Workspace paths cannot contain traversal segments.");
        }

        var path = Path.GetFullPath(Path.Combine(workspaceRoot, normalized));
        var prefix = workspaceRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                     + Path.DirectorySeparatorChar;
        var comparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;
        if (!path.StartsWith(prefix, comparison))
        {
            throw new InvalidOperationException("Workspace path escapes its root.");
        }

        var relative = Path.GetRelativePath(workspaceRoot, path)
            .Replace(Path.DirectorySeparatorChar, '/');
        var firstSegment = relative.Split('/', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        if (string.Equals(firstSegment, ".workspace", StringComparison.OrdinalIgnoreCase)
            || string.Equals(firstSegment, ".workspace.json", StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("Workspace internal metadata is not externally accessible.");
        }

        return path;
    }

    /// <summary>
    /// Rejects any existing path component that is a symbolic link or reparse point.
    /// </summary>
    /// <param name="workspaceRoot">The workspace root from which traversal begins.</param>
    /// <param name="path">The path whose existing components must be checked.</param>
    /// <exception cref="InvalidOperationException">Thrown when a path component is a symbolic link.</exception>
    private static void EnsureNoSymlink(string workspaceRoot, string path)
    {
        var relative = Path.GetRelativePath(workspaceRoot, path);
        var current = workspaceRoot;
        if (relative == ".")
        {
            return;
        }

        foreach (var segment in relative.Split(
                     [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar],
                     StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, segment);
            if ((File.Exists(current) || Directory.Exists(current))
                && File.GetAttributes(current).HasFlag(FileAttributes.ReparsePoint))
            {
                throw new InvalidOperationException("Workspace paths cannot traverse symbolic links.");
            }
        }
    }

    /// <summary>
    /// Reads file metadata and computes the quoted SHA-256 ETag used for optimistic concurrency.
    /// </summary>
    /// <param name="workspaceRoot">The workspace root used to create a relative path.</param>
    /// <param name="path">The physical file path.</param>
    /// <param name="cancellationToken">Token used to cancel hashing.</param>
    /// <returns>The metadata snapshot and content ETag.</returns>
    /// <exception cref="FileNotFoundException">Thrown when <paramref name="path"/> is not a file.</exception>
    private static async Task<WorkspaceFileMetadata> CreateFileMetadataAsync(
        string workspaceRoot,
        string path,
        CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Workspace file does not exist.", path);
        }

        var info = new FileInfo(path);
        await using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite,
            128 * 1024,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        var hash = await SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(false);
        var relativePath = Path.GetRelativePath(workspaceRoot, path)
            .Replace(Path.DirectorySeparatorChar, '/');
        return new WorkspaceFileMetadata(
            relativePath,
            false,
            info.Length,
            info.CreationTimeUtc,
            info.LastWriteTimeUtc,
            $"\"{Convert.ToHexString(hash)}\"");
    }

    /// <summary>
    /// Calculates the total size of non-reparse-point files beneath a workspace root.
    /// </summary>
    /// <param name="workspaceRoot">The physical workspace directory to measure.</param>
    /// <returns>The total file size in bytes.</returns>
    private static long GetWorkspaceBytes(string workspaceRoot)
    {
        var total = 0L;
        var pending = new Stack<string>();
        pending.Push(workspaceRoot);
        while (pending.Count > 0)
        {
            var directory = pending.Pop();
            foreach (var path in Directory.EnumerateFileSystemEntries(directory))
            {
                var attributes = File.GetAttributes(path);
                if (attributes.HasFlag(FileAttributes.ReparsePoint))
                {
                    continue;
                }

                if (attributes.HasFlag(FileAttributes.Directory))
                {
                    pending.Push(path);
                }
                else
                {
                    total = checked(total + new FileInfo(path).Length);
                }
            }
        }

        return total;
    }

    /// <summary>
    /// Trims a workspace display name and applies the default and maximum length rules.
    /// </summary>
    /// <param name="name">The caller-supplied display name.</param>
    /// <returns>A non-blank name no longer than 100 characters.</returns>
    private static string NormalizeName(string name)
    {
        var normalized = string.IsNullOrWhiteSpace(name) ? "Workspace" : name.Trim();
        if (normalized.Length > 100)
        {
            normalized = normalized[..100];
        }

        return normalized;
    }

    /// <summary>
    /// Verifies that a workspace directory exists and is not a symbolic link.
    /// </summary>
    /// <param name="path">The physical workspace directory path.</param>
    /// <exception cref="DirectoryNotFoundException">Thrown when the directory does not exist.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the workspace root is a symbolic link.</exception>
    private static void EnsureWorkspaceExists(string path)
    {
        if (!Directory.Exists(path))
        {
            throw new DirectoryNotFoundException("Workspace does not exist.");
        }

        if (File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))
        {
            throw new InvalidOperationException("Workspace root cannot be a symbolic link.");
        }
    }

    /// <summary>
    /// Writes the workspace descriptor manifest using the configured JSON serializer options.
    /// </summary>
    /// <param name="path">The physical workspace directory.</param>
    /// <param name="descriptor">The descriptor to serialize.</param>
    /// <param name="cancellationToken">Token used to cancel manifest serialization.</param>
    /// <returns>A task that completes after the manifest has been written.</returns>
    private async Task WriteManifestAsync(
        string path,
        WorkspaceDescriptor descriptor,
        CancellationToken cancellationToken)
    {
        var manifestPath = Path.Combine(path, ManifestName);
        await using var stream = File.Create(manifestPath);
        await JsonSerializer.SerializeAsync(stream, descriptor, _jsonOptions, cancellationToken)
            .ConfigureAwait(false);
    }
}

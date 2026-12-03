/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: FineTuningArtifactImportService.cs
    File description: Worker artifact import boundary.

    Created by: Senparc - 20261202

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

#nullable enable
using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Senparc.Xncf.AIKernel.Domain.Models.FineTuning;
using Senparc.Xncf.AIKernel.Models;

namespace Senparc.Xncf.AIKernel.Domain.Services;

/// <summary>
/// Defines the authenticated Worker artifact download boundary.
/// </summary>
public interface IFineTuningArtifactDownloader
{
    Task<HttpResponseMessage> DownloadArtifactAsync(
        string workerAlias,
        string jobExternalId,
        string artifactExternalId,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Adapts the configured Worker client to the artifact import service.
/// </summary>
public sealed class FineTuningArtifactDownloader : IFineTuningArtifactDownloader
{
    private readonly FineTuningWorkerClient _worker;

    public FineTuningArtifactDownloader(FineTuningWorkerClient worker)
    {
        _worker = worker;
    }

    public Task<HttpResponseMessage> DownloadArtifactAsync(
        string workerAlias,
        string jobExternalId,
        string artifactExternalId,
        CancellationToken cancellationToken = default) =>
        _worker.DownloadArtifactAsync(
            workerAlias, jobExternalId, artifactExternalId, cancellationToken);
}

/// <summary>
/// Imports stable Worker artifacts into FileManager and persists their references.
/// </summary>
public sealed class FineTuningArtifactImportService
{
    /// <summary>
    /// Keeps background artifact import aligned with the validator's compressed-size bound.
    /// </summary>
    public const long MaxArtifactBytes = 512L * 1024 * 1024;

    private readonly IFineTuningArtifactDownloader _downloader;
    private readonly IFineTuningFileStore _fileStore;
    private readonly IFineTuningControlPlaneService _controlPlane;
    private readonly ILogger<FineTuningArtifactImportService> _logger;

    public FineTuningArtifactImportService(
        IFineTuningArtifactDownloader downloader,
        IFineTuningFileStore fileStore,
        IFineTuningControlPlaneService controlPlane,
        ILogger<FineTuningArtifactImportService> logger)
    {
        _downloader = downloader;
        _fileStore = fileStore;
        _controlPlane = controlPlane;
        _logger = logger;
    }

    /// <summary>
    /// Imports one artifact when it has no FileManager reference.
    /// Metadata is retained when FileManager is unavailable or import fails.
    /// </summary>
    public async Task<AIFineTuningArtifact> ImportIfMissingAsync(
        string workerAlias,
        string jobExternalId,
        FineTuningArtifact artifact,
        bool jobIsActive,
        CancellationToken cancellationToken = default)
    {
        var existing = await _controlPlane.FindArtifactAsync(
                workerAlias, jobExternalId, artifact.Id, cancellationToken)
            .ConfigureAwait(false);
        if (existing?.FileId.HasValue == true || jobIsActive)
        {
            return await UpsertMetadataAsync(
                    workerAlias, jobExternalId, artifact, existing, cancellationToken)
                .ConfigureAwait(false);
        }

        if (artifact.Bytes <= 0 || artifact.Bytes > MaxArtifactBytes)
        {
            _logger.LogWarning(
                "Skipping fine-tuning artifact {Worker}/{Job}/{Artifact}: declared size {Bytes} exceeds import bounds.",
                workerAlias,
                jobExternalId,
                artifact.Id,
                artifact.Bytes);
            return await UpsertMetadataAsync(
                    workerAlias, jobExternalId, artifact, existing, cancellationToken)
                .ConfigureAwait(false);
        }

        if (!await _fileStore.IsAvailableAsync(cancellationToken).ConfigureAwait(false))
        {
            return await UpsertMetadataAsync(
                    workerAlias, jobExternalId, artifact, existing, cancellationToken)
                .ConfigureAwait(false);
        }

        try
        {
            using var response = await _downloader.DownloadArtifactAsync(
                workerAlias, jobExternalId, artifact.Id, cancellationToken).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            if (response.Content.Headers.ContentLength is > MaxArtifactBytes)
            {
                throw new InvalidOperationException(
                    "The Worker artifact response exceeds the maximum import size.");
            }
            await using var content = await response.Content
                .ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            var imported = await _fileStore.ImportAsync(
                content,
                artifact.Name,
                response.Content.Headers.ContentType?.MediaType
                    ?? "application/octet-stream",
                response.Content.Headers.ContentLength ?? artifact.Bytes,
                $"AIKernel fine-tuning artifact {workerAlias}/{jobExternalId}/{artifact.Id}",
                cancellationToken).ConfigureAwait(false);

            return await _controlPlane.UpsertArtifactAsync(new AIFineTuningArtifact(
                    workerAlias,
                    jobExternalId,
                    artifact.Id,
                    artifact.Name,
                    artifact.Bytes,
                    imported.FileId,
                    null,
                    null),
                cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogWarning(
                exception,
                "Could not import fine-tuning artifact {Worker}/{Job}/{Artifact}; metadata will be retried.",
                workerAlias,
                jobExternalId,
                artifact.Id);
            return await UpsertMetadataAsync(
                    workerAlias, jobExternalId, artifact, existing, cancellationToken)
                .ConfigureAwait(false);
        }
    }

    private Task<AIFineTuningArtifact> UpsertMetadataAsync(
        string workerAlias,
        string jobExternalId,
        FineTuningArtifact artifact,
        AIFineTuningArtifact? existing,
        CancellationToken cancellationToken) =>
        _controlPlane.UpsertArtifactAsync(new AIFineTuningArtifact(
            workerAlias,
            jobExternalId,
            artifact.Id,
            artifact.Name,
            artifact.Bytes,
            existing?.FileId,
            existing?.StorageKey,
            existing?.ContentSha256), cancellationToken);
}

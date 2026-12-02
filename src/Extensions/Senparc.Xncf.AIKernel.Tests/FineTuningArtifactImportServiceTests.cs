using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Senparc.Xncf.AIKernel.Domain.Models.FineTuning;
using Senparc.Xncf.AIKernel.Domain.Services;
using Senparc.Xncf.AIKernel.Models;
using Senparc.Xncf.FileManager.Abstractions;

namespace Senparc.Xncf.AIKernel.Tests;

[TestClass]
public class FineTuningArtifactImportServiceTests
{
    [TestMethod]
    public async Task CompletedArtifactIsDownloadedAndBoundToFileManager()
    {
        var controlPlane = new RecordingControlPlane();
        var fileStore = new RecordingFileStore(available: true);
        var downloader = new RecordingDownloader();
        var service = new FineTuningArtifactImportService(
            downloader,
            fileStore,
            controlPlane,
            NullLogger<FineTuningArtifactImportService>.Instance);

        var result = await service.ImportIfMissingAsync(
            "cpu-lab",
            "job-1",
            new FineTuningArtifact { Id = "artifact-1", Name = "adapter.zip", Bytes = 3 },
            jobIsActive: false);

        Assert.AreEqual(1, downloader.DownloadCount);
        Assert.AreEqual(1, fileStore.ImportCount);
        Assert.AreEqual(99, result.FileId);
        Assert.AreEqual(99, controlPlane.Stored!.FileId);
    }

    [TestMethod]
    public async Task UnavailableFileManagerKeepsMetadataAndDoesNotDownload()
    {
        var controlPlane = new RecordingControlPlane();
        var fileStore = new RecordingFileStore(available: false);
        var downloader = new RecordingDownloader();
        var service = new FineTuningArtifactImportService(
            downloader,
            fileStore,
            controlPlane,
            NullLogger<FineTuningArtifactImportService>.Instance);

        var result = await service.ImportIfMissingAsync(
            "cpu-lab",
            "job-1",
            new FineTuningArtifact { Id = "artifact-1", Name = "adapter.zip", Bytes = 3 },
            jobIsActive: false);

        Assert.AreEqual(0, downloader.DownloadCount);
        Assert.AreEqual(0, fileStore.ImportCount);
        Assert.IsNull(result.FileId);
        Assert.IsNotNull(controlPlane.Stored);
    }

    [TestMethod]
    public async Task OversizedArtifactKeepsMetadataAndDoesNotDownload()
    {
        var controlPlane = new RecordingControlPlane();
        var fileStore = new RecordingFileStore(available: true);
        var downloader = new RecordingDownloader();
        var service = new FineTuningArtifactImportService(
            downloader,
            fileStore,
            controlPlane,
            NullLogger<FineTuningArtifactImportService>.Instance);

        var result = await service.ImportIfMissingAsync(
            "cpu-lab",
            "job-1",
            new FineTuningArtifact
            {
                Id = "artifact-1",
                Name = "adapter.zip",
                Bytes = FineTuningArtifactImportService.MaxArtifactBytes + 1
            },
            jobIsActive: false);

        Assert.AreEqual(0, downloader.DownloadCount);
        Assert.AreEqual(0, fileStore.ImportCount);
        Assert.IsNull(result.FileId);
    }

    private sealed class RecordingDownloader : IFineTuningArtifactDownloader
    {
        public int DownloadCount { get; private set; }

        public Task<HttpResponseMessage> DownloadArtifactAsync(
            string workerAlias,
            string jobExternalId,
            string artifactExternalId,
            CancellationToken cancellationToken = default)
        {
            DownloadCount++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(Encoding.UTF8.GetBytes("zip"))
            });
        }
    }

    private sealed class RecordingFileStore(bool available) : IFineTuningFileStore
    {
        public int ImportCount { get; private set; }

        public Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(available);

        public Task<FileManagerImportResult> ImportAsync(
            Stream content,
            string fileName,
            string contentType,
            long length,
            string description,
            CancellationToken cancellationToken = default)
        {
            ImportCount++;
            return Task.FromResult(new FileManagerImportResult(
                99, fileName, contentType, length, "FineTuning"));
        }

        public Task<FileManagerReadResult> OpenReadAsync(
            int fileId,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task DeleteAsync(int fileId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class RecordingControlPlane : IFineTuningControlPlaneService
    {
        public AIFineTuningArtifact? Stored { get; private set; }

        public Task<AIFineTuningArtifact> FindArtifactAsync(
            string workerAlias,
            string jobExternalId,
            string externalId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Stored!);

        public Task<AIFineTuningArtifact> UpsertArtifactAsync(
            AIFineTuningArtifact artifact,
            CancellationToken cancellationToken = default)
        {
            Stored = artifact;
            return Task.FromResult(artifact);
        }

        public Task<AIFineTuningDataset> UpsertDatasetAsync(
            AIFineTuningDataset dataset,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<AIFineTuningJob> UpsertJobAsync(
            AIFineTuningJob job,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<AIFineTuningEvent> UpsertEventAsync(
            AIFineTuningEvent fineTuningEvent,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<List<int>> DeleteJobAsync(
            string workerAlias,
            string jobExternalId,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<AIFineTuningMigration> UpsertMigrationAsync(
            AIFineTuningMigration migration,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}

/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: AIFineTuningAppService.cs
    File description: Related implementation.

    Created by: Senparc - 20261009

    Modified by: Senparc - 20261009
    Change description: v0.16.4 Updated module behavior and related support.

    Modified by: Senparc - 20261021
    Change description: v0.17.0 Updated module behavior and related support.

    Modified by: Senparc - 20261103
    Change description: v0.17.0 enhance job management and telemetry features

    Modified by: Senparc - 20261106
    Change description: Updated module behavior and related support.

    Modified by: Senparc - 20261106
    Change description: Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.17.4 Localized AI fine-tuning and monitoring surfaces

    Modified by: Senparc - 20261124
    Change description: v0.17.4 Integrated localization, tooling, and runtime improvements across the module.

    Modified by: Senparc - 20261127
    Change description: v0.17.4.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 fix: revert Senparc.AI version to 0.27.4 and enhance JSON action extraction

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

#nullable enable
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Threading;
using System.Linq;
using System.Text.Json;
using System.IO;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Senparc.CO2NET;
using Senparc.CO2NET.WebApi;
using Senparc.Ncf.Core.AppServices;
using Senparc.Ncf.Core.Authorization;
using Senparc.Ncf.Core.Exceptions;
using Senparc.Ncf.Core.MultiTenant;
using Senparc.Ncf.Core.WorkContext.Provider;
using Senparc.Ncf.Utility;
using Senparc.Xncf.AIKernel.Domain.Models.FineTuning;
using Senparc.Xncf.AIKernel.Domain.Services;
using Senparc.Xncf.AIKernel;
using Senparc.Xncf.AIKernel.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.AIKernel.Models;
using Senparc.Xncf.AIKernel.Models.DatabaseModel.Dto;
using Senparc.Xncf.AIKernel.OHS.Local.PL;
using Senparc.Xncf.AreaBase.Admin.Filters;
using Senparc.Xncf.FileManager.Abstractions;

namespace Senparc.Xncf.AIKernel.OHS.Local.AppService;

[ApiAuthorize(NcfAuthorizationPolicyNames.AdminOnly)]
/// <summary>
/// Administrative and function-rendered application-service boundary for fine-tuning workers,
/// datasets, jobs, validation, runtime settings, secrets, and managed worker processes.
/// </summary>
public class AIFineTuningAppService : AppServiceBase
{
    private readonly FineTuningWorkerClient _worker;
    private readonly IHttpContextAccessor _context;
    private readonly ILogger<AIFineTuningAppService> _logger;
    private readonly IFineTuningWorkerConfigurationProvider _configuration;
    private readonly AIFineTuningWorkerService _workerService;
    private readonly FineTuningWorkerOptions _workerOptions;
    private readonly IFineTuningControlPlaneService _controlPlane;
    private readonly FineTuningMigrationService _migrationService;
    private readonly IFineTuningFileStore _fileStore;
    private readonly FineTuningSecretStore _secrets;
    private readonly FineTuningRuntimeSettings _runtime;
    private readonly FineTuningWorkerSupervisor _supervisor;
    private readonly FineTuningDatasetProposalService _proposalService;
    private readonly FineTuningDatasetProposalBuilder _datasetProposalBuilder;
    private readonly IReadOnlyList<IFineTuningBehaviorEvidenceProvider> _behaviorEvidenceProviders;
    private readonly FineTuningModelProposalService _modelProposalService;
    private readonly FineTuningArtifactValidator _artifactValidator;
    private readonly FineTuningInferenceRuntimeClient _inferenceRuntimeClient;
    private readonly FineTuningInferenceRuntimeOptions _inferenceRuntimeOptions;
    private readonly FineTuningCanaryService _canaryService;
    private readonly FineTuningRuntimeRegistryService _runtimeRegistryService;
    private readonly FineTuningRuntimeReconciliationService _runtimeReconciliationService;
    private readonly FineTuningSelectionPolicy _selectionPolicy;
    private readonly IAdminWorkContextProvider _adminWorkContextProvider;
    private readonly RequestTenantInfo _requestTenantInfo;

    /// <summary>
    /// Initializes the fine-tuning application service and its worker/control-plane dependencies.
    /// </summary>
    /// <param name="serviceProvider">Dependency-injection provider used by the base service.</param>
    /// <param name="worker">Remote fine-tuning worker client.</param>
    /// <param name="configuration">Worker configuration provider.</param>
    /// <param name="workerService">Persisted worker metadata service.</param>
    /// <param name="workerOptions">Fine-tuning feature options.</param>
    /// <param name="context">Current HTTP context accessor.</param>
    /// <param name="logger">Application-service logger.</param>
    /// <param name="controlPlane">Local fine-tuning control-plane service.</param>
    /// <param name="migrationService">Legacy metadata migration service.</param>
    /// <param name="fileStore">FileManager-backed dataset store.</param>
    /// <param name="secrets">Worker secret store.</param>
    /// <param name="runtime">Runtime enablement settings.</param>
    /// <param name="supervisor">Managed worker process supervisor.</param>
    public AIFineTuningAppService(IServiceProvider serviceProvider, FineTuningWorkerClient worker,
        IFineTuningWorkerConfigurationProvider configuration, AIFineTuningWorkerService workerService,
        IOptions<FineTuningWorkerOptions> workerOptions, IHttpContextAccessor context,
        ILogger<AIFineTuningAppService> logger, IFineTuningControlPlaneService controlPlane,
        FineTuningMigrationService migrationService, IFineTuningFileStore fileStore,
        FineTuningSecretStore secrets, FineTuningRuntimeSettings runtime, FineTuningWorkerSupervisor supervisor,
        FineTuningDatasetProposalService proposalService,
        FineTuningDatasetProposalBuilder datasetProposalBuilder,
        IEnumerable<IFineTuningBehaviorEvidenceProvider> behaviorEvidenceProviders,
        FineTuningModelProposalService modelProposalService,
        FineTuningArtifactValidator artifactValidator,
        FineTuningSelectionPolicy selectionPolicy,
        FineTuningInferenceRuntimeClient inferenceRuntimeClient,
        IOptions<FineTuningInferenceRuntimeOptions> inferenceRuntimeOptions,
        FineTuningCanaryService canaryService,
        FineTuningRuntimeRegistryService runtimeRegistryService,
        FineTuningRuntimeReconciliationService runtimeReconciliationService,
        IAdminWorkContextProvider adminWorkContextProvider,
        RequestTenantInfo requestTenantInfo) : base(serviceProvider)
    {
        _worker = worker;
        _configuration = configuration;
        _workerService = workerService;
        _workerOptions = workerOptions.Value;
        _context = context;
        _logger = logger;
        _controlPlane = controlPlane;
        _migrationService = migrationService;
        _fileStore = fileStore;
        _secrets = secrets;
        _runtime = runtime;
        _supervisor = supervisor;
        _proposalService = proposalService;
        _datasetProposalBuilder = datasetProposalBuilder;
        _behaviorEvidenceProviders = behaviorEvidenceProviders?.ToArray()
            ?? Array.Empty<IFineTuningBehaviorEvidenceProvider>();
        _modelProposalService = modelProposalService;
        _artifactValidator = artifactValidator;
        _inferenceRuntimeClient = inferenceRuntimeClient;
        _inferenceRuntimeOptions = inferenceRuntimeOptions.Value;
        _canaryService = canaryService;
        _runtimeRegistryService = runtimeRegistryService;
        _runtimeReconciliationService = runtimeReconciliationService;
        _selectionPolicy = selectionPolicy;
        _adminWorkContextProvider = adminWorkContextProvider;
        _requestTenantInfo = requestTenantInfo;
    }

    /// <summary>
    /// Lists database-backed fine-tuning workers visible to the current tenant.
    /// </summary>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Get)]
    public Task<AppResponseBase<List<AIFineTuningWorkerDto>>> GetWorkersAsync() =>
        this.GetResponseAsync<List<AIFineTuningWorkerDto>>((response, logger) => _configuration.GetWorkersAsync(CancellationToken));

    /// <summary>
    /// Retrieves health information from a selected fine-tuning worker.
    /// </summary>
    /// <param name="workerAlias">The configured worker alias.</param>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Get)]
    public Task<AppResponseBase<FineTuningHealth>> HealthAsync(string workerAlias) =>
        this.GetResponseAsync<FineTuningHealth>((response, logger) => _worker.HealthAsync(workerAlias, CancellationToken));

    [FunctionRender(typeof(AIKernelResource), "Function.FineTuning.CheckWorker.Name", "Function.FineTuning.CheckWorker.Description",
        typeof(Register), "Check fine-tuning Worker", "Check the selected fine-tuning Worker health, capabilities, and queue.", AllowAiInvocation = true)]
    /// <summary>
    /// Function entry point that checks one worker's health and reports configuration failures.
    /// </summary>
    /// <param name="request">The function request containing the worker alias.</param>
    /// <exception cref="ArgumentNullException">Returned through the app-service response when <paramref name="request"/> is <see langword="null"/>.</exception>
    public Task<AppResponseBase<FineTuningHealth>> CheckFineTuningWorkerAsync(FineTuningWorkerFunctionRequest request)
    {
        if (request == null)
        {
            return this.GetResponseAsync<FineTuningHealth>((response, logger) =>
                Task.FromException<FineTuningHealth>(new ArgumentNullException(nameof(request))));
        }

        _logger.LogInformation("Check fine-tuning worker from Function. worker={Worker}", request.WorkerAlias);
        return HealthAsync(request.WorkerAlias);
    }

    /// <summary>
    /// Checks feature enablement, secret configuration, worker reachability, model availability,
    /// and FileManager readiness for a selected worker.
    /// </summary>
    /// <param name="workerAlias">The configured worker alias.</param>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Get)]
    public Task<AppResponseBase<FineTuningDiagnostics>> DiagnosticsAsync(string workerAlias) =>
        this.GetResponseAsync<FineTuningDiagnostics>(async (response, logger) =>
        {
            var diagnostics = new FineTuningDiagnostics
            {
                WorkerAlias = workerAlias,
                FineTuningEnabled = _workerOptions.Enabled,
                SecretConfigured = _secrets.TryRead(workerAlias, out _)
                    || _workerOptions.ConfiguredWorkerAliases.Contains(workerAlias, StringComparer.OrdinalIgnoreCase)
            };
            if (!diagnostics.FineTuningEnabled || !diagnostics.SecretConfigured)
            {
                diagnostics.Status = "ConfigurationRequired";
                return diagnostics;
            }

            try
            {
                var health = await _worker.HealthAsync(workerAlias, CancellationToken);
                var models = await _worker.GetModelsAsync(workerAlias, CancellationToken);
                diagnostics.WorkerReachable = true;
                diagnostics.FileManagerAvailable = await _fileStore.IsAvailableAsync(CancellationToken);
                diagnostics.ModelCount = models.Count;
                diagnostics.WorkerVersion = health.Version;
                diagnostics.Status = diagnostics.FileManagerAvailable ? "Ready" : "FileManagerRequired";
            }
            catch (Exception exception)
            {
                diagnostics.Status = "WorkerUnavailable";
                diagnostics.Error = exception.Message;
            }

            return diagnostics;
        });

    [FunctionRender(typeof(AIKernelResource), "Function.FineTuning.CheckEnvironment.Name", "Function.FineTuning.CheckEnvironment.Description",
        typeof(Register), "Check fine-tuning environment", "Check the fine-tuning switch, secret, Worker, model directory, and FileManager state.", AllowAiInvocation = true)]
    /// <summary>
    /// Function entry point that returns consolidated fine-tuning environment diagnostics.
    /// </summary>
    /// <param name="request">The function request containing the worker alias.</param>
    public Task<AppResponseBase<FineTuningDiagnostics>> CheckFineTuningEnvironmentAsync(FineTuningWorkerFunctionRequest request)
    {
        if (request == null)
        {
            return this.GetResponseAsync<FineTuningDiagnostics>((response, logger) =>
                Task.FromException<FineTuningDiagnostics>(new ArgumentNullException(nameof(request))));
        }

        _logger.LogInformation("Check fine-tuning environment from Function. worker={Worker}", request.WorkerAlias);
        return DiagnosticsAsync(request.WorkerAlias);
    }

    /// <summary>
    /// Lists models exposed by the selected worker.
    /// </summary>
    /// <param name="workerAlias">The configured worker alias.</param>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Get)]
    public Task<AppResponseBase<List<FineTuningModel>>> GetModelsAsync(string workerAlias) =>
        this.GetResponseAsync<List<FineTuningModel>>((response, logger) => _worker.GetModelsAsync(workerAlias, CancellationToken));

    /// <summary>
    /// Lists datasets exposed by the selected worker.
    /// </summary>
    /// <param name="workerAlias">The configured worker alias.</param>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Get)]
    public Task<AppResponseBase<List<FineTuningDataset>>> GetDatasetsAsync(string workerAlias) =>
        this.GetResponseAsync<List<FineTuningDataset>>((response, logger) => _worker.GetDatasetsAsync(workerAlias, CancellationToken));

    /// <summary>
    /// Migrates legacy fine-tuning metadata into the current control-plane records.
    /// </summary>
    /// <param name="workerAlias">The worker alias whose legacy metadata should be migrated.</param>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
    public Task<AppResponseBase<FineTuningMigrationResult>> MigrateLegacyMetadataAsync(string workerAlias) =>
        this.GetResponseAsync<FineTuningMigrationResult>((response, logger) =>
            _migrationService.MigrateAsync(workerAlias, CancellationToken));

    /// <summary>
    /// Retrieves a bounded page of worker datasets.
    /// </summary>
    /// <param name="workerAlias">The configured worker alias.</param>
    /// <param name="offset">The zero-based catalog offset.</param>
    /// <param name="limit">The requested page size.</param>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Get)]
    public Task<AppResponseBase<FineTuningCatalogPage<FineTuningDataset>>> GetDatasetsPageAsync(string workerAlias,
        int offset = 0, int limit = 100) =>
        this.GetResponseAsync<FineTuningCatalogPage<FineTuningDataset>>((response, logger) =>
            _worker.GetDatasetsPageAsync(workerAlias, offset, limit, CancellationToken));

    /// <summary>
    /// Retrieves one dataset by worker-local identifier.
    /// </summary>
    /// <param name="workerAlias">The configured worker alias.</param>
    /// <param name="id">The dataset identifier.</param>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Get)]
    public Task<AppResponseBase<FineTuningDataset>> GetDatasetAsync(string workerAlias, string id) =>
        this.GetResponseAsync<FineTuningDataset>((response, logger) => _worker.GetDatasetAsync(workerAlias, id, CancellationToken));

    /// <summary>
    /// Validates and uploads inline JSONL dataset content through FileManager and the worker.
    /// </summary>
    /// <param name="request">The dataset name and JSONL content.</param>
    /// <param name="workerAlias">The configured worker alias.</param>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
    // The dynamic API binds subsequent parameters from query; keep the body DTO first.
    /// <returns>A response containing the persisted and worker-uploaded dataset.</returns>
    public Task<AppResponseBase<FineTuningDataset>> UploadDatasetAsync([FromBody] FineTuningDatasetRequest request, string workerAlias) =>
        this.GetResponseAsync<FineTuningDataset>(async (response, logger) =>
        {
            var content = request?.Content ?? string.Empty;
            await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(content), writable: false);
            return await UploadDatasetAndStoreAsync(workerAlias, request?.Name, $"{request?.Name}.jsonl",
                stream, stream.Length, "application/x-ndjson");
        });

    [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
    [RequestSizeLimit(FineTuningWorkerClient.MaxDatasetBytes + 64 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = FineTuningWorkerClient.MaxDatasetBytes + 64 * 1024)]
    [FunctionRender(typeof(AIKernelResource), "Function.FineTuning.UploadDatasetFile.Name", "Function.FineTuning.UploadDatasetFile.Description",
        typeof(Register), "Upload fine-tuning dataset file", "Save and upload a JSONL fine-tuning dataset as a stream for large files.", AllowAiInvocation = true)]
    /// <summary>
    /// Streams a multipart JSONL dataset file through FileManager and the selected worker.
    /// </summary>
    /// <param name="file">The non-empty JSONL upload.</param>
    /// <param name="name">Optional dataset name override.</param>
    /// <param name="workerAlias">The configured worker alias.</param>
    /// <exception cref="ArgumentException">Returned through the response when the file is empty, too large, or not JSONL.</exception>
    public Task<AppResponseBase<FineTuningDataset>> UploadDatasetFileAsync(
        [FromForm] IFormFile file, [FromForm] string name, string workerAlias) =>
        this.GetResponseAsync<FineTuningDataset>(async (response, logger) =>
        {
            if (file == null || file.Length <= 0)
            {
                throw new ArgumentException("请选择非空的 JSONL 文件。", nameof(file));
            }

            if (file.Length > FineTuningWorkerClient.MaxDatasetBytes)
            {
                throw new ArgumentException("数据集不能超过 512 MiB。", nameof(file));
            }

            var fileName = Path.GetFileName((file.FileName ?? string.Empty).Replace('\\', '/'));
            if (!fileName.EndsWith(".jsonl", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("微调数据集必须是 .jsonl 文件。", nameof(file));
            }

            var datasetName = string.IsNullOrWhiteSpace(name)
                ? Path.GetFileNameWithoutExtension(fileName)
                : name.Trim();
            await using var stream = file.OpenReadStream();
            return await UploadDatasetAndStoreAsync(workerAlias, datasetName, fileName, stream, file.Length,
                string.IsNullOrWhiteSpace(file.ContentType) ? "application/x-ndjson" : file.ContentType);
        });

    /// <summary>
    /// Imports a dataset into FileManager and creates the corresponding Worker dataset.
    /// </summary>
    /// <param name="workerAlias">The fine-tuning Worker alias.</param>
    /// <param name="name">The dataset display name.</param>
    /// <param name="fileName">The original file name.</param>
    /// <param name="source">The readable dataset stream.</param>
    /// <param name="length">The declared byte length.</param>
    /// <param name="contentType">The content type passed to FileManager.</param>
    /// <returns>The created Worker dataset.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when dataset name or size is invalid.</exception>
    private async Task<FineTuningDataset> UploadDatasetAndStoreAsync(
        string workerAlias,
        string name,
        string fileName,
        Stream source,
        long length,
        string contentType)
    {
        if (source == null)
        {
            throw new ArgumentNullException(nameof(source));
        }

        if (string.IsNullOrWhiteSpace(name) || name.Length > 100)
        {
            throw new ArgumentException("数据集名称必须为 1 到 100 个字符。", nameof(name));
        }

        if (length <= 0 || length > FineTuningWorkerClient.MaxDatasetBytes)
        {
            throw new ArgumentOutOfRangeException(nameof(length), "数据集不能超过 512 MiB。");
        }

        if (!await _fileStore.IsAvailableAsync(CancellationToken))
        {
            throw new InvalidOperationException("上传微调数据集需要启用 FileManager。");
        }

        var imported = await _fileStore.ImportAsync(source, fileName, contentType, length,
            $"AIKernel fine-tuning dataset {workerAlias}/{name}", CancellationToken);
        try
        {
            var stored = await _fileStore.OpenReadAsync(imported.FileId, CancellationToken);
            await using (stored.Content)
            {
                var dataset = await _worker.UploadDatasetFileAsync(workerAlias, name, stored.Content,
                    stored.Length, CancellationToken);
                await _controlPlane.UpsertDatasetAsync(new AIFineTuningDataset(workerAlias, dataset.Id, dataset.Name,
                    dataset.Rows, dataset.Sha256, dataset.CreatedUtc.UtcDateTime, imported.FileId), CancellationToken);
                Audit("dataset-uploaded", $"{workerAlias}/{dataset.Id}");
                return dataset;
            }
        }
        catch (Exception exception)
        {
            try
            {
                await _fileStore.DeleteAsync(imported.FileId, CancellationToken.None);
            }
            catch (Exception cleanupException)
            {
                _logger.LogError(cleanupException, "Failed to clean up FileManager dataset {FileId} after upload failure.",
                    imported.FileId);
            }

            _logger.LogError(exception, "Fine-tuning dataset upload failed after FileManager import {FileId}.",
                imported.FileId);
            throw;
        }
    }

    [FunctionRender(typeof(AIKernelResource), "Function.FineTuning.CreateDataset.Name", "Function.FineTuning.CreateDataset.Description",
        typeof(Register), "Create fine-tuning dataset", "Save a Worker-validated JSONL fine-tuning dataset.", AllowAiInvocation = true)]
    /// <summary>
    /// Function entry point that stores and uploads JSONL dataset text.
    /// </summary>
    /// <param name="request">The worker, dataset name, and JSONL content.</param>
    public Task<AppResponseBase<FineTuningDataset>> CreateDatasetFromTextAsync(FineTuningDatasetFunctionRequest request) =>
        this.GetResponseAsync<FineTuningDataset>(async (response, logger) =>
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            if (string.IsNullOrWhiteSpace(request.WorkerAlias))
            {
                throw new InvalidOperationException("请选择微调 Worker。当前没有可自动载入的已启用 Worker。");
            }

            _logger.LogInformation(
                "Create fine-tuning dataset from Function. worker={Worker} name={Name} contentLength={Length}",
                request.WorkerAlias, request.Name, request.Content?.Length ?? 0);
            var content = request.Content ?? string.Empty;
            await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(content), writable: false);
            return await UploadDatasetAndStoreAsync(request.WorkerAlias, request.Name, $"{request.Name}.jsonl",
                stream, stream.Length, "application/x-ndjson");
        });

    /// <summary>
    /// Lists Dataset Proposals owned by the current administrator in the current tenant.
    /// </summary>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Get)]
    public Task<AppResponseBase<List<AIFineTuningDatasetProposalDto>>> GetDatasetProposalsAsync() =>
        this.GetResponseAsync<List<AIFineTuningDatasetProposalDto>>(async (response, logger) =>
        {
            var ownerId = GetCurrentOwnerId();
            var proposals = await _proposalService.GetOwnedListAsync(ownerId, CancellationToken)
                .ConfigureAwait(false);
            return proposals.Select(item => new AIFineTuningDatasetProposalDto(item)).ToList();
        });

    /// <summary>Lists current-tenant Dataset Proposals awaiting reviewer approval.</summary>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Get)]
    public Task<AppResponseBase<List<AIFineTuningDatasetProposalDto>>> GetPendingDatasetProposalsAsync() =>
        this.GetResponseAsync<List<AIFineTuningDatasetProposalDto>>(async (response, logger) =>
        {
            var proposals = await _proposalService.GetPendingApprovalListAsync(CancellationToken)
                .ConfigureAwait(false);
            return proposals.Select(item => new AIFineTuningDatasetProposalDto(item)).ToList();
        });

    /// <summary>
    /// Validates and stores generated train/evaluation JSONL as an AwaitingApproval Proposal.
    /// Tenant and owner are taken from the current request context.
    /// </summary>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
    public Task<AppResponseBase<AIFineTuningDatasetProposalDto>> CreateDatasetProposalAsync(
        [FromBody] FineTuningDatasetProposal_CreateRequest request) =>
        this.GetResponseAsync<AIFineTuningDatasetProposalDto>(async (response, logger) =>
        {
            var ownerId = GetCurrentOwnerId();
            var tenantId = _requestTenantInfo?.Id ?? 0;
            var saved = await PersistDatasetProposalAsync(request, ownerId, tenantId)
                .ConfigureAwait(false);
            Audit("dataset-proposal-created", request.ProposalKey);
            return new AIFineTuningDatasetProposalDto(saved);
        });

    /// <summary>
    /// Captures explicitly approved behavior evidence from a registered module provider
    /// and stores the resulting bounded JSONL as an AwaitingApproval Dataset Proposal.
    /// </summary>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
    public Task<AppResponseBase<AIFineTuningDatasetProposalDto>> CreateBehaviorDatasetProposalAsync(
        [FromBody] FineTuningBehaviorDatasetProposal_CreateRequest request) =>
        this.GetResponseAsync<AIFineTuningDatasetProposalDto>(async (response, logger) =>
        {
            var provider = _behaviorEvidenceProviders.SingleOrDefault(item =>
                string.Equals(item.ProviderKey, request.ProviderKey, StringComparison.OrdinalIgnoreCase));
            if (provider == null)
                throw new NcfExceptionBase("The requested behavior evidence provider is not registered.");

            var ownerId = GetCurrentOwnerId();
            var tenantId = _requestTenantInfo?.Id ?? 0;
            var snapshot = await provider.CaptureAsync(
                new FineTuningBehaviorEvidenceRequest(
                    tenantId,
                    ownerId,
                    request.WorkspaceId,
                    request.SourceRevision,
                    request.MaxExamples,
                    RequireExplicitApproval: true),
                CancellationToken).ConfigureAwait(false);
            var built = _datasetProposalBuilder.Build(
                snapshot,
                request.EvaluationRatio,
                request.MaxRows,
                request.MaxBytes);
            var createRequest = new FineTuningDatasetProposal_CreateRequest
            {
                ProposalKey = request.ProposalKey,
                WorkspaceId = request.WorkspaceId,
                SourceRevision = request.SourceRevision,
                SourceSnapshotHash = built.SourceSnapshotHash,
                SchemaVersion = "messages-v1",
                ChangeSetId = request.ChangeSetId,
                SourceManifestJson = JsonSerializer.Serialize(new
                {
                    provider = provider.ProviderKey,
                    sourceSnapshotHash = built.SourceSnapshotHash,
                    exampleCount = snapshot.Examples.Count,
                    rejectedRows = snapshot.RejectedRows
                }),
                WarningsJson = JsonSerializer.Serialize(built.Warnings.Concat(snapshot.Warnings)),
                LabelPolicy = "user-approved",
                RedactionPolicy = "default-v1",
                TrainingJsonl = built.TrainingJsonl,
                EvaluationJsonl = built.EvaluationJsonl,
                TrainingRows = built.TrainingRows,
                EvaluationRows = built.EvaluationRows,
                ExcludedRows = built.ExcludedRows + snapshot.RejectedRows
            };
            var saved = await PersistDatasetProposalAsync(createRequest, ownerId, tenantId)
                .ConfigureAwait(false);
            Audit("behavior-dataset-proposal-created", request.ProposalKey);
            return new AIFineTuningDatasetProposalDto(saved);
        });

    /// <summary>
    /// Approves one owner-scoped Dataset Proposal for later Worker upload.
    /// </summary>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
    public Task<AppResponseBase<AIFineTuningDatasetProposalDto>> ApproveDatasetProposalAsync(int id) =>
        this.GetResponseAsync<AIFineTuningDatasetProposalDto>(async (response, logger) =>
        {
            var proposal = await _proposalService.ApproveForReviewerAsync(GetCurrentOwnerId(), id, CancellationToken)
                .ConfigureAwait(false);
            Audit("dataset-proposal-approved", proposal.ProposalKey);
            return new AIFineTuningDatasetProposalDto(proposal);
        });

    /// <summary>
    /// Rejects one owner-scoped Dataset Proposal without deleting its evidence metadata.
    /// </summary>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
    public Task<AppResponseBase<AIFineTuningDatasetProposalDto>> RejectDatasetProposalAsync(int id) =>
        this.GetResponseAsync<AIFineTuningDatasetProposalDto>(async (response, logger) =>
        {
            var proposal = await _proposalService.RejectAsync(GetCurrentOwnerId(), id, CancellationToken)
                .ConfigureAwait(false);
            Audit("dataset-proposal-rejected", proposal.ProposalKey);
            return new AIFineTuningDatasetProposalDto(proposal);
        });

    /// <summary>
    /// Uploads an approved Proposal's FileManager datasets and starts one capability-checked Worker Job.
    /// </summary>
    /// <param name="proposalId">The owner-scoped Dataset Proposal identifier.</param>
    /// <param name="workerAlias">The explicitly selected Worker alias.</param>
    /// <param name="request">The base model and training parameters.</param>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
    public Task<AppResponseBase<FineTuningJob>> StartApprovedDatasetProposalJobAsync(
        int proposalId,
        string workerAlias,
        [FromBody] FineTuningJobRequest request) =>
        this.GetResponseAsync<FineTuningJob>(async (response, logger) =>
        {
            var ownerId = GetCurrentOwnerId();
            var proposal = await _proposalService.GetOwnedAsync(ownerId, proposalId, CancellationToken)
                .ConfigureAwait(false)
                ?? throw new NcfExceptionBase("The Dataset Proposal does not exist in the current owner scope.");
            if (proposal.TrainingFileId is null)
                throw new NcfExceptionBase("The Dataset Proposal has no training FileManager file.");
            if (request == null)
                throw new ArgumentNullException(nameof(request));

            var worker = await _workerService.GetEnabledAsync(workerAlias, CancellationToken)
                .ConfigureAwait(false);
            var health = await _worker.HealthAsync(worker.Alias, CancellationToken).ConfigureAwait(false);
            var models = await _worker.GetModelsAsync(worker.Alias, CancellationToken).ConfigureAwait(false);
            var trainingFile = await _fileStore.OpenReadAsync(proposal.TrainingFileId.Value, CancellationToken)
                .ConfigureAwait(false);
            await using (trainingFile.Content)
            {
                var evaluationBytes = 0L;
                if (proposal.EvaluationFileId.HasValue)
                {
                    var evaluationFile = await _fileStore.OpenReadAsync(
                        proposal.EvaluationFileId.Value, CancellationToken).ConfigureAwait(false);
                    await using (evaluationFile.Content)
                    {
                        evaluationBytes = evaluationFile.Length;
                    }
                }

                var selection = _selectionPolicy.Resolve(
                    new FineTuningSelectionRequest(
                        worker.Alias,
                        request.ModelId,
                        request.Backend ?? "",
                        request.Method ?? "",
                        proposal.TrainingRows + proposal.EvaluationRows,
                        trainingFile.Length + evaluationBytes,
                        AllowedWorkerAliases: new[] { worker.Alias }),
                    new[]
                    {
                        new FineTuningWorkerSelectionCandidate(
                            worker.Alias,
                            worker.Enabled,
                            true,
                            health,
                            models)
                    });
                workerAlias = selection.WorkerAlias;
                request.ModelId = selection.ModelId;
            }

            await _proposalService.BeginTrainingSubmissionAsync(ownerId, proposalId, CancellationToken)
                .ConfigureAwait(false);
            try
            {
                var trainingDataset = await UploadProposalFileAsync(
                    workerAlias, proposal.TrainingFileId.Value, $"proposal-{proposal.Id}-train",
                    CancellationToken).ConfigureAwait(false);
                FineTuningDataset? evaluationDataset = null;
                if (proposal.EvaluationFileId.HasValue)
                {
                    evaluationDataset = await UploadProposalFileAsync(
                        workerAlias, proposal.EvaluationFileId.Value, $"proposal-{proposal.Id}-eval",
                        CancellationToken).ConfigureAwait(false);
                }

                request.DatasetId = trainingDataset.Id;
                request.EvalDatasetId = evaluationDataset?.Id;
                var job = await _worker.CreateJobAsync(workerAlias, request, CancellationToken)
                    .ConfigureAwait(false);
                await MirrorJobAsync(workerAlias, job).ConfigureAwait(false);
                await _proposalService.UpdateTrainingSubmissionAsync(ownerId, proposalId, item =>
                    item.BindTrainingJob(
                        workerAlias,
                        request.ModelId,
                        trainingDataset.Id,
                        evaluationDataset?.Id ?? "",
                        job.Id), CancellationToken).ConfigureAwait(false);
                Audit("dataset-proposal-job-created", $"{proposal.ProposalKey}/{job.Id}");
                return job;
            }
            catch (Exception exception)
            {
                await _proposalService.UpdateTrainingSubmissionAsync(ownerId, proposalId,
                    item => item.MarkTrainingFailed(exception.Message), CancellationToken)
                    .ConfigureAwait(false);
                throw;
            }
        });

    /// <summary>
    /// Converts one approved, FileManager-backed artifact into a Model Proposal.
    /// </summary>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
    public Task<AppResponseBase<AIFineTuningModelProposalDto>> CreateFineTuningModelProposalAsync(
        [FromBody] FineTuningModelProposal_CreateRequest request) =>
        this.GetResponseAsync<AIFineTuningModelProposalDto>(async (response, logger) =>
        {
            var ownerId = GetCurrentOwnerId();
            var dataset = await _proposalService.GetOwnedAsync(
                    ownerId, request.DatasetProposalId, CancellationToken)
                .ConfigureAwait(false)
                ?? throw new NcfExceptionBase(
                    "The Dataset Proposal does not exist in the current owner scope.");

            if (!string.Equals(dataset.ApprovalState, "Approved", StringComparison.Ordinal)
                || !string.Equals(dataset.WorkerAlias, request.WorkerAlias, StringComparison.Ordinal)
                || !string.Equals(dataset.JobExternalId, request.JobExternalId, StringComparison.Ordinal)
                || !string.Equals(dataset.ChangeSetId, request.ChangeSetId, StringComparison.Ordinal))
            {
                throw new NcfExceptionBase(
                    "The Dataset Proposal is not approved or its Worker, Job, or ChangeSet binding does not match.");
            }

            var artifact = await _controlPlane.FindArtifactAsync(
                    request.WorkerAlias, request.JobExternalId, request.ArtifactExternalId, CancellationToken)
                .ConfigureAwait(false)
                ?? throw new NcfExceptionBase("The requested fine-tuning artifact was not found.");
            if (!artifact.FileId.HasValue)
            {
                throw new NcfExceptionBase(
                    "The artifact is not backed by a FileManager file. Synchronize or import it before proposing a model.");
            }

            var stored = await _fileStore.OpenReadAsync(artifact.FileId.Value, CancellationToken)
                .ConfigureAwait(false);
            FineTuningArtifactValidationResult validation;
            await using (stored.Content)
            {
                validation = _artifactValidator.Validate(
                    stored.Content,
                    new FineTuningArtifactValidationRequest(
                        string.IsNullOrWhiteSpace(request.ExpectedBaseModelId)
                            ? null
                            : request.ExpectedBaseModelId));
            }

            if (!validation.IsPublishable
                || string.IsNullOrWhiteSpace(validation.BaseModelId)
                || string.IsNullOrWhiteSpace(validation.BaseModelFingerprint)
                || string.IsNullOrWhiteSpace(validation.RuntimeKind))
            {
                throw new NcfExceptionBase(
                    "The artifact is not publishable: " +
                    string.Join(" ", validation.Errors.DefaultIfEmpty(
                        "Required artifact provenance is missing.")));
            }

            ValidateJsonObject(request.CapabilityProfileJson, nameof(request.CapabilityProfileJson));
            ValidateJsonObject(request.EvaluationSummaryJson, nameof(request.EvaluationSummaryJson));

            var proposal = new AIFineTuningModelProposal(
                request.ProposalKey,
                _requestTenantInfo?.Id ?? 0,
                ownerId,
                dataset.Id,
                request.ChangeSetId,
                request.WorkerAlias,
                request.JobExternalId,
                request.ArtifactExternalId,
                artifact.FileId,
                validation.BaseModelId,
                validation.BaseModelFingerprint,
                validation.ContentSha256,
                request.ModelAlias,
                request.ModelId,
                endpoint: string.Empty,
                aiPlatform: "FastAPI",
                configModelType: "Chat",
                request.CapabilityProfileJson,
                validation.ManifestJson,
                request.EvaluationSummaryJson);

            var saved = await _modelProposalService.CreateAsync(proposal, CancellationToken)
                .ConfigureAwait(false);
            Audit("fine-tuning-model-proposal-created", saved.ProposalKey);
            return new AIFineTuningModelProposalDto(saved);
        });

    /// <summary>
    /// Lists Model Proposals owned by the current administrator.
    /// </summary>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Get)]
    public Task<AppResponseBase<List<AIFineTuningModelProposalDto>>> GetFineTuningModelProposalsAsync() =>
        this.GetResponseAsync<List<AIFineTuningModelProposalDto>>(async (response, logger) =>
        {
            var proposals = await _modelProposalService.GetOwnedListAsync(
                GetCurrentOwnerId(), CancellationToken).ConfigureAwait(false);
            return proposals.Select(item => new AIFineTuningModelProposalDto(item)).ToList();
        });

    /// <summary>Lists current-tenant Model Proposals awaiting reviewer approval.</summary>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Get)]
    public Task<AppResponseBase<List<AIFineTuningModelProposalDto>>> GetPendingFineTuningModelProposalsAsync() =>
        this.GetResponseAsync<List<AIFineTuningModelProposalDto>>(async (response, logger) =>
        {
            var proposals = await _modelProposalService.GetPendingApprovalListAsync(CancellationToken)
                .ConfigureAwait(false);
            return proposals.Select(item => new AIFineTuningModelProposalDto(item)).ToList();
        });

    /// <summary>
    /// Approves one Model Proposal as an independent current-tenant reviewer.
    /// </summary>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
    public Task<AppResponseBase<AIFineTuningModelProposalDto>> ApproveFineTuningModelProposalAsync(int id) =>
        this.GetResponseAsync<AIFineTuningModelProposalDto>(async (response, logger) =>
        {
            var proposal = await _modelProposalService.ApproveForReviewerAsync(
                    GetCurrentOwnerId(),
                    id,
                    CancellationToken)
                .ConfigureAwait(false);
            Audit("fine-tuning-model-proposal-approved", proposal.ProposalKey);
            return new AIFineTuningModelProposalDto(proposal);
        });

    /// <summary>
    /// Creates a hidden AIModel draft from an approved Model Proposal.
    /// </summary>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
    public Task<AppResponseBase<AIFineTuningModelProposalDto>> CreateFineTuningModelDraftAsync(int id) =>
        this.GetResponseAsync<AIFineTuningModelProposalDto>(async (response, logger) =>
        {
            var proposal = await _modelProposalService.CreateAIModelDraftAsync(
                GetCurrentOwnerId(), id, CancellationToken).ConfigureAwait(false);
            Audit("fine-tuning-model-draft-created", proposal.ProposalKey);
            return new AIFineTuningModelProposalDto(proposal);
        });

    /// <summary>
    /// Rolls back a published Model Proposal by hiding its AIModel.
    /// </summary>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
    public Task<AppResponseBase<AIFineTuningModelProposalDto>> RollbackFineTuningModelAsync(int id) =>
        this.GetResponseAsync<AIFineTuningModelProposalDto>(async (response, logger) =>
        {
            var proposal = await _modelProposalService.RollbackAsync(
                GetCurrentOwnerId(), id, CancellationToken).ConfigureAwait(false);
            await _runtimeRegistryService.MarkRolledBackAsync(
                _requestTenantInfo?.Id ?? 0,
                GetCurrentOwnerId(), id, "manual-rollback", CancellationToken)
                .ConfigureAwait(false);
            Audit("fine-tuning-model-rolled-back", proposal.ProposalKey);
            return new AIFineTuningModelProposalDto(proposal);
        });

    /// <summary>
    /// Detects owner-scoped Runtime/Proposal/AIModel inconsistencies without changing model visibility.
    /// </summary>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
    public Task<AppResponseBase<FineTuningRuntimeReconciliationResult>>
        ReconcileFineTuningRuntimeDeploymentsAsync(int maxItems = 100) =>
        this.GetResponseAsync<FineTuningRuntimeReconciliationResult>(
            (response, logger) => _runtimeReconciliationService.ReconcileAsync(
                _requestTenantInfo?.Id ?? 0,
                GetCurrentOwnerId(), maxItems, CancellationToken));

    /// <summary>
    /// Probes an allowlisted inference Runtime, executes a bounded Canary, and publishes one approved Model Proposal.
    /// </summary>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
    public Task<AppResponseBase<AIFineTuningModelProposalDto>> PublishFineTuningModelProposalAsync(
        int id,
        string runtimeAlias) =>
        this.GetResponseAsync<AIFineTuningModelProposalDto>(async (response, logger) =>
        {
            if (!_inferenceRuntimeOptions.Enabled)
                throw new NcfExceptionBase("Inference Runtime publication is disabled by infrastructure policy.");
            if (string.IsNullOrWhiteSpace(runtimeAlias)
                || !_inferenceRuntimeOptions.Profiles.TryGetValue(runtimeAlias, out var profile)
                || !profile.Enabled)
            {
                throw new NcfExceptionBase("The selected inference Runtime is not configured.");
            }

            if (!TryValidateInferenceEndpoint(profile.Endpoint, _inferenceRuntimeOptions.AllowedHosts))
                throw new NcfExceptionBase("The selected inference Runtime endpoint is not allowlisted.");
            if (!profile.AllowsTenant(_requestTenantInfo?.Id ?? -1))
                throw new NcfExceptionBase("The selected inference Runtime is not allowed for the current tenant.");
            if (!_secrets.TryRead(profile.SecretAlias, out var secret))
                throw new NcfExceptionBase("The selected inference Runtime secret is not configured.");

            var ownerId = GetCurrentOwnerId();
            var proposal = await _modelProposalService.GetOwnedAsync(ownerId, id, CancellationToken)
                .ConfigureAwait(false)
                ?? throw new NcfExceptionBase("The Model Proposal does not exist in the current owner scope.");
            var runtime = await _inferenceRuntimeClient.ProbeAsync(
                profile.Endpoint, secret, proposal.ModelId, proposal.BaseModelFingerprint, CancellationToken)
                .ConfigureAwait(false);
            var deployment = await _runtimeRegistryService.RecordProbeAsync(
                _requestTenantInfo?.Id ?? 0,
                ownerId,
                id,
                runtimeAlias,
                runtime,
                CancellationToken).ConfigureAwait(false);
            var leaseToken = Guid.NewGuid().ToString("N");
            if (await _runtimeRegistryService.TryAcquireLeaseAsync(
                    _requestTenantInfo?.Id ?? 0,
                    ownerId, deployment.Id, leaseToken, TimeSpan.FromMinutes(10), CancellationToken)
                .ConfigureAwait(false) == null)
            {
                throw new NcfExceptionBase("Another Runtime publish operation is already in progress.");
            }
            var canary = await _canaryService.StartAsync(
                _requestTenantInfo?.Id ?? 0, ownerId, id, runtime, CancellationToken)
                .ConfigureAwait(false);
            var canaryRecorded = false;
            try
            {
                var canaryResult = await _inferenceRuntimeClient.CanaryAsync(
                    profile.Endpoint,
                    secret,
                    proposal.ModelId,
                    _inferenceRuntimeOptions.CanaryRequestCount,
                    _inferenceRuntimeOptions.CanaryMaxFailures,
                    _inferenceRuntimeOptions.CanaryMaxResponseMilliseconds,
                    CancellationToken).ConfigureAwait(false);
                await _canaryService.CompleteAsync(
                    ownerId,
                    canary.Id,
                    canaryResult.Passed,
                    canaryResult.RequestCount,
                    canaryResult.SuccessCount,
                    canaryResult.FailureCount,
                    canaryResult.MaxResponseMilliseconds,
                    canaryResult.ErrorCode,
                    CancellationToken)
                    .ConfigureAwait(false);
                await _runtimeRegistryService.RecordCanaryAsync(
                    _requestTenantInfo?.Id ?? 0,
                    ownerId,
                    deployment.Id,
                    leaseToken,
                    canaryResult.Passed,
                    canaryResult.ErrorCode,
                    CancellationToken).ConfigureAwait(false);
                canaryRecorded = true;
                if (!canaryResult.Passed)
                    throw new NcfExceptionBase("The inference Runtime Canary window failed.");
            }
            catch (Exception exception)
            {
                if (!canaryRecorded)
                {
                    await _canaryService.CompleteAsync(
                        ownerId, canary.Id, false, 0, 0, 0, 0,
                        "canary-execution-error", CancellationToken)
                        .ConfigureAwait(false);
                    await _runtimeRegistryService.RecordCanaryAsync(
                        _requestTenantInfo?.Id ?? 0,
                        ownerId, deployment.Id, leaseToken, false, "canary-execution-error",
                        CancellationToken).ConfigureAwait(false);
                }
                throw;
            }

            var published = await _modelProposalService.PublishAsync(
                ownerId,
                id,
                runtime,
                runtimeAlias,
                _inferenceRuntimeOptions.RequireCanary,
                CancellationToken)
                .ConfigureAwait(false);
            await _runtimeRegistryService.MarkPublishedAsync(
                _requestTenantInfo?.Id ?? 0,
                ownerId, id, leaseToken, CancellationToken).ConfigureAwait(false);
            Audit("fine-tuning-model-published", published.ProposalKey);
            return new AIFineTuningModelProposalDto(published);
        });

    /// <summary>
    /// Lists jobs exposed by the selected worker.
    /// </summary>
    /// <param name="workerAlias">The configured worker alias.</param>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Get)]
    public Task<AppResponseBase<List<FineTuningJob>>> GetJobsAsync(string workerAlias) =>
        this.GetResponseAsync<List<FineTuningJob>>((response, logger) => _worker.GetJobsAsync(workerAlias, CancellationToken));

    /// <summary>
    /// Retrieves a bounded page of jobs from the selected worker.
    /// </summary>
    /// <param name="workerAlias">The configured worker alias.</param>
    /// <param name="offset">The zero-based catalog offset.</param>
    /// <param name="limit">The requested page size.</param>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Get)]
    public Task<AppResponseBase<FineTuningCatalogPage<FineTuningJob>>> GetJobsPageAsync(string workerAlias,
        int offset = 0, int limit = 100) =>
        this.GetResponseAsync<FineTuningCatalogPage<FineTuningJob>>((response, logger) =>
            _worker.GetJobsPageAsync(workerAlias, offset, limit, CancellationToken));

    /// <summary>
    /// Validates, creates, mirrors, and returns a fine-tuning job.
    /// </summary>
    /// <param name="request">The model, dataset, backend, and training parameters.</param>
    /// <param name="workerAlias">The configured worker alias.</param>
    /// <exception cref="NcfExceptionBase">Returned through the response when validation or worker creation fails.</exception>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
    public Task<AppResponseBase<FineTuningJob>> CreateJobAsync([FromBody] FineTuningJobRequest request, string workerAlias) =>
        this.GetResponseAsync<FineTuningJob>(async (response, logger) =>
        {
            var job = await _worker.CreateJobAsync(workerAlias, request, CancellationToken);
            await MirrorJobAsync(workerAlias, job);
            Audit("job-created", $"{workerAlias}/{job.Id}");
            return job;
        });

    [FunctionRender(
        typeof(AIKernelResource),
        "Frontend.AIKernel.CreateFineTuningTask",
        "Frontend.AIKernel.CreateAFineTuningTaskWithAnApprovedLocalModelDatasetAnd",
        typeof(Register),
        "Create fine-tuning task",
        "Create a fine-tuning task with an approved local model, dataset, and training parameters.",
        AllowAiInvocation = true)]
    /// <summary>
    /// Function entry point that creates a fine-tuning job from approved model/dataset selections.
    /// </summary>
    /// <param name="request">The function-level fine-tuning request.</param>
    public Task<AppResponseBase<FineTuningJob>> StartFineTuningJobAsync(FineTuningStartJobFunctionRequest request) =>
        this.GetResponseAsync<FineTuningJob>(async (response, logger) =>
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            var workerAlias = request.ResolveWorkerAlias();
            var jobRequest = request.ToJobRequest();
            _logger.LogInformation(
                "Start fine-tuning from Function. worker={Worker} name={Name} model={Model} dataset={Dataset} eval={Eval} backend={Backend} method={Method} epochs={Epochs} maxSteps={MaxSteps} learningRate={LearningRate} batchSize={BatchSize} maxDurationMinutes={MaxDuration}",
                workerAlias,
                jobRequest.Name,
                jobRequest.ModelId,
                jobRequest.DatasetId,
                jobRequest.EvalDatasetId,
                jobRequest.Backend,
                jobRequest.Method,
                jobRequest.Epochs,
                jobRequest.MaxSteps,
                jobRequest.LearningRate,
                jobRequest.BatchSize,
                jobRequest.MaxDurationMinutes);
            var job = await _worker.CreateJobAsync(workerAlias!, jobRequest, CancellationToken);
            await MirrorJobAsync(workerAlias!, job);
            Audit("job-created", $"{workerAlias}/{job.Id}");
            return job;
        });

    /// <summary>
    /// Retrieves and mirrors one fine-tuning job.
    /// </summary>
    /// <param name="workerAlias">The configured worker alias.</param>
    /// <param name="id">The job identifier.</param>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Get)]
    public Task<AppResponseBase<FineTuningJob>> GetJobAsync(string workerAlias, string id) =>
        this.GetResponseAsync<FineTuningJob>(async (response, logger) =>
        {
            var job = await _worker.GetJobAsync(workerAlias, id, CancellationToken);
            await MirrorJobAsync(workerAlias, job);
            return job;
        });

    /// <summary>
    /// Retrieves a bounded event page and mirrors returned events to the local control plane.
    /// </summary>
    /// <param name="workerAlias">The configured worker alias.</param>
    /// <param name="id">The job identifier.</param>
    /// <param name="after">The event sequence cursor.</param>
    /// <param name="limit">The requested event count, bounded by the worker contract.</param>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Get)]
    public Task<AppResponseBase<FineTuningEventPage>> GetEventsAsync(string workerAlias, string id, long after = 0, int limit = 200) =>
        this.GetResponseAsync<FineTuningEventPage>(async (response, logger) =>
        {
            var page = await _worker.GetEventsAsync(workerAlias, id, after, limit, CancellationToken);
            foreach (var item in page.Events)
            {
                await _controlPlane.UpsertEventAsync(new AIFineTuningEvent(workerAlias, id, item.Sequence,
                    item.TimestampUtc.UtcDateTime, item.Kind, item.Message ?? string.Empty,
                    JsonSerializer.Serialize(item.Metrics)), CancellationToken);
            }

            return page;
        });

    /// <summary>
    /// Retrieves the latest validation status for a fine-tuning job.
    /// </summary>
    /// <param name="workerAlias">The configured worker alias.</param>
    /// <param name="id">The job identifier.</param>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Get)]
    public Task<AppResponseBase<FineTuningValidation>> GetValidationAsync(string workerAlias, string id) =>
        this.GetResponseAsync<FineTuningValidation>((response, logger) => _worker.GetValidationAsync(workerAlias, id, CancellationToken));

    /// <summary>
    /// Starts bounded validation for a successful fine-tuning job.
    /// </summary>
    /// <param name="request">Validation prompt and execution options.</param>
    /// <param name="workerAlias">The configured worker alias.</param>
    /// <param name="id">The job identifier.</param>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
    [FunctionRender(typeof(AIKernelResource), "Function.FineTuning.ValidateAdapter.Name", "Function.FineTuning.ValidateAdapter.Description",
        typeof(Register), "Validate fine-tuning adapter", "Run a bounded offline test prompt for a successful fine-tuning job on the selected backend.", AllowAiInvocation = true)]
    /// <returns>A response containing the validation result.</returns>
    public Task<AppResponseBase<FineTuningValidation>> StartValidationAsync(
        [FromBody] FineTuningValidationRequest request, string workerAlias, string id) =>
        this.GetResponseAsync<FineTuningValidation>(async (response, logger) =>
        {
            var validation = await _worker.StartValidationAsync(workerAlias, id, request, CancellationToken);
            Audit("job-validation-started", $"{workerAlias}/{id}");
            return validation;
        });

    /// <summary>
    /// Requests cancellation of a fine-tuning job and mirrors the resulting state.
    /// </summary>
    /// <param name="request">The request containing the job identifier.</param>
    /// <param name="workerAlias">The configured worker alias.</param>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
    public Task<AppResponseBase<FineTuningJob>> CancelJobAsync([FromBody] FineTuningCancelRequest request, string workerAlias) =>
        this.GetResponseAsync<FineTuningJob>(async (response, logger) =>
        {
            var job = await _worker.CancelJobAsync(workerAlias, request.Id, CancellationToken);
            await MirrorJobAsync(workerAlias, job);
            Audit("job-cancel-requested", $"{workerAlias}/{job.Id}");
            return job;
        });

    /// <summary>
    /// Requests pausing of a fine-tuning job and mirrors the resulting state.
    /// </summary>
    /// <param name="request">The request containing the job identifier.</param>
    /// <param name="workerAlias">The configured worker alias.</param>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
    public Task<AppResponseBase<FineTuningJob>> PauseJobAsync([FromBody] FineTuningCancelRequest request, string workerAlias) =>
        this.GetResponseAsync<FineTuningJob>(async (response, logger) =>
        {
            var job = await _worker.PauseJobAsync(workerAlias, request.Id, CancellationToken);
            await MirrorJobAsync(workerAlias, job);
            Audit("job-pause-requested", $"{workerAlias}/{job.Id}");
            return job;
        });

    /// <summary>
    /// Requests resumption of a paused fine-tuning job and mirrors the resulting state.
    /// </summary>
    /// <param name="request">The request containing the job identifier.</param>
    /// <param name="workerAlias">The configured worker alias.</param>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
    public Task<AppResponseBase<FineTuningJob>> ResumeJobAsync([FromBody] FineTuningCancelRequest request, string workerAlias) =>
        this.GetResponseAsync<FineTuningJob>(async (response, logger) =>
        {
            var job = await _worker.ResumeJobAsync(workerAlias, request.Id, CancellationToken);
            await MirrorJobAsync(workerAlias, job);
            Audit("job-resume-requested", $"{workerAlias}/{job.Id}");
            return job;
        });

    /// <summary>
    /// Updates runtime parameters for an existing fine-tuning job.
    /// </summary>
    /// <param name="request">The runtime parameters to apply.</param>
    /// <param name="workerAlias">The configured worker alias.</param>
    /// <param name="id">The job identifier.</param>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
    public Task<AppResponseBase<FineTuningJob>> UpdateRuntimeAsync(
        [FromBody] FineTuningRuntimeRequest request, string workerAlias, string id) =>
        this.GetResponseAsync<FineTuningJob>(async (response, logger) =>
        {
            var job = await _worker.UpdateRuntimeAsync(workerAlias, id, request, CancellationToken);
            await MirrorJobAsync(workerAlias, job);
            Audit("job-runtime-updated", $"{workerAlias}/{job.Id}");
            return job;
        });

    /// <summary>
    /// Deletes a fine-tuning job and removes mirrored local metadata/files.
    /// </summary>
    /// <param name="request">The request containing the job identifier.</param>
    /// <param name="workerAlias">The configured worker alias.</param>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
    public Task<AppResponseBase<FineTuningDeleteResult>> DeleteJobAsync(
        [FromBody] FineTuningCancelRequest request, string workerAlias) =>
        this.GetResponseAsync<FineTuningDeleteResult>(async (response, logger) =>
        {
            var deleted = await _worker.DeleteJobAsync(workerAlias, request.Id, CancellationToken);
            var fileIds = await _controlPlane.DeleteJobAsync(workerAlias, request.Id, CancellationToken);
            foreach (var fileId in fileIds)
            {
                await _fileStore.DeleteAsync(fileId, CancellationToken);
            }

            Audit("job-deleted", $"{workerAlias}/{deleted.Id}");
            return deleted;
        });

    /// <summary>
    /// Returns current local fine-tuning runtime settings and enablement state.
    /// </summary>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Get)]
    public Task<AppResponseBase<FineTuningRuntimeStatus>> GetFineTuningRuntimeAsync() =>
        this.GetResponseAsync<FineTuningRuntimeStatus>((response, logger) => Task.FromResult(_runtime.GetStatus()));

    /// <summary>
    /// Updates local fine-tuning enablement after applying runtime settings.
    /// </summary>
    /// <param name="request">The enablement request.</param>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
    public Task<AppResponseBase<FineTuningRuntimeStatus>> SetFineTuningEnabledAsync([FromBody] FineTuningEnabledRequest request) =>
        this.GetResponseAsync<FineTuningRuntimeStatus>((response, logger) =>
        {
            var status = _runtime.SetEnabled(request?.Enabled == true);
            Audit(status.Enabled ? "fine-tuning-enabled" : "fine-tuning-disabled", status.SettingsPath);
            return Task.FromResult(status);
        });

    /// <summary>
    /// Generates or rotates the local secret used by a fine-tuning worker.
    /// </summary>
    /// <param name="workerAlias">The worker alias whose secret should be generated.</param>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
    public Task<AppResponseBase<FineTuningSecretStatus>> GenerateWorkerSecretAsync(string workerAlias) =>
        this.GetResponseAsync<FineTuningSecretStatus>(async (response, logger) =>
        {
            var worker = await _workerService.GetRequiredAsync(workerAlias, CancellationToken);
            var generated = _secrets.Generate(worker.Alias);
            _logger.LogInformation("Fine-tuning worker secret {Action} for {Alias} at {Path}.",
                generated.Created ? "created" : "already present", worker.Alias, generated.Path);
            Audit(generated.Created ? "worker-secret-created" : "worker-secret-present", worker.Alias);
            return new FineTuningSecretStatus
            {
                Alias = worker.Alias,
                Configured = true,
                Path = generated.Path,
                Created = generated.Created
            };
        });

    private int GetCurrentOwnerId()
    {
        var ownerId = _adminWorkContextProvider.GetAdminWorkContext()?.AdminUserId ?? 0;
        if (ownerId <= 0)
        {
            throw new NcfExceptionBase("The current administrator identity is invalid.");
        }

        return ownerId;
    }

    /// <summary>
    /// Validates, imports, and persists one Dataset Proposal without exposing its raw JSONL.
    /// </summary>
    private async Task<AIFineTuningDatasetProposal> PersistDatasetProposalAsync(
        FineTuningDatasetProposal_CreateRequest request,
        int ownerId,
        int tenantId)
    {
        var validated = ValidateProposalJsonl(request);
        if (!await _fileStore.IsAvailableAsync(CancellationToken).ConfigureAwait(false))
        {
            throw new InvalidOperationException("Creating a Dataset Proposal requires FileManager.");
        }

        int? trainingFileId = null;
        int? evaluationFileId = null;
        try
        {
            var trainingBytes = Encoding.UTF8.GetBytes(request.TrainingJsonl);
            var trainingFile = await _fileStore.ImportAsync(
                new MemoryStream(trainingBytes, writable: false),
                $"dataset-proposal-{Guid.NewGuid():N}.train.jsonl",
                "application/x-ndjson",
                trainingBytes.LongLength,
                $"AIKernel Dataset Proposal {request.ProposalKey} training data",
                CancellationToken).ConfigureAwait(false);
            trainingFileId = trainingFile.FileId;

            if (!string.IsNullOrWhiteSpace(request.EvaluationJsonl))
            {
                var evaluationBytes = Encoding.UTF8.GetBytes(request.EvaluationJsonl);
                var evaluationFile = await _fileStore.ImportAsync(
                    new MemoryStream(evaluationBytes, writable: false),
                    $"dataset-proposal-{Guid.NewGuid():N}.eval.jsonl",
                    "application/x-ndjson",
                    evaluationBytes.LongLength,
                    $"AIKernel Dataset Proposal {request.ProposalKey} evaluation data",
                    CancellationToken).ConfigureAwait(false);
                evaluationFileId = evaluationFile.FileId;
            }

            var proposal = new AIFineTuningDatasetProposal(
                request.ProposalKey,
                tenantId,
                ownerId,
                request.WorkspaceId,
                request.SourceRevision,
                request.SourceSnapshotHash,
                request.SchemaVersion,
                "AwaitingApproval",
                request.ChangeSetId,
                request.SourceManifestJson,
                request.WarningsJson,
                request.LabelPolicy,
                request.RedactionPolicy,
                trainingFileId,
                evaluationFileId,
                validated.TrainingRows,
                validated.EvaluationRows,
                request.ExcludedRows,
                validated.TrainingSha256,
                validated.EvaluationSha256,
                Sha256(request.TrainingJsonl + request.EvaluationJsonl));
            return await _proposalService.CreateAsync(proposal, CancellationToken)
                .ConfigureAwait(false);
        }
        catch
        {
            await DeleteImportedFileAsync(trainingFileId).ConfigureAwait(false);
            await DeleteImportedFileAsync(evaluationFileId).ConfigureAwait(false);
            throw;
        }
    }

    private static ProposalJsonlValidation ValidateProposalJsonl(
        FineTuningDatasetProposal_CreateRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.SourceSnapshotHash.Length != 64
            || !request.SourceSnapshotHash.All(Uri.IsHexDigit)
            || string.IsNullOrWhiteSpace(request.ChangeSetId))
        {
            throw new NcfExceptionBase("Dataset Proposal provenance is invalid.");
        }

        ValidateJsonObject(request.SourceManifestJson, "source manifest");
        ValidateJsonObject(request.WarningsJson, "warnings");
        var training = ValidateJsonl(request.TrainingJsonl, request.TrainingRows, "training", true);
        var evaluation = ValidateJsonl(request.EvaluationJsonl, request.EvaluationRows, "evaluation", false);
        if (training.RowHashes.Overlaps(evaluation.RowHashes))
        {
            throw new NcfExceptionBase("Training and evaluation datasets must not overlap.");
        }

        return new ProposalJsonlValidation(
            training.Rows,
            evaluation.Rows,
            training.Sha256,
            evaluation.Sha256);
    }

    private static JsonlValidation ValidateJsonl(
        string content,
        int expectedRows,
        string kind,
        bool required)
    {
        content ??= string.Empty;
        if (!required && string.IsNullOrWhiteSpace(content))
        {
            if (expectedRows != 0)
                throw new NcfExceptionBase($"{kind} row count must be zero when its JSONL is empty.");
            return new JsonlValidation(0, Sha256(string.Empty), new HashSet<string>());
        }

        var bytes = Encoding.UTF8.GetByteCount(content);
        if (bytes <= 0 || bytes > FineTuningWorkerClient.MaxDatasetBytes)
            throw new NcfExceptionBase($"{kind} JSONL exceeds the configured dataset size limit.");

        var hashes = new HashSet<string>(StringComparer.Ordinal);
        var rows = 0;
        foreach (var line in content.Split('\n'))
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            using var document = JsonDocument.Parse(line);
            if (!document.RootElement.TryGetProperty("messages", out var messages)
                || messages.ValueKind != JsonValueKind.Array
                || messages.GetArrayLength() < 2)
            {
                throw new NcfExceptionBase($"{kind} JSONL contains a row without a valid messages array.");
            }

            rows++;
            hashes.Add(Sha256(line.Trim()));
        }

        if (rows != expectedRows)
            throw new NcfExceptionBase($"{kind} JSONL row count does not match its proposal metadata.");
        if (required && rows == 0)
            throw new NcfExceptionBase($"{kind} JSONL must contain at least one row.");

        return new JsonlValidation(rows, Sha256(content), hashes);
    }

    private static void ValidateJsonObject(string value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new NcfExceptionBase($"{name} is required.");
        try
        {
            using var _ = JsonDocument.Parse(value);
        }
        catch (JsonException exception)
        {
            throw new NcfExceptionBase($"{name} must be valid JSON.", exception);
        }
    }

    private static bool TryValidateInferenceEndpoint(string value, IEnumerable<string> allowedHosts)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var endpoint)
            || (endpoint.Scheme != Uri.UriSchemeHttp && endpoint.Scheme != Uri.UriSchemeHttps)
            || !string.IsNullOrEmpty(endpoint.UserInfo)
            || !string.IsNullOrEmpty(endpoint.Query)
            || !string.IsNullOrEmpty(endpoint.Fragment))
        {
            return false;
        }

        return FineTuningWorkerOptions.IsLoopbackHost(endpoint.Host)
            || (allowedHosts ?? Array.Empty<string>())
                .Contains(endpoint.Host, StringComparer.OrdinalIgnoreCase);
    }

    private async Task DeleteImportedFileAsync(int? fileId)
    {
        if (!fileId.HasValue)
            return;
        try
        {
            await _fileStore.DeleteAsync(fileId.Value, CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to clean up Dataset Proposal FileManager file {FileId}.",
                fileId.Value);
        }
    }

    private async Task<FineTuningDataset> UploadProposalFileAsync(
        string workerAlias,
        int fileId,
        string datasetName,
        CancellationToken cancellationToken)
    {
        var stored = await _fileStore.OpenReadAsync(fileId, cancellationToken).ConfigureAwait(false);
        await using (stored.Content)
        {
            return await _worker.UploadDatasetFileAsync(
                workerAlias,
                datasetName,
                stored.Content,
                stored.Length,
                cancellationToken).ConfigureAwait(false);
        }
    }

    private static string Sha256(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

    private sealed record JsonlValidation(int Rows, string Sha256, HashSet<string> RowHashes);

    private sealed record ProposalJsonlValidation(
        int TrainingRows,
        int EvaluationRows,
        string TrainingSha256,
        string EvaluationSha256);

    /// <summary>
    /// Starts a configured managed fine-tuning worker process.
    /// </summary>
    /// <param name="workerAlias">The worker alias.</param>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
    public Task<AppResponseBase<FineTuningManagedWorkerStatus>> StartManagedWorkerAsync(string workerAlias) =>
        this.GetResponseAsync<FineTuningManagedWorkerStatus>(async (response, logger) =>
        {
            var worker = await _workerService.GetEnabledAsync(workerAlias, CancellationToken);
            var peers = await _workerService.GetAllAsync(CancellationToken);
            _logger.LogInformation("Start managed fine-tuning worker {Alias} at {Endpoint}.", worker.Alias, worker.Endpoint);
            var status = await _supervisor.StartAsync(worker, peers, CancellationToken);
            Audit("worker-started", worker.Alias);
            return status;
        });

    /// <summary>
    /// Stops a managed fine-tuning worker process.
    /// </summary>
    /// <param name="workerAlias">The worker alias.</param>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
    public Task<AppResponseBase<FineTuningManagedWorkerStatus>> StopManagedWorkerAsync(string workerAlias) =>
        this.GetResponseAsync<FineTuningManagedWorkerStatus>(async (response, logger) =>
        {
            var worker = await _workerService.GetRequiredAsync(workerAlias, CancellationToken);
            await _supervisor.StopWorkerAsync(worker.Alias, CancellationToken);
            Audit("worker-stopped", worker.Alias);
            return _supervisor.GetStatus(worker);
        });

    /// <summary>
    /// Returns the current status of a managed fine-tuning worker.
    /// </summary>
    /// <param name="workerAlias">The worker alias.</param>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Get)]
    public Task<AppResponseBase<FineTuningManagedWorkerStatus>> GetManagedWorkerStatusAsync(string workerAlias) =>
        this.GetResponseAsync<FineTuningManagedWorkerStatus>(async (response, logger) =>
        {
            var worker = await _workerService.GetRequiredAsync(workerAlias, CancellationToken);
            return _supervisor.GetStatus(worker);
        });

    /// <summary>
    /// Creates or updates persisted worker configuration and returns the saved DTO.
    /// </summary>
    /// <param name="request">The worker identity, endpoint, secret, and managed-launch settings.</param>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
    public Task<AppResponseBase<AIFineTuningWorkerDto>> SaveWorkerAsync([FromBody] AIFineTuningWorker_CreateOrEditRequest request) =>
        this.GetResponseAsync<AIFineTuningWorkerDto>(async (response, logger) =>
        {
            var aliases = _workerOptions.ConfiguredWorkerAliases.Concat(_secrets.ListConfiguredAliases());
            var worker = await _workerService.SaveAsync(request, aliases, CancellationToken);
            if (worker.Enabled)
                _runtime.SetEnabled(true);
            if (Uri.TryCreate(worker.Endpoint, UriKind.Absolute, out var endpoint))
                _runtime.AllowHost(endpoint.Host);
            try
            {
                worker.SecretPath = _secrets.PathFor(worker.Alias);
            }
            catch (NcfExceptionBase)
            {
                worker.SecretPath = "";
            }

            Audit("worker-saved", worker.Alias);
            return worker;
        });

    /// <summary>
    /// Writes an audit log entry containing the current actor and trace identifier.
    /// </summary>
    /// <param name="operation">The administrative operation name.</param>
    /// <param name="id">The affected resource identifier.</param>
    private void Audit(string operation, string id)
    {
        var user = _context.HttpContext?.User;
        _logger.LogInformation("Fine-tuning administration {Operation}: resource={Id}, actor={Actor}, trace={Trace}",
            operation, id, user?.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? user?.Identity?.Name,
            _context.HttpContext?.TraceIdentifier);
    }

    /// <summary>
    /// Mirrors a Worker job and its artifacts into the local control-plane store.
    /// </summary>
    /// <param name="workerAlias">The Worker alias.</param>
    /// <param name="job">The Worker job snapshot.</param>
    /// <returns>A task that completes after job and artifact persistence.</returns>
    private async Task MirrorJobAsync(string workerAlias, FineTuningJob job)
    {
        await _controlPlane.UpsertJobAsync(new AIFineTuningJob(workerAlias, job.Id, job.Name, job.State,
            job.CreatedUtc.UtcDateTime, job.StartedUtc?.UtcDateTime, job.FinishedUtc?.UtcDateTime,
            JsonSerializer.Serialize(job.Request), job.Error ?? string.Empty, JsonSerializer.Serialize(job.LatestMetrics),
            job.LastEventSequence), CancellationToken);

        foreach (var artifact in job.Artifacts)
        {
            await _controlPlane.UpsertArtifactAsync(new AIFineTuningArtifact(workerAlias, job.Id, artifact.Id,
                artifact.Name, artifact.Bytes), CancellationToken);
        }

    }
}

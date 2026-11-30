/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: Index.cshtml.cs
    File description: Index.cshtml related definitions and implementation

    Created by: Senparc - 20261009

    Modified by: Senparc - 20261103
    Change description: v0.17.0 enhance Agent Studio, group configuration, and task management interactions

    Modified by: Senparc - 20261119
    Change description: v0.17.4 Localized AI fine-tuning and monitoring surfaces

----------------------------------------------------------------*/

/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc


    File: Index.cshtml.cs

    Description: Local fine-tuning administration page.

    Created: Senparc - 20261002


    Modified by: Senparc - 20261009

    Change description: v0.16.4 Updated module behavior and related support.




    Modified by: Senparc - 20261127
    Change description: v0.17.4.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 fix: revert Senparc.AI version to 0.27.4 and enhance JSON action extraction

----------------------------------------------------------------*/

using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Senparc.Ncf.Core.Exceptions;
using Senparc.Ncf.Service;
using Senparc.Xncf.AIKernel.Domain.Services;

namespace Senparc.Xncf.AIKernel.Areas.AIFineTuning.Pages
{
    public class Index : Senparc.Ncf.AreaBase.Admin.AdminXncfModulePageModelBase
    {
        private readonly FineTuningWorkerClient _worker;
        private readonly ILogger<Index> _logger;

        /// <summary>
        /// Initializes the fine-tuning administration page.
        /// </summary>
        /// <param name="xncfModuleService">The lazy XNCF module service.</param>
        /// <param name="worker">The fine-tuning Worker client.</param>
        /// <param name="logger">The page logger.</param>
        public Index(Lazy<XncfModuleService> xncfModuleService, FineTuningWorkerClient worker,
            ILogger<Index> logger) : base(xncfModuleService)
        {
            _worker = worker;
            _logger = logger;
        }

        /// <summary>
        /// Initializes the fine-tuning page request.
        /// </summary>
        public void OnGet()
        {
        }

        /// <summary>
        /// Downloads one Worker training artifact with private no-store headers.
        /// </summary>
        /// <param name="workerAlias">The Worker alias.</param>
        /// <param name="id">The Worker job identifier.</param>
        /// <param name="artifactId">The artifact identifier.</param>
        /// <returns>A file result or an HTTP 502 error when the Worker request fails.</returns>
        public async Task<IActionResult> OnGetArtifactAsync(string workerAlias, string id, string artifactId)
        {
            try
            {
                var job = await _worker.GetJobAsync(workerAlias, id, HttpContext.RequestAborted);
                var artifact = job.Artifacts.SingleOrDefault(item => item.Id == artifactId)
                    ?? throw new NcfExceptionBase("The requested training artifact does not exist.");
                var response = await _worker.DownloadArtifactAsync(workerAlias, id, artifactId, HttpContext.RequestAborted);
                Response.RegisterForDispose(response);
                var stream = await response.Content.ReadAsStreamAsync(HttpContext.RequestAborted);
                Response.Headers.CacheControl = "private, no-store";
                Response.Headers.XContentTypeOptions = "nosniff";
                _logger.LogInformation("Fine-tuning artifact downloaded: job={JobId}, artifact={ArtifactId}, actor={Actor}, trace={Trace}",
                    $"{workerAlias}/{id}", artifactId, User.Identity?.Name, HttpContext.TraceIdentifier);
                return new FileStreamResult(stream, "application/octet-stream")
                {
                    FileDownloadName = System.IO.Path.GetFileName(artifact.Name),
                    EnableRangeProcessing = false
                };
            }
            catch (NcfExceptionBase ex)
            {
                _logger.LogWarning(ex, "Fine-tuning artifact download failed for {JobId}", id);
                return new ObjectResult(new { success = false, errorMessage = ex.Message }) { StatusCode = 502 };
            }
        }
    }
}

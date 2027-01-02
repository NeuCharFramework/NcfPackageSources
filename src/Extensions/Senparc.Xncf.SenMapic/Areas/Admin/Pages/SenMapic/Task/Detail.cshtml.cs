/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Detail.cshtml.cs
    File description: Detail.cshtml related implementation

    Created by: Senparc - 20250114

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261119
    Change description: v0.4.13 Updated module behavior, localization metadata, and English source comments

    Modified by: Senparc - 20261127
    Change description: v0.4.13.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20270102
    Change description: v1.0.2-preview.7 Add a module dashboard and make saved crawl-task management and details usable.

    Modified by: Senparc - 20270102
    Change description: Expose pause, resume, and stop controls for running crawl tasks.

    Modified by: Senparc - 20270102
    Change description: Prefill Admin Chat with a crawl-analysis command for finished tasks.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Service;
using Senparc.Xncf.SenMapic.Domain.Services;
using Senparc.Xncf.SenMapic.Domain.SiteMap;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.SenMapic.Areas.Admin.Pages.SenMapic.Task
{
    public class DetailModel : Senparc.Ncf.AreaBase.Admin.AdminXncfModulePageModelBase
    {
        private readonly SenMapicTaskItemService _taskItemService;
        private readonly SenMapicTaskService _taskService;

        /// <summary>
        /// Initializes the task-detail page model with the service used to read
        /// collected URL records.
        /// </summary>
        /// <param name="taskService">The sitemap task-item service.</param>
        public DetailModel(
            SenMapicTaskItemService taskItemService,
            SenMapicTaskService taskService,
            Lazy<XncfModuleService> xncfModuleService) : base(xncfModuleService)
        {
            _taskItemService = taskItemService;
            _taskService = taskService;
        }

        /// <summary>
        /// Handles the initial task-detail page request. Detail data is loaded
        /// through the JSON handlers on this model.
        /// </summary>
        public async System.Threading.Tasks.Task OnGetAsync(int id)
        {
            var task = await _taskService.GetObjectAsync(item => item.Id == id);
            if (task?.Status is SenMapicTaskStatus.Completed or SenMapicTaskStatus.Stopped)
            {
                ViewData["AdminFooterAiInitialMessage"] =
                    $"/analyze-senmapic --taskId={task.Id} Analyze the crawled site's main topics, key pages, repeated patterns, and notable findings; cite source URLs.";
            }
        }

        /// <summary>
        /// Returns the task-item record identified by the supplied identifier.
        /// </summary>
        /// <param name="id">The persisted task-item identifier.</param>
        /// <returns>An HTTP 200 JSON result when found; otherwise an HTTP 404 result.</returns>
        public async Task<IActionResult> OnGetTaskAsync(int id)
        {
            var task = await _taskService.GetObjectAsync(z => z.Id == id);
            if (task == null)
            {
                return NotFound();
            }
            return new JsonResult(new { success = true, data = task });
        }

        /// <summary>
        /// Returns the active task state and the URLs collected so far when the task
        /// is running in this application instance.
        /// </summary>
        /// <param name="id">The persisted sitemap task identifier.</param>
        public async Task<IActionResult> OnGetProgressAsync(int id)
        {
            var task = await _taskService.GetObjectAsync(z => z.Id == id);
            if (task == null)
            {
                return NotFound();
            }

            var hasLiveProgress = SenMapicTaskLiveProgressStore.TryGet(id, out var progress);
            return new JsonResult(new
            {
                success = true,
                data = new
                {
                    task,
                    progress = task.Status == SenMapicTaskStatus.Running && hasLiveProgress
                        ? progress.ToResponse()
                        : null
                }
            });
        }

        public async Task<IActionResult> OnPostControlAsync(int id, string action)
        {
            var task = await _taskService.GetObjectAsync(z => z.Id == id);
            if (task == null)
            {
                return NotFound();
            }

            if (task.Status != SenMapicTaskStatus.Running)
            {
                return StatusCode(409, new { message = SenMapicResource.Get("Manual.ControlUnavailable") });
            }

            var controlled = action?.ToLowerInvariant() switch
            {
                "pause" => SenMapicTaskLiveProgressStore.Pause(id),
                "resume" => SenMapicTaskLiveProgressStore.Resume(id),
                "stop" => SenMapicTaskLiveProgressStore.Stop(id),
                _ => false
            };

            return controlled
                ? new JsonResult(new { success = true })
                : StatusCode(409, new { message = SenMapicResource.Get("Manual.ControlUnavailable") });
        }

        /// <summary>
        /// Returns the collected URL records for a task, optionally restricted by
        /// a domain substring. The <paramref name="page"/> and
        /// <paramref name="pageSize"/> values are accepted for endpoint compatibility
        /// but are not currently applied to the service query.
        /// </summary>
        /// <param name="id">The sitemap task identifier.</param>
        /// <param name="domain">An optional domain substring used to filter URLs.</param>
        /// <param name="page">The requested page number, retained for API compatibility.</param>
        /// <param name="pageSize">The requested page size, retained for API compatibility.</param>
        /// <returns>A JSON object containing the total matching count and URL items.</returns>
        public async Task<IActionResult> OnGetUrlListAsync(int id, string domain, int page = 1, int pageSize = 10)
        {
            if (page < 1 || pageSize < 1 || pageSize > 100)
            {
                return BadRequest();
            }

            var result = await _taskItemService.GetTaskItems(id, domain);

            return new JsonResult(new
            {
                success = true,
                data = new
                {
                    total = result.TotalCount,
                    items = result.Skip((page - 1) * pageSize).Take(pageSize).ToList()
                }
            });
        }

        /// <summary>
        /// Computes aggregate crawl statistics for all URL records belonging to a task,
        /// including total, successful, failed, and distinct host counts.
        /// </summary>
        /// <param name="id">The sitemap task identifier.</param>
        /// <returns>A JSON object containing the calculated crawl statistics.</returns>
        /// <exception cref="UriFormatException">
        /// May be raised when a stored URL cannot be parsed as a valid URI while
        /// calculating its host.
        /// </exception>
        public async Task<IActionResult> OnGetStatsAsync(int id)
        {
            var items = await _taskItemService.GetTaskItems(id, null);
            var stats = new
            {
                totalUrls = items.Count,
                successUrls = items.Count(x => x.StatusCode >= 200 && x.StatusCode < 400),
                failedUrls = items.Count(x => x.StatusCode >= 400 || !string.IsNullOrEmpty(x.ErrorMessage)),
                domains = items.Select(x => new Uri(x.Url).Host).Distinct().ToList()
            };
            return new JsonResult(new { success = true, data = stats });
        }
    }
}

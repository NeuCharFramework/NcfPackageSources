/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Index.cshtml.cs
    File description: Index.cshtml related implementation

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
    Change description: Support saving task crawl pages under App_Data.

    Modified by: Senparc - 20270102
    Change description: Remove saved task page files when deleting tasks.

    Modified by: Senparc - 20270102
    Change description: Add guarded bulk deletion for non-running crawl tasks.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Service;
using Senparc.Xncf.SenMapic.Domain.Services;
using Senparc.Xncf.SenMapic.Models.DatabaseModel.Dto;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.SenMapic.Areas.Admin.Pages.SenMapic.Task
{
    public class IndexModel : Senparc.Ncf.AreaBase.Admin.AdminXncfModulePageModelBase
    {
        private readonly SenMapicTaskService _taskService;
        private readonly IHostEnvironment _hostEnvironment;

        /// <summary>
        /// Initializes the task-list page model with the service used to query and
        /// mutate sitemap crawl tasks.
        /// </summary>
        /// <param name="taskService">The sitemap task service.</param>
        public IndexModel(
            SenMapicTaskService taskService,
            IHostEnvironment hostEnvironment,
            Lazy<XncfModuleService> xncfModuleService)
            : base(xncfModuleService)
        {
            _taskService = taskService;
            _hostEnvironment = hostEnvironment;
        }

        /// <summary>
        /// Handles the initial page request. The page data is loaded by the client
        /// through the JSON handlers on this model.
        /// </summary>
        public void OnGet()
        {
        }

        /// <summary>
        /// Returns all persisted sitemap tasks in ascending identifier order.
        /// </summary>
        /// <returns>A JSON result containing the task collection.</returns>
        [HttpGet]
        public async Task<IActionResult> OnGetListAsync()
        {
            var tasks = await _taskService.GetObjectListAsync(0, 0, z => true,z=>z.Id, Ncf.Core.Enums.OrderingType.Ascending);
            return new JsonResult(new { success = true, data = tasks });
        }

        /// <summary>
        /// Creates a sitemap crawl task and optionally starts it immediately when
        /// requested by <see cref="SenMapicTask_CreateUpdateDto.StartImmediately"/>.
        /// </summary>
        /// <param name="dto">The task name, crawl limits, root URL, and start preference.</param>
        /// <returns>A JSON success result after creation, or an exception from task persistence.</returns>
        /// <exception cref="NullReferenceException">
        /// May be raised when the request body is unavailable and model binding supplies
        /// a <see langword="null"/> DTO.
        /// </exception>
        [HttpPost]
        public async Task<IActionResult> OnPostCreateAsync([FromBody] SenMapicTask_CreateUpdateDto dto)
        {
            if (dto == null)
            {
                return BadRequest();
            }

            var task = await _taskService.CreateTaskAsync(
                dto.Name, dto.StartUrl, dto.MaxThread,
                dto.MaxBuildMinutes, dto.MaxDeep, dto.MaxPageCount, false,
                dto.SaveHtmlToAppData);

            if (dto.StartImmediately)
            {
                await _taskService.StartTaskAsync(task);
            }

            return new JsonResult(new { success = true });
        }

        /// <summary>
        /// Starts the sitemap crawl associated with the specified task identifier.
        /// </summary>
        /// <param name="id">The persisted sitemap task identifier.</param>
        /// <returns>A JSON success result when the task exists; otherwise an HTTP 404 result.</returns>
        [HttpPost]
        public async Task<IActionResult> OnPostStartAsync(int id)
        {
            var task = await _taskService.GetObjectAsync(z=>z.Id  == id);
            if (task != null)
            {
                if (task.Status != SenMapicTaskStatus.Waiting)
                {
                    return StatusCode(409, new { message = SenMapicResource.Get("Message.TaskNotWaiting") });
                }

                await _taskService.StartTaskAsync(task);
                return new JsonResult(new { success = true });
            }
            return NotFound();
        }

        /// <summary>
        /// Deletes the sitemap task identified by <paramref name="id"/>.
        /// </summary>
        /// <param name="id">The persisted sitemap task identifier.</param>
        /// <returns>A JSON success result when deletion succeeds; otherwise an HTTP 404 result.</returns>
        [HttpPost]
        public async Task<IActionResult> OnPostDeleteAsync(int id)
        {
            var task = await _taskService.GetObjectAsync(z=>z.Id ==id);
            if (task != null)
            {
                if (task.Status == SenMapicTaskStatus.Running)
                {
                    return StatusCode(409, new { message = SenMapicResource.Get("Message.TaskRunningCannotDelete") });
                }

                DeleteTaskFiles(task.Id);
                await _taskService.DeleteObjectAsync(task);
                return new JsonResult(new { success = true });
            }
            return NotFound();
        }

        [HttpPost]
        public async Task<IActionResult> OnPostDeleteSelectedAsync([FromBody] TaskDeleteRequest request)
        {
            var ids = request?.Ids?.Distinct().ToArray();
            if (ids == null || ids.Length == 0 || ids.Length > 100 || ids.Any(id => id <= 0))
            {
                return BadRequest(new { message = SenMapicResource.Get("Message.InvalidTaskSelection") });
            }

            var tasks = new List<SenMapicTask>(ids.Length);
            foreach (var id in ids)
            {
                var task = await _taskService.GetObjectAsync(item => item.Id == id);
                if (task == null)
                {
                    return NotFound(new { message = SenMapicResource.Get("Message.TaskNotFound") });
                }
                if (task.Status == SenMapicTaskStatus.Running)
                {
                    return StatusCode(409, new { message = SenMapicResource.Get("Message.TaskRunningCannotDelete") });
                }
                tasks.Add(task);
            }

            foreach (var task in tasks)
            {
                DeleteTaskFiles(task.Id);
                await _taskService.DeleteObjectAsync(task);
            }

            return new JsonResult(new { success = true, deletedCount = tasks.Count });
        }

        private void DeleteTaskFiles(int taskId)
        {
            var directory = Path.Combine(
                _hostEnvironment.ContentRootPath,
                "App_Data",
                "SenMapic",
                "Tasks",
                taskId.ToString(System.Globalization.CultureInfo.InvariantCulture));
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    public sealed class TaskDeleteRequest
    {
        public int[] Ids { get; set; }
    }
}

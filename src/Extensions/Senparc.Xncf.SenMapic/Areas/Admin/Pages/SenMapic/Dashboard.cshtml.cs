/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Dashboard.cshtml.cs
    File description: SenMapic module dashboard page model

    Created by: Senparc - 20270102

    Modified by: Senparc - 20270102
    Change description: v1.0.2-preview.7 Add a module dashboard and make saved crawl-task management and details usable.

    Modified by: Senparc - 20270102
    Change description: Provide live task totals and recent crawl summaries for the dashboard.

----------------------------------------------------------------*/

using Senparc.Ncf.Service;
using Senparc.Xncf.SenMapic.Domain.Services;
using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;

namespace Senparc.Xncf.SenMapic.Areas.Admin.Pages.SenMapic
{
    public class DashboardModel : Senparc.Ncf.AreaBase.Admin.AdminXncfModulePageModelBase
    {
        private readonly SenMapicTaskService _taskService;

        public DashboardModel(
            Lazy<XncfModuleService> xncfModuleService,
            SenMapicTaskService taskService) : base(xncfModuleService)
        {
            _taskService = taskService;
        }

        public async Task<IActionResult> OnGetSummaryAsync()
        {
            var tasks = await _taskService.GetObjectListAsync(0, 0, task => true, task => task.Id, Ncf.Core.Enums.OrderingType.Descending);

            int GetCrawledPages(SenMapicTask task)
            {
                return task.Status == SenMapicTaskStatus.Running
                    && SenMapicTaskLiveProgressStore.TryGet(task.Id, out var progress)
                        ? progress.Count
                        : task.CrawledPages;
            }

            var recentTasks = tasks
                .OrderByDescending(task => task.StartTime ?? task.EndTime)
                .Take(6)
                .Select(task => new
                {
                    task.Id,
                    task.Name,
                    task.StartUrl,
                    task.Status,
                    task.StartTime,
                    task.EndTime,
                    CrawledPages = GetCrawledPages(task)
                })
                .ToList();

            return new JsonResult(new
            {
                success = true,
                data = new
                {
                    totalTasks = tasks.Count,
                    runningTasks = tasks.Count(task => task.Status == SenMapicTaskStatus.Running),
                    completedTasks = tasks.Count(task => task.Status == SenMapicTaskStatus.Completed),
                    stoppedTasks = tasks.Count(task => task.Status == SenMapicTaskStatus.Stopped),
                    failedTasks = tasks.Count(task => task.Status == SenMapicTaskStatus.Error),
                    crawledPages = tasks.Sum(GetCrawledPages),
                    recentTasks
                }
            });
        }
    }
}

/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: SenMapicTaskService.cs
    File description: SenMapicTaskService related implementation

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
    Change description: Capture active task URL results for live progress display.

    Modified by: Senparc - 20270102
    Change description: Persist stopped-task state after saving all completed crawl results.

    Modified by: Senparc - 20270102
    Change description: Retain manual crawl text for later AI analysis without storing raw HTML.

    Modified by: Senparc - 20270102
    Change description: Optionally save task crawl HTML files under App_Data.

----------------------------------------------------------------*/

using Microsoft.Extensions.Hosting;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Repository;
using Senparc.Ncf.Service;
using Senparc.Xncf.SenMapic.Domain.SiteMap;
using System;
using System.Threading.Tasks;
using System.Linq;
using System.Collections.Generic;
using Senparc.Ncf.Core.Models;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Senparc.Xncf.SenMapic.Domain.Services
{
    public class SenMapicTaskService : ServiceBase<SenMapicTask>
    {
        private readonly SenMapicTaskItemService _senMapicTaskIitemService;
        private readonly IHostEnvironment _hostEnvironment;

        /// <summary>
        /// Initializes task persistence and task-item persistence services.
        /// </summary>
        /// <param name="repo">The sitemap task repository.</param>
        /// <param name="serviceProvider">The dependency provider used by the base service.</param>
        /// <param name="senMapicTaskIitemService">The service used to persist crawl results.</param>
        /// <param name="hostEnvironment">The application content root used for optional page files.</param>
        public SenMapicTaskService(IRepositoryBase<SenMapicTask> repo, IServiceProvider serviceProvider,
            SenMapicTaskItemService senMapicTaskIitemService, IHostEnvironment hostEnvironment)
            : base(repo, serviceProvider)
        {
            this._senMapicTaskIitemService = senMapicTaskIitemService;
            this._hostEnvironment = hostEnvironment;
        }

        /// <summary>
        /// Creates a waiting sitemap crawl task and optionally starts it immediately.
        /// </summary>
        /// <param name="name">The task display name.</param>
        /// <param name="startUrl">The root URL to crawl.</param>
        /// <param name="maxThread">The crawler concurrency limit.</param>
        /// <param name="maxBuildMinutes">The maximum crawl duration.</param>
        /// <param name="maxDeep">The maximum link depth.</param>
        /// <param name="maxPageCount">The maximum page count.</param>
        /// <param name="startImmediately">Whether to transition the task to running immediately.</param>
        /// <param name="saveHtmlToAppData">Whether to store each crawled HTML page under App_Data.</param>
        /// <returns>The persisted task entity.</returns>
        public async Task<SenMapicTask> CreateTaskAsync(string name, string startUrl, 
            int maxThread, int maxBuildMinutes, int maxDeep, int maxPageCount, bool startImmediately,
            bool saveHtmlToAppData = false)
        {
            var task = new SenMapicTask(name, startUrl, maxThread, 
                maxBuildMinutes, maxDeep, maxPageCount, saveHtmlToAppData);
            await SaveObjectAsync(task);
            
            if (startImmediately)
            {
                await StartTaskAsync(task);
            }
            
            return task;
        }

        /// <summary>
        /// Applies a task state transition and persists it, recording an error state if persistence fails.
        /// </summary>
        /// <param name="task">The task entity to update.</param>
        /// <param name="updateAction">The state transition to apply.</param>
        private async Task SaveTaskStateAsync(SenMapicTask task, Action<SenMapicTask> updateAction)
        {
            try
            {
                updateAction(task);
                await SaveObjectAsync(task);
            }
            catch (Exception ex)
            {
                task.Error(ex.Message);
                await SaveObjectAsync(task);
                throw;
            }
        }

        /// <summary>
        /// Marks a task as running and schedules its sitemap crawl in a background operation.
        /// Completion and failure are persisted to the task entity.
        /// </summary>
        /// <param name="task">The task to start.</param>
        public async Task StartTaskAsync(SenMapicTask task)
        {
            await SaveTaskStateAsync(task, t => t.Start());


            var engine = new SenMapicEngine(
                serviceProvider: _serviceProvider,
                urls: new[] { task.StartUrl },
                maxThread: task.MaxThread,
                maxBuildMinutesForSingleSite: task.MaxBuildMinutes,
                maxDeep: task.MaxDeep,
                maxPageCount: task.MaxPageCount
            );
            var liveProgress = SenMapicTaskLiveProgressStore.Start(task.Id, engine);
            engine.UrlCrawled += liveProgress.AddItem;


            _ = Task.Run(async () =>
            {
                try
                {
                    var result = engine.Build();
                    if (task.SaveHtmlToAppData)
                    {
                        await SaveTaskHtmlAsync(task.Id, result).ConfigureAwait(false);
                    }
                    await _senMapicTaskIitemService.SaveTaskItemsAsync(task, result);
                    await SaveTaskStateAsync(task, t =>
                    {
                        t.SetCrawledPages(result.Count);
                        if (engine.IsStopRequested)
                        {
                            t.Stop();
                        }
                        else
                        {
                            t.Complete();
                        }
                    });
                }
                catch (Exception ex)
                {
                    await SaveTaskStateAsync(task, t => t.Error(ex.Message));
                }
                finally
                {
                    SenMapicTaskLiveProgressStore.Remove(task.Id);
                }
            });
        }

        private async Task SaveTaskHtmlAsync(int taskId, Dictionary<string, UrlData> results)
        {
            var directory = Path.Combine(
                _hostEnvironment.ContentRootPath,
                "App_Data",
                "SenMapic",
                "Tasks",
                taskId.ToString());
            Directory.CreateDirectory(directory);

            var manifest = new List<object>();
            foreach (var pair in results)
            {
                if (pair.Value == null || string.IsNullOrEmpty(pair.Value.Html))
                {
                    continue;
                }

                var url = pair.Value.Url ?? pair.Key;
                var fileName = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(url))).ToLowerInvariant() + ".html";
                await File.WriteAllTextAsync(
                    Path.Combine(directory, fileName),
                    pair.Value.Html,
                    new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)).ConfigureAwait(false);
                manifest.Add(new { Url = url, FileName = fileName });
            }

            await File.WriteAllTextAsync(
                Path.Combine(directory, "manifest.json"),
                JsonSerializer.Serialize(manifest),
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)).ConfigureAwait(false);
        }

        /// <summary>
        /// Marks a manually-run task as started before its crawl is executed by the caller.
        /// </summary>
        /// <param name="task">The persisted manual crawl task.</param>
        public Task BeginManualTaskAsync(SenMapicTask task)
        {
            return SaveTaskStateAsync(task, t => t.Start());
        }

        /// <summary>
        /// Persists manual crawl metadata without storing raw HTML in the database and completes the task.
        /// </summary>
        /// <param name="task">The persisted manual crawl task.</param>
        /// <param name="results">The URL results returned by the crawler.</param>
        public async Task CompleteManualTaskAsync(SenMapicTask task, Dictionary<string, UrlData> results, bool stopped = false)
        {
            await _senMapicTaskIitemService.SaveTaskItemsAsync(
                task,
                results,
                includeHtml: true,
                includeRawHtml: false);
            await SaveTaskStateAsync(task, t =>
            {
                t.SetCrawledPages(results.Count);
                if (stopped)
                {
                    t.Stop();
                }
                else
                {
                    t.Complete();
                }
            });
            SenMapicTaskLiveProgressStore.Remove(task.Id);
        }

        /// <summary>
        /// Marks a manually-run task as failed and stores the failure message.
        /// </summary>
        /// <param name="task">The persisted manual crawl task.</param>
        /// <param name="message">The failure message.</param>
        public Task FailManualTaskAsync(SenMapicTask task, string message)
        {
            SenMapicTaskLiveProgressStore.Remove(task.Id);
            return SaveTaskStateAsync(task, t => t.Error(message));
        }

    }
}

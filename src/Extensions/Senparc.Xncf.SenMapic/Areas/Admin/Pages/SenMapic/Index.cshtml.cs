/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Index.cshtml.cs
    File description: Senparc.Xncf.SenMapic.Areas.Admin.Pages.SenMapic related implementation

    Created by: Senparc - 20270102

    Modified by: Senparc - 20270102
    Change description: v1.0.2-preview.7 Add a module dashboard and make saved crawl-task management and details usable.

    Modified by: Senparc - 20270102
    Change description: Add manual crawl pause, resume, stop, and partial-result persistence.

    Modified by: Senparc - 20270102
    Change description: Capture bounded, owner-scoped manual crawl content for Chat analysis.

    Modified by: Senparc - 20270102
    Change description: Store saved manual-task pages in the task-owned App_Data directory.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Hosting;
using Senparc.Xncf.SenMapic;
using Senparc.Ncf.Service;
using Senparc.Xncf.SenMapic.Domain.Services;
using Senparc.Xncf.SenMapic.Domain.SiteMap;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Senparc.Ncf.Core.WorkContext.Provider;

namespace Senparc.Xncf.SenMapic.Areas.Admin.Pages.SenMapic
{
    public class IndexModel : Senparc.Ncf.AreaBase.Admin.AdminXncfModulePageModelBase
    {
        private static readonly ConcurrentDictionary<string, ManualCrawlProgress> ManualCrawlRuns = new();
        private readonly IServiceProvider _serviceProvider;
        private readonly IWebHostEnvironment _environment;
        private readonly SenMapicTaskService _taskService;
        private readonly ILogger<IndexModel> _logger;
        private readonly IAdminWorkContextProvider _adminWorkContextProvider;

        public IndexModel(
            Lazy<XncfModuleService> xncfModuleService,
            IServiceProvider serviceProvider,
            IWebHostEnvironment environment,
            SenMapicTaskService taskService,
            IAdminWorkContextProvider adminWorkContextProvider,
            ILogger<IndexModel> logger) : base(xncfModuleService)
        {
            _serviceProvider = serviceProvider;
            _environment = environment;
            _taskService = taskService;
            _adminWorkContextProvider = adminWorkContextProvider;
            _logger = logger;
        }

        public void OnGet()
        {
        }

        public IActionResult OnGetProgress(string runId)
        {
            if (!Guid.TryParse(runId, out var runGuid))
            {
                return BadRequest(new { message = SenMapicResource.Get("Manual.InvalidRunId") });
            }

            return ManualCrawlRuns.TryGetValue(runGuid.ToString("N"), out var progress)
                ? new JsonResult(progress.ToResponse())
                : NotFound(new { message = SenMapicResource.Get("Manual.RunNotFound") });
        }

        public IActionResult OnPostControl([FromBody] ManualCrawlControlRequest request)
        {
            if (request == null || !Guid.TryParse(request.RunId, out var runGuid))
            {
                return BadRequest(new { message = SenMapicResource.Get("Manual.InvalidRunId") });
            }

            if (!ManualCrawlRuns.TryGetValue(runGuid.ToString("N"), out var progress))
            {
                return NotFound(new { message = SenMapicResource.Get("Manual.RunNotFound") });
            }

            var controlled = request.Action?.ToLowerInvariant() switch
            {
                "pause" => progress.Pause(),
                "resume" => progress.Resume(),
                "stop" => progress.Stop(),
                _ => false
            };

            return controlled
                ? new JsonResult(new { success = true, data = progress.ToResponse() })
                : StatusCode(409, new { message = SenMapicResource.Get("Manual.ControlUnavailable") });
        }

        public async Task<IActionResult> OnPostCrawlAsync([FromBody] ManualCrawlRequest request)
        {
            if (request == null || !Uri.TryCreate(request.StartUrl?.Trim(), UriKind.Absolute, out var startUri)
                || (startUri.Scheme != Uri.UriSchemeHttp && startUri.Scheme != Uri.UriSchemeHttps)
                || !string.IsNullOrEmpty(startUri.UserInfo)
                || startUri.AbsoluteUri.Length > 1000)
            {
                return BadRequest(new { message = SenMapicResource.Get("Manual.InvalidUrl") });
            }

            if (request.MaxThread < 1 || request.MaxThread > 10
                || request.MaxBuildMinutes < 1 || request.MaxBuildMinutes > 60
                || request.MaxDeep < 0 || request.MaxDeep > 10
                || request.MaxPageCount < 1 || request.MaxPageCount > 1000
                || (request.SaveTask && string.IsNullOrWhiteSpace(request.Name))
                || (request.Name?.Length > 100))
            {
                return BadRequest(new { message = SenMapicResource.Get("Manual.InvalidSettings") });
            }

            if (!Guid.TryParse(request.RunId, out var runGuid))
            {
                return BadRequest(new { message = SenMapicResource.Get("Manual.InvalidRunId") });
            }

            RemoveExpiredManualRuns();
            var runId = runGuid.ToString("N");
            var progress = new ManualCrawlProgress(runId);
            if (!ManualCrawlRuns.TryAdd(runId, progress))
            {
                return StatusCode(409, new { message = SenMapicResource.Get("Manual.DuplicateRun") });
            }

            SenMapicTask task = null;
            var adminId = _adminWorkContextProvider.GetAdminWorkContext().AdminUserId;

            try
            {
                SenMapicManualCrawlContentStore.Start(runId, adminId);
                if (request.SaveTask)
                {
                    task = await _taskService.CreateTaskAsync(
                        request.Name.Trim(),
                        startUri.AbsoluteUri,
                        request.MaxThread,
                        request.MaxBuildMinutes,
                        request.MaxDeep,
                        request.MaxPageCount,
                        startImmediately: false,
                        saveHtmlToAppData: request.SaveHtml);
                    await _taskService.BeginManualTaskAsync(task);
                    progress.SetTaskId(task.Id);
                }

                var engine = new SenMapicEngine(
                    serviceProvider: _serviceProvider,
                    urls: new[] { startUri.AbsoluteUri },
                    maxThread: request.MaxThread,
                    maxBuildMinutesForSingleSite: request.MaxBuildMinutes,
                    maxDeep: request.MaxDeep,
                    maxPageCount: request.MaxPageCount);
                progress.SetEngine(engine);
                engine.UrlCrawled += progress.AddItem;
                engine.UrlCrawled += item => SenMapicManualCrawlContentStore.AddItem(runId, item);
                if (task != null)
                {
                    var taskLiveProgress = SenMapicTaskLiveProgressStore.Start(task.Id, engine);
                    engine.UrlCrawled += taskLiveProgress.AddItem;
                }
                var results = await System.Threading.Tasks.Task.Run(engine.Build);

                if (request.SaveHtml)
                {
                    var relativeHtmlDirectory = task == null
                        ? Path.Combine("App_Data", "SenMapic", "ManualCrawls", runId)
                        : Path.Combine("App_Data", "SenMapic", "Tasks", task.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));
                    var saveDirectory = Path.Combine(_environment.ContentRootPath, relativeHtmlDirectory);
                    Directory.CreateDirectory(saveDirectory);
                    foreach (var item in results.Values.Where(item => !string.IsNullOrEmpty(item.Html)))
                    {
                        var fileName = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(item.Url))).ToLowerInvariant() + ".html";
                        await System.IO.File.WriteAllTextAsync(
                            Path.Combine(saveDirectory, fileName),
                            item.Html,
                            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
                        progress.SetSavedHtmlPath(item.Url, Path.Combine(relativeHtmlDirectory, fileName)
                            .Replace(Path.DirectorySeparatorChar, '/'));
                    }
                    progress.SetSavedHtmlDirectory(relativeHtmlDirectory
                        .Replace(Path.DirectorySeparatorChar, '/'));
                }

                if (task != null)
                {
                    await _taskService.CompleteManualTaskAsync(task, results, engine.IsStopRequested);
                }

                SenMapicManualCrawlContentStore.Complete(runId);
                progress.Complete(engine.IsStopRequested);
                return new JsonResult(progress.ToResponse());
            }
            catch (Exception exception)
            {
                var errorMessage = exception.GetBaseException().Message;
                _logger.LogError(exception, "Manual SenMapic crawl {RunId} failed.", runId);
                if (task != null)
                {
                    SenMapicTaskLiveProgressStore.Remove(task.Id);
                    try
                    {
                        await _taskService.FailManualTaskAsync(task, errorMessage);
                    }
                    catch (Exception taskSaveException)
                    {
                        _logger.LogError(taskSaveException, "Failed to mark SenMapic task {TaskId} as failed.", task.Id);
                    }
                }
                progress.Fail(errorMessage);
                return StatusCode(500, progress.ToResponse());
            }
        }

        private static void RemoveExpiredManualRuns()
        {
            var expiration = DateTime.UtcNow.AddHours(-1);
            foreach (var run in ManualCrawlRuns)
            {
                if (run.Value.IsFinished && run.Value.CreatedAtUtc < expiration)
                {
                    ManualCrawlRuns.TryRemove(run.Key, out _);
                    SenMapicManualCrawlContentStore.Remove(run.Key);
                }
            }
        }
    }

    public class ManualCrawlRequest
    {
        public string RunId { get; set; }
        public string Name { get; set; }
        public string StartUrl { get; set; }
        public int MaxThread { get; set; } = 2;
        public int MaxBuildMinutes { get; set; } = 5;
        public int MaxDeep { get; set; } = 2;
        public int MaxPageCount { get; set; } = 20;
        public bool SaveTask { get; set; }
        public bool SaveHtml { get; set; }
    }

    public sealed class ManualCrawlControlRequest
    {
        public string RunId { get; set; }
        public string Action { get; set; }
    }

    public sealed class ManualCrawlProgress
    {
        private readonly object _sync = new();
        private readonly Dictionary<string, ManualCrawlProgressItem> _items = new(StringComparer.OrdinalIgnoreCase);
        private readonly Stopwatch _stopwatch = Stopwatch.StartNew();
        private int? _taskId;
        private SenMapicEngine _engine;
        private string _savedHtmlDirectory;
        private string _status = "Running";
        private string _errorMessage;

        public string RunId { get; }
        public DateTime CreatedAtUtc { get; } = DateTime.UtcNow;
        public bool IsFinished
        {
            get
            {
                lock (_sync)
                {
                    return _status != "Running";
                }
            }
        }

        public ManualCrawlProgress(string runId)
        {
            RunId = runId;
        }

        public void AddItem(UrlData item)
        {
            lock (_sync)
            {
                _items[item.Url] = new ManualCrawlProgressItem(item);
            }
        }

        public void SetTaskId(int taskId)
        {
            lock (_sync)
            {
                _taskId = taskId;
            }
        }

        public void SetEngine(SenMapicEngine engine)
        {
            lock (_sync)
            {
                _engine = engine;
            }
        }

        public bool Pause()
        {
            lock (_sync)
            {
                if (_status != "Running" || _engine == null || _engine.IsStopRequested)
                {
                    return false;
                }

                _engine.Pause();
                return true;
            }
        }

        public bool Resume()
        {
            lock (_sync)
            {
                if (_status != "Running" || _engine == null || _engine.IsStopRequested)
                {
                    return false;
                }

                _engine.Resume();
                return true;
            }
        }

        public bool Stop()
        {
            lock (_sync)
            {
                if (_status != "Running" || _engine == null)
                {
                    return false;
                }

                _engine.Stop();
                return true;
            }
        }

        public void SetSavedHtmlDirectory(string directory)
        {
            lock (_sync)
            {
                _savedHtmlDirectory = directory;
            }
        }

        public void SetSavedHtmlPath(string url, string path)
        {
            lock (_sync)
            {
                if (_items.TryGetValue(url, out var item))
                {
                    item.SavedHtmlPath = path;
                }
            }
        }

        public void Complete(bool stopped = false)
        {
            lock (_sync)
            {
                _status = stopped ? "Stopped" : "Completed";
                _stopwatch.Stop();
            }
        }

        public void Fail(string message)
        {
            lock (_sync)
            {
                _status = "Failed";
                _errorMessage = message;
                _stopwatch.Stop();
            }
        }

        public object ToResponse()
        {
            lock (_sync)
            {
                return new
                {
                    success = true,
                    runId = RunId,
                    status = _status == "Running"
                        ? _engine?.IsStopRequested == true ? "Stopping" : _engine?.IsPaused == true ? "Paused" : _status
                        : _status,
                    taskId = _taskId,
                    elapsedMilliseconds = _stopwatch.ElapsedMilliseconds,
                    savedHtmlDirectory = _savedHtmlDirectory,
                    errorMessage = _errorMessage,
                    items = _items.Values
                        .OrderBy(item => item.Depth)
                        .ThenBy(item => item.Url, StringComparer.OrdinalIgnoreCase)
                        .Select(item => item.Copy())
                        .ToList()
                };
            }
        }
    }

    public sealed class ManualCrawlProgressItem
    {
        public string Url { get; set; }
        public string ParentUrl { get; set; }
        public int Depth { get; set; }
        public string Title { get; set; }
        public int StatusCode { get; set; }
        public int ResponseTimeMilliseconds { get; set; }
        public long CrawlDurationMilliseconds { get; set; }
        public DateTime CrawlTime { get; set; }
        public long SizeBytes { get; set; }
        public double SizeKB { get; set; }
        public string SavedHtmlPath { get; set; }

        public ManualCrawlProgressItem()
        {
        }

        public ManualCrawlProgressItem(UrlData item)
        {
            Url = item.Url;
            ParentUrl = item.ParentUrl;
            Depth = item.Deep;
            Title = item.Title;
            StatusCode = item.Result;
            ResponseTimeMilliseconds = item.ResponseMillionSeconds;
            CrawlDurationMilliseconds = item.CrawlDurationMilliseconds;
            CrawlTime = item.CrawlTime;
            SizeBytes = (long)Math.Round(item.SizeKB * 1024);
            SizeKB = item.SizeKB;
        }

        public ManualCrawlProgressItem Copy()
        {
            return new ManualCrawlProgressItem
            {
                Url = Url,
                ParentUrl = ParentUrl,
                Depth = Depth,
                Title = Title,
                StatusCode = StatusCode,
                ResponseTimeMilliseconds = ResponseTimeMilliseconds,
                CrawlDurationMilliseconds = CrawlDurationMilliseconds,
                CrawlTime = CrawlTime,
                SizeBytes = SizeBytes,
                SizeKB = SizeKB,
                SavedHtmlPath = SavedHtmlPath
            };
        }
    }
}

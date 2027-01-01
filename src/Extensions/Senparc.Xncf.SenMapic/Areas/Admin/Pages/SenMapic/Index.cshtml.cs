using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Hosting;
using Senparc.Xncf.SenMapic;
using Senparc.Ncf.Service;
using Senparc.Xncf.SenMapic.Domain.Services;
using Senparc.Xncf.SenMapic.Domain.SiteMap;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace Senparc.Xncf.SenMapic.Areas.Admin.Pages.SenMapic
{
    public class IndexModel : Senparc.Ncf.AreaBase.Admin.AdminXncfModulePageModelBase
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly IWebHostEnvironment _environment;
        private readonly SenMapicTaskService _taskService;

        public IndexModel(
            Lazy<XncfModuleService> xncfModuleService,
            IServiceProvider serviceProvider,
            IWebHostEnvironment environment,
            SenMapicTaskService taskService) : base(xncfModuleService)
        {
            _serviceProvider = serviceProvider;
            _environment = environment;
            _taskService = taskService;
        }

        public void OnGet()
        {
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

            var runId = Guid.NewGuid().ToString("N");
            var saveDirectory = Path.Combine(_environment.ContentRootPath, "App_Data", "SenMapic", "ManualCrawls", runId);
            var savedHtmlPaths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            SenMapicTask task = null;
            var stopwatch = Stopwatch.StartNew();

            try
            {
                if (request.SaveTask)
                {
                    task = await _taskService.CreateTaskAsync(
                        request.Name.Trim(),
                        startUri.AbsoluteUri,
                        request.MaxThread,
                        request.MaxBuildMinutes,
                        request.MaxDeep,
                        request.MaxPageCount,
                        startImmediately: false);
                    await _taskService.BeginManualTaskAsync(task);
                }

                var engine = new SenMapicEngine(
                    serviceProvider: _serviceProvider,
                    urls: new[] { startUri.AbsoluteUri },
                    maxThread: request.MaxThread,
                    maxBuildMinutesForSingleSite: request.MaxBuildMinutes,
                    maxDeep: request.MaxDeep,
                    maxPageCount: request.MaxPageCount);
                var results = await System.Threading.Tasks.Task.Run(engine.Build);

                if (request.SaveHtml)
                {
                    Directory.CreateDirectory(saveDirectory);
                    foreach (var item in results.Values.Where(item => !string.IsNullOrEmpty(item.Html)))
                    {
                        var fileName = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(item.Url))).ToLowerInvariant() + ".html";
                        await System.IO.File.WriteAllTextAsync(
                            Path.Combine(saveDirectory, fileName),
                            item.Html,
                            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
                        savedHtmlPaths[item.Url] = Path.Combine("App_Data", "SenMapic", "ManualCrawls", runId, fileName)
                            .Replace(Path.DirectorySeparatorChar, '/');
                    }
                }

                stopwatch.Stop();
                if (task != null)
                {
                    await _taskService.CompleteManualTaskAsync(task, results);
                }

                var items = results.Values
                    .OrderBy(item => item.Deep)
                    .ThenBy(item => item.Url, StringComparer.OrdinalIgnoreCase)
                    .Select(item => new
                    {
                        url = item.Url,
                        parentUrl = item.ParentUrl,
                        depth = item.Deep,
                        title = item.Title,
                        statusCode = item.Result,
                        responseTimeMilliseconds = item.ResponseMillionSeconds,
                        crawlDurationMilliseconds = item.CrawlDurationMilliseconds,
                        crawlTime = item.CrawlTime,
                        sizeBytes = (long)Math.Round(item.SizeKB * 1024),
                        sizeKB = item.SizeKB,
                        savedHtmlPath = savedHtmlPaths.TryGetValue(item.Url, out var path) ? path : null
                    })
                    .ToList();

                return new JsonResult(new
                {
                    success = true,
                    taskId = task?.Id,
                    elapsedMilliseconds = stopwatch.ElapsedMilliseconds,
                    savedHtmlDirectory = request.SaveHtml
                        ? Path.Combine("App_Data", "SenMapic", "ManualCrawls", runId).Replace(Path.DirectorySeparatorChar, '/')
                        : null,
                    items
                });
            }
            catch (Exception exception)
            {
                stopwatch.Stop();
                if (task != null)
                {
                    await _taskService.FailManualTaskAsync(task, exception.Message);
                }
                return StatusCode(500, new { message = exception.Message });
            }
        }
    }

    public class ManualCrawlRequest
    {
        public string Name { get; set; }
        public string StartUrl { get; set; }
        public int MaxThread { get; set; } = 2;
        public int MaxBuildMinutes { get; set; } = 5;
        public int MaxDeep { get; set; } = 2;
        public int MaxPageCount { get; set; } = 20;
        public bool SaveTask { get; set; }
        public bool SaveHtml { get; set; }
    }
}

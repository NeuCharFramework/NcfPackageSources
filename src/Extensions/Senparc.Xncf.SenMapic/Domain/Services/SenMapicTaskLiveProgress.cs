/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: SenMapicTaskLiveProgress.cs
    File description: In-memory live progress for active crawl tasks

    Created by: Senparc - 20270102

    Modified by: Senparc - 20270102
    Change description: Connect live progress snapshots to crawl lifecycle controls.

----------------------------------------------------------------*/

using Senparc.Xncf.SenMapic.Domain.SiteMap;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace Senparc.Xncf.SenMapic.Domain.Services
{
    public static class SenMapicTaskLiveProgressStore
    {
        private static readonly ConcurrentDictionary<int, SenMapicTaskLiveProgress> ProgressByTaskId = new();

        public static SenMapicTaskLiveProgress Start(int taskId, SenMapicEngine engine)
        {
            var progress = new SenMapicTaskLiveProgress(engine);
            if (!ProgressByTaskId.TryAdd(taskId, progress))
            {
                throw new InvalidOperationException($"Live progress for SenMapic task {taskId} is already registered.");
            }

            return progress;
        }

        public static bool TryGet(int taskId, out SenMapicTaskLiveProgress progress)
        {
            return ProgressByTaskId.TryGetValue(taskId, out progress);
        }

        public static void Remove(int taskId)
        {
            ProgressByTaskId.TryRemove(taskId, out _);
        }

        public static bool Pause(int taskId)
        {
            return ProgressByTaskId.TryGetValue(taskId, out var progress) && progress.Pause();
        }

        public static bool Resume(int taskId)
        {
            return ProgressByTaskId.TryGetValue(taskId, out var progress) && progress.Resume();
        }

        public static bool Stop(int taskId)
        {
            return ProgressByTaskId.TryGetValue(taskId, out var progress) && progress.Stop();
        }
    }

    public sealed class SenMapicTaskLiveProgress
    {
        private readonly object _sync = new();
        private readonly Dictionary<string, SenMapicTaskLiveProgressItem> _items = new(StringComparer.OrdinalIgnoreCase);
        private readonly Stopwatch _stopwatch = Stopwatch.StartNew();
        private readonly SenMapicEngine _engine;

        public SenMapicTaskLiveProgress(SenMapicEngine engine)
        {
            _engine = engine;
        }

        public int Count
        {
            get
            {
                lock (_sync)
                {
                    return _items.Count;
                }
            }
        }

        public bool IsPaused => _engine.IsPaused;
        public bool IsStopping => _engine.IsStopRequested;

        public bool Pause()
        {
            if (IsStopping)
            {
                return false;
            }

            _engine.Pause();
            return true;
        }

        public bool Resume()
        {
            if (IsStopping)
            {
                return false;
            }

            _engine.Resume();
            return true;
        }

        public bool Stop()
        {
            _engine.Stop();
            return true;
        }

        public void AddItem(UrlData item)
        {
            lock (_sync)
            {
                _items[item.Url] = new SenMapicTaskLiveProgressItem(item);
            }
        }

        public object ToResponse()
        {
            lock (_sync)
            {
                return new
                {
                    elapsedMilliseconds = _stopwatch.ElapsedMilliseconds,
                    isPaused = IsPaused,
                    isStopping = IsStopping,
                    items = _items.Values
                        .OrderBy(item => item.Depth)
                        .ThenBy(item => item.Url, StringComparer.OrdinalIgnoreCase)
                        .Select(item => item.Copy())
                        .ToList()
                };
            }
        }
    }

    public sealed class SenMapicTaskLiveProgressItem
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

        public SenMapicTaskLiveProgressItem(UrlData item)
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
        }

        public SenMapicTaskLiveProgressItem Copy()
        {
            return new SenMapicTaskLiveProgressItem
            {
                Url = Url,
                ParentUrl = ParentUrl,
                Depth = Depth,
                Title = Title,
                StatusCode = StatusCode,
                ResponseTimeMilliseconds = ResponseTimeMilliseconds,
                CrawlDurationMilliseconds = CrawlDurationMilliseconds,
                CrawlTime = CrawlTime,
                SizeBytes = SizeBytes
            };
        }

        private SenMapicTaskLiveProgressItem()
        {
        }
    }
}

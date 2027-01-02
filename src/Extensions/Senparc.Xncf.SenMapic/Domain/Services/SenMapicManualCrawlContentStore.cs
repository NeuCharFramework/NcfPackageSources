/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: SenMapicManualCrawlContentStore.cs
    File description: Holds bounded, owner-scoped manual crawl text for Chat analysis.

    Created by: Senparc - 20270102

----------------------------------------------------------------*/

using Senparc.Xncf.SenMapic.Domain.SiteMap;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

namespace Senparc.Xncf.SenMapic.Domain.Services
{
    public static class SenMapicManualCrawlContentStore
    {
        private const int MaxStoredCharactersPerRun = 2_000_000;
        private const int MaxStoredCharactersPerPage = 12_000;
        private static readonly TimeSpan RunExpiration = TimeSpan.FromHours(1);
        private static readonly ConcurrentDictionary<string, ManualCrawlContent> Runs = new(StringComparer.Ordinal);

        public static void Start(string runId, int ownerId)
        {
            if (string.IsNullOrWhiteSpace(runId) || ownerId <= 0)
            {
                throw new ArgumentException("A manual crawl run requires a valid run ID and administrator.");
            }

            RemoveExpiredRuns();
            if (!Runs.TryAdd(runId, new ManualCrawlContent(ownerId)))
            {
                throw new InvalidOperationException($"Manual crawl content for run '{runId}' already exists.");
            }
        }

        public static void AddItem(string runId, UrlData item)
        {
            if (item == null || !Runs.TryGetValue(runId, out var run))
            {
                return;
            }

            var text = SenMapicContentCompressor.ExtractPageText(item.Html);
            if (text.Length > MaxStoredCharactersPerPage)
            {
                text = text[..MaxStoredCharactersPerPage];
            }

            run.Add(new SenMapicContentSource
            {
                Url = item.Url,
                Title = item.Title,
                Markdown = text,
                StatusCode = item.Result
            });
        }

        public static bool TryGetPages(string runId, int ownerId, out IReadOnlyList<SenMapicContentSource> pages)
        {
            RemoveExpiredRuns();
            if (Runs.TryGetValue(runId ?? string.Empty, out var run)
                && run.OwnerId == ownerId
                && run.IsCompleted)
            {
                pages = run.GetPages();
                return true;
            }

            pages = Array.Empty<SenMapicContentSource>();
            return false;
        }

        public static IReadOnlyList<(string RunId, DateTime CreatedAtUtc)> GetCompletedOptions(
            int ownerId,
            string query,
            int limit)
        {
            RemoveExpiredRuns();
            return Runs
                .Where(pair => pair.Value.OwnerId == ownerId
                    && pair.Value.IsCompleted
                    && (string.IsNullOrWhiteSpace(query)
                        || pair.Key.Contains(query, StringComparison.OrdinalIgnoreCase)
                        || pair.Value.ContainsQuery(query)))
                .OrderByDescending(pair => pair.Value.CreatedAtUtc)
                .Take(Math.Clamp(limit, 1, 100))
                .Select(pair => (pair.Key, pair.Value.CreatedAtUtc))
                .ToArray();
        }

        public static void Complete(string runId)
        {
            if (Runs.TryGetValue(runId ?? string.Empty, out var run))
            {
                run.Complete();
            }
        }

        public static void Remove(string runId)
        {
            Runs.TryRemove(runId ?? string.Empty, out _);
        }

        private static void RemoveExpiredRuns()
        {
            var expiredBeforeUtc = DateTime.UtcNow - RunExpiration;
            foreach (var pair in Runs)
            {
                if (pair.Value.CreatedAtUtc <= expiredBeforeUtc)
                {
                    Runs.TryRemove(pair.Key, out _);
                }
            }
        }

        private sealed class ManualCrawlContent(int ownerId)
        {
            private readonly object _sync = new();
            private readonly List<SenMapicContentSource> _pages = new();
            private int _storedCharacters;

            public int OwnerId { get; } = ownerId;
            public DateTime CreatedAtUtc { get; } = DateTime.UtcNow;
            public bool IsCompleted { get; private set; }

            public void Add(SenMapicContentSource page)
            {
                lock (_sync)
                {
                    if (_storedCharacters >= MaxStoredCharactersPerRun)
                    {
                        return;
                    }

                    var textLimit = Math.Min(
                        page.Markdown?.Length ?? 0,
                        MaxStoredCharactersPerRun - _storedCharacters);
                    var compactPage = new SenMapicContentSource
                    {
                        Url = page.Url,
                        Title = page.Title,
                        Markdown = page.Markdown?[..textLimit],
                        StatusCode = page.StatusCode
                    };
                    _storedCharacters += compactPage.Markdown?.Length ?? 0;
                    _pages.Add(compactPage);
                }
            }

            public void Complete()
            {
                lock (_sync)
                {
                    IsCompleted = true;
                }
            }

            public bool ContainsQuery(string query)
            {
                lock (_sync)
                {
                    return _pages.Any(page => page.Url.Contains(query, StringComparison.OrdinalIgnoreCase)
                        || page.Title?.Contains(query, StringComparison.OrdinalIgnoreCase) == true);
                }
            }

            public IReadOnlyList<SenMapicContentSource> GetPages()
            {
                lock (_sync)
                {
                    return _pages.ToArray();
                }
            }
        }
    }
}

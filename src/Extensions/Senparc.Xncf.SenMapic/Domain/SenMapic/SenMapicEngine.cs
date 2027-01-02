/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: SenMapicEngine.cs
    File description: SenMapicEngine related implementation

    Created by: Senparc - 20250113

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261119
    Change description: v0.4.13 Updated module behavior, localization metadata, and English source comments

    Modified by: Senparc - 20261124
    Change description: v0.4.13 Integrated localization, tooling, and runtime improvements across the module.

    Modified by: Senparc - 20261127
    Change description: v0.4.13.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20270102
    Change description: v1.0.2-preview.7 Add a module dashboard and make saved crawl-task management and details usable.

    Modified by: Senparc - 20270102
    Change description: Make crawl result collection thread-safe and wait for every queued request.

    Modified by: Senparc - 20270102
    Change description: Bound response-body reads and add cancellable crawl scheduling controls.

----------------------------------------------------------------*/

using System.Collections.Concurrent;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Net;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.SenMapic.Domain.SiteMap
{
    using System.Threading;
    using System.Threading.Tasks;
    using Senparc.CO2NET.Extensions;
    using Senparc.CO2NET.Trace;

    public partial class SenMapicEngine
    {
        private static string _version = "1.7.0.0";
        /// <summary>
        /// SenMapicEngineversion
        /// </summary>
        public static string Version
        {
            get
            {
                if (_version == null)
                {

                }
                return _version;
            }
        }

        private const string charSetPttern = @"(?i)\bcharset=(?<charset>[-a-zA-Z_0-9]+)";
        private const string urlPattern = "<a[^>]+href=(['\"]{0,1})([^'\"#>\\s\\(\\)]+)(?=['\"#>]{1}).*?>(.*?)</a>";
        private int _maxThread = 2;
        private readonly int _maxTimeoutTimes = 10;
        private readonly int _pageRequestTimeoutMillionSeconds = 1000 * 20;
        private readonly IServiceProvider _serviceProvider;
        private int _maxBuildMinutesForSingleSite = 10;

        private IEnumerable<string> _urls;
        private string _currentUrl;
        private string _currentOriginalFullDomain;
        private string _currentDomain;
        private string _currentProtocol;
        private int _currentPageCount;
        private ConcurrentDictionary<string, AvailableUrl> _currentAvaliableUrlTemp;
        private ConcurrentDictionary<string, UrlData> _currentUrls;
        private int _maxDeep = 5;
        private int _maxPageCount = 500;
        private List<UrlPathCollection> _urlPath;//path
        private int _requestPageCount = 0;
        private int _currentRequestReservationCount;
        private long _requestPageTicks = 0;
        private readonly CancellationTokenSource _stopCancellation = new();
        private readonly ManualResetEventSlim _resumeSignal = new(initialState: true);
        private int _stopRequested;

        public bool IsPaused => !_resumeSignal.IsSet && !IsStopRequested;
        public bool IsStopRequested => Volatile.Read(ref _stopRequested) != 0;

        public IEnumerable<string> TotalDomains { get { return _urls; } }
        public Dictionary<string, UrlData> TotalUrls { get; private set; }
        public event Action<UrlData> UrlCrawled;
        public double TotalPageSizeKB { get; private set; }
        public DateTime? UpdateDate { get; set; }
        public string Priority { get; set; }
        public string Changefreq { get; set; }
        public DateTime CurrentSiteStartTime { get; private set; }
        public int MaxBuildMinutesForSingleSite { get { return this._maxBuildMinutesForSingleSite; } set { this._maxBuildMinutesForSingleSite = value; } }

        public bool ReachMaxPages { get; private set; }
        public int MaxDeep { get { return _maxDeep; } set { _maxDeep = value; } }
        public int MaxPageCount { get { return _maxPageCount; } set { _maxPageCount = value; } }
        public TimeSpan AverageRequestTime { get { return TimeSpan.FromTicks(_requestPageCount == 0 ? 0 : (_requestPageTicks / _requestPageCount)); } }
        public List<FilterOmitWord> FilterOmitWords;
        //public Dictionary<string,Dictionary<string,UrlData>> TotalUrlDataCollection { get; set; }


        /// <summary>
        /// Initializes a sitemap crawler with target sites, concurrency and crawl-depth limits,
        /// sitemap metadata, and optional URL omission rules.
        /// </summary>
        /// <param name="serviceProvider">The service provider used by crawler support services.</param>
        /// <param name="urls">The root URLs to crawl.</param>
        /// <param name="maxThread">The requested concurrency limit, accepted only within the supported range.</param>
        /// <param name="maxBuildMinutesForSingleSite">The maximum duration allowed for one site.</param>
        /// <param name="priority">The sitemap priority metadata value.</param>
        /// <param name="changefreq">The sitemap change-frequency metadata value.</param>
        /// <param name="updateDate">The optional sitemap update date.</param>
        /// <param name="maxDeep">The maximum link depth.</param>
        /// <param name="maxPageCount">The maximum number of page requests.</param>
        /// <param name="filterOmitWords">Raw URL omission expressions.</param>
        public SenMapicEngine(IServiceProvider serviceProvider, IEnumerable<string> urls, int maxThread=4, int maxBuildMinutesForSingleSite=10, string priority=null, string changefreq=null, DateTime? updateDate=null, int maxDeep=5, int maxPageCount=500, List<string> filterOmitWords=null)
        {
            this._serviceProvider = serviceProvider;
            if (changefreq != null && priority != "none")
            {
                Priority = priority;
            }
            if (changefreq != null && changefreq != "none")
            {
                Changefreq = changefreq;
            }
            if (updateDate != null)
            {
                UpdateDate = updateDate;
            }

            if (maxThread > 0 && maxThread <= 20)
            {
                _maxThread = maxThread;
            }

            if (maxDeep >= 0)
            {
                MaxDeep = maxDeep;
            }

            if (maxPageCount > 0)
            {
                MaxPageCount = maxPageCount;
            }

            _currentAvaliableUrlTemp = new ConcurrentDictionary<string, AvailableUrl>(StringComparer.OrdinalIgnoreCase);
            _currentUrls = new ConcurrentDictionary<string, UrlData>(StringComparer.OrdinalIgnoreCase);
            _urlPath = new List<UrlPathCollection>();
            TotalUrls = new Dictionary<string, UrlData>(StringComparer.OrdinalIgnoreCase);
            FilterOmitWords = this.GetFilterOmitWords(filterOmitWords == null ? new List<string>() : filterOmitWords);
            //TotalUrlDataCollection = new Dictionary<string, Dictionary<string, UrlData>>();
            _urls = urls.Distinct();
            MaxBuildMinutesForSingleSite = maxBuildMinutesForSingleSite;
        }

        public void Pause()
        {
            if (!IsStopRequested)
            {
                _resumeSignal.Reset();
            }
        }

        public void Resume()
        {
            _resumeSignal.Set();
        }

        public void Stop()
        {
            Interlocked.Exchange(ref _stopRequested, 1);
            _resumeSignal.Set();
            _stopCancellation.Cancel();
        }

        private bool WaitUntilResumed()
        {
            while (!IsStopRequested)
            {
                if (_resumeSignal.Wait(TimeSpan.FromMilliseconds(250)))
                {
                    return !IsStopRequested;
                }
            }

            return false;
        }

        /// <summary>
        /// Crawls each configured root URL and merges the collected page records into
        /// <see cref="TotalUrls"/> until depth, page-count, or time limits are reached.
        /// </summary>
        /// <returns>The collected URL data keyed by normalized URL.</returns>
        /// <exception cref="Exception">Propagates a site-crawl failure after logging the failing root URL.</exception>
        public Dictionary<string, UrlData> Build()
        {
            // System.Web.HttpContext.Current.Response.Write(this.GetDomain(url));

            foreach (var url in _urls)
            {
                if (IsStopRequested)
                {
                    break;
                }

                try
                {
                    DateTime dt1 = DateTime.Now;
                    _currentUrl = url;
                    if (!_currentUrl.EndsWith("/"))
                    {
                        _currentUrl += "/";
                    }
                    _currentDomain = this.GetDomain(_currentUrl);



                    if (string.IsNullOrEmpty(_currentDomain))
                    {
                        throw new Exception("Please provide a valid URL.");
                    }
                    _currentProtocol = this.GetProtocol(_currentUrl);
                    _currentOriginalFullDomain = this.GetFullDomain(_currentUrl);
                    _currentPageCount = 0;
                    _currentRequestReservationCount = 0;

                    _currentAvaliableUrlTemp = new ConcurrentDictionary<string, AvailableUrl>(StringComparer.OrdinalIgnoreCase);
                    _currentUrls = new ConcurrentDictionary<string, UrlData>(StringComparer.OrdinalIgnoreCase);
                    ResetUrlPath(_currentUrl);
                    CurrentSiteStartTime = DateTime.Now;



                    this.SearchWebSite(_currentUrl);//startcollect（coremethod）


                    foreach (var item in _currentUrls.Take(MaxPageCount).ToList())
                    {
                        if (!TotalUrls.ContainsKey(item.Key))
                        {
                            TotalUrls.Add(item.Key, item.Value);
                        }
                    }

                    DateTime dt2 = DateTime.Now;
                    TimeSpan ts = dt2 - dt1;

                    SenparcTrace.SendCustomLog("SiteMap", $"Sitemap generated: {this._currentUrl}; pages collected: {this._currentUrls.Count}; total time: {ts.TotalMilliseconds:###,###} ms; average: {(this._currentUrls.Count > 0 ? (ts.TotalMilliseconds / this._currentUrls.Count).ToString("###,###") : "0")} ms.");
                }
                catch (Exception e)
                {
                    var ex = new Exception($"Sitemap generation failed. URL: {this._currentUrl}", e);
                    SenparcTrace.BaseExceptionLog(ex);
                    throw;
                }
            }

            //ReachMaxPages = TotalUrls.Count >= this._maxPageCount;


            //BuildSiteMapXML();
            //return root;

            return TotalUrls;

            //}
            //catch(Exception e) {

            //    return null;
            //}
        }


        /// <summary>
        /// Schedules crawl work layer by layer beginning at the supplied home URL and stops
        /// when depth, page, or build-stop conditions are met.
        /// </summary>
        /// <param name="homeUrl">The normalized root URL of the current site.</param>
        private void SearchWebSite(string homeUrl)
        {
            homeUrl = this.RemoveUrlEndingSlash(homeUrl);
            this._currentAvaliableUrlTemp.TryAdd(homeUrl, new AvailableUrl(homeUrl, "", 0, "",AvailableUrlStatus.UnStart));

            for (int deep = 0; deep <= this._maxDeep; deep++)
            {
                if (this._currentUrls.Count >= this._maxPageCount || IsStopRequested)
                {
                    break;
                }

                var thisLayerUrls = this._currentAvaliableUrlTemp.Where(z => z.Value.Deep == deep && z.Value.Status == AvailableUrlStatus.UnStart).Select(z => z.Value.Url).ToList();
                if (thisLayerUrls.Count == 0)
                {
                    break;
                }

                for (var index = 0; index < thisLayerUrls.Count; index += _maxThread)
                {
                    if (!WaitUntilResumed() || this._currentUrls.Count >= this._maxPageCount)
                    {
                        break;
                    }

                    var batch = thisLayerUrls
                        .Skip(index)
                        .Take(_maxThread)
                        .Select(url => CrawlUrlEventHandler(url, deep))
                        .ToArray();
                    if (batch.Length > 0)
                    {
                        Task.WhenAll(batch).GetAwaiter().GetResult();
                    }
                    if (IsStopRequested)
                    {
                        break;
                    }
                }
            }
        }

        /// <summary>
        /// Processes one queued crawl URL, updates crawl counters, and records its result
        /// in the current site's URL collections.
        /// </summary>
        /// <param name="url">The queued URL object supplied by the thread-pool callback.</param>
        private async Task CrawlUrlEventHandler(string url, int deep)
        {
            //bool threadStarted = false;
            string synDataID = Guid.NewGuid().ToString();
            try
            {
                if (!WaitUntilResumed())
                {
                    return;
                }

                string avaliableUrl = url;
                AvailableUrl currentAvaliableUrl = this._currentAvaliableUrlTemp[avaliableUrl];

                string parentUrl = currentAvaliableUrl.ParentUrl;

                try
                {
                    SenMapicSynData synData = SenMapicSynData.Instance;
                    synData.CurrentCrawlingUrlList[synDataID] = currentAvaliableUrl;
                }
                catch (Exception e)
                {
                    var ex = new Exception($"CurrentCrawlingUrlList failed. URL: {url}", e);
                    SenparcTrace.BaseExceptionLog(ex);
                }
                UrlData urlData;
                try
                {
                    currentAvaliableUrl.StartBuildTime = DateTime.Now;
                    urlData = await this.CrawlUrl(avaliableUrl, parentUrl, deep, false, currentAvaliableUrl.LinkText);
                }
                catch (OperationCanceledException) when (IsStopRequested)
                {
                    return;
                }
                catch (Exception e)
                {
                    var ex = new Exception($"Sitemap failed. Current URL: {avaliableUrl}; parent URL: {parentUrl}", e);
                    SenparcTrace.BaseExceptionLog(ex);
                    urlData = new UrlData(avaliableUrl, -1, "", "", -1, 0.00, parentUrl, currentAvaliableUrl.LinkText);
                }

                this._currentAvaliableUrlTemp[avaliableUrl].Status = AvailableUrlStatus.Finished;
                if (urlData == null /*|| urlData.Html.IsNullOrEmpty()*/)
                {
                    return;
                }

                urlData.ParentUrl = parentUrl;

                if (this._currentUrls.TryAdd(urlData.Url, urlData))
                {
                    UrlCrawled?.Invoke(urlData);
                }

                if (!urlData.Url.IsNullOrEmpty() && urlData.Url != avaliableUrl)
                {
                    avaliableUrl = urlData.Url;
                }

                #region Legacy section
                if (deep < this._maxDeep)
                {

                    MatchCollection aTags = Regex.Matches(urlData.Html, urlPattern);
                    //TODO: Distinct aTags
                    foreach (Match tag in aTags)
                    {
                        string newUrl = tag.Groups[2].Value;
                        string linkText = tag.Groups[4].Value;
                        newUrl = GetFullUrl(newUrl, avaliableUrl);
                        if (!newUrl.IsNullOrEmpty())
                        {

                            this._currentAvaliableUrlTemp.TryAdd(newUrl, new AvailableUrl(newUrl, urlData.Url/*currentUrl*/, deep + 1, linkText, AvailableUrlStatus.UnStart));
                        }
                        else
                        {

                        }
                    }
                }
                #endregion
            }
            catch (Exception e)
            {
                var ex = new Exception($"URL: {url}. Error: {e.Message}", e);
                SenparcTrace.BaseExceptionLog(ex);
            }
            finally
            {
                //_semaphorePool.Release();


                //if (threadStarted)
                SenMapicSynData synData = SenMapicSynData.Instance;
                synData.CurrentCrawlingUrlList.Remove(synDataID);
                //allDoneSL.Set();

            }
        }
    }
}

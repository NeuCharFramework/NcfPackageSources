/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: SenMapicEngineExtension.cs
    File description: SenMapicEngineExtension related implementation

    Created by: Senparc - 20250113

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20260729
    Change description: v0.3.1-preview3 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.4.13 Updated module behavior, localization metadata, and English source comments

    Modified by: Senparc - 20261124
    Change description: v0.4.13 Integrated localization, tooling, and runtime improvements across the module.

    Modified by: Senparc - 20270102
    Change description: v1.0.2-preview.7 Add a module dashboard and make saved crawl-task management and details usable.

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Net;

namespace Senparc.Xncf.SenMapic.Domain.SiteMap
{
    using Senparc.CO2NET.Extensions;
    using Senparc.CO2NET.Trace;
    using System.Diagnostics;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;

    public partial class SenMapicEngine
    {
        /// <summary>
        /// Initializes the per-depth URL-path collection used while resolving relative links.
        /// </summary>
        /// <param name="rootDomain">The normalized root URL assigned to depth zero.</param>
        private void ResetUrlPath(string rootDomain)
        {
            _urlPath.Clear();
            _urlPath.Add(new UrlPathCollection(rootDomain, 0, new List<string>()));
            for (int i = 1; i <= _maxDeep; i++)
            {
                _urlPath.Add(new UrlPathCollection(null, i, new List<string>()));
            }
        }

        /// <summary>
        /// Extracts the scheme and authority portion of an absolute HTTP(S) URL.
        /// </summary>
        /// <param name="url">The URL to inspect.</param>
        /// <returns>The full scheme/authority prefix, or <see langword="null"/> when no match exists.</returns>
        private string GetFullDomain(string url)
        {
            var reg = Regex.Match(url, "(^http(s)?://[^/]+)", RegexOptions.IgnoreCase);
            if (reg.Success)
            {
                return reg.Value;
            }
            return null;
        }

        /// <summary>
        /// Extracts the authority portion of an absolute HTTP(S) URL without its scheme.
        /// </summary>
        /// <param name="url">The URL to inspect.</param>
        /// <returns>The host portion, or <see langword="null"/> when no match exists.</returns>
        private string GetDomain(string url)
        {
            var reg = Regex.Match(url, "(?<=http(s)?://)([^/]+)", RegexOptions.IgnoreCase);
            if (reg.Success)
            {
                return reg.Value;
            }
            return null;
        }

        /// <summary>
        /// Extracts the lowercase HTTP or HTTPS scheme from a URL.
        /// </summary>
        /// <param name="url">The URL to inspect.</param>
        /// <returns>The scheme text, or <see langword="null"/> when no HTTP(S) scheme is found.</returns>
        private string GetProtocol(string url)
        {
            var reg = Regex.Match(url.ToLower(), "(http(s)?)(?=://)");
            if (reg.Success)
            {
                return reg.Value;
            }
            return null;
        }

        /// <summary>
        /// Removes trailing slashes from a URL while preserving null, root, and parent-relative forms.
        /// </summary>
        /// <param name="url">The URL or path to normalize.</param>
        /// <returns>The URL without redundant trailing slashes.</returns>
        private string RemoveUrlEndingSlash(string url)
        {
            if (url == null || url.EndsWith("../") || url == "/" || !url.EndsWith("/"))
            {
                return url;
            }
            else
            {
                while (url.EndsWith("/"))
                {
                    url = url.Substring(0, url.Length - 1);
                }
                return url;
            }
        }

        /// <summary>
        /// Removes leading slashes from a URL path while preserving null and root forms.
        /// </summary>
        /// <param name="url">The URL or path to normalize.</param>
        /// <returns>The URL path without leading slashes.</returns>
        private string RemoveUrlBeginingSlash(string url)
        {
            if (url == null || url == "/" || !url.StartsWith("/"))
            {
                return url;
            }
            else
            {
                while (url.StartsWith("/"))
                {
                    url = url.Substring(1, url.Length - 1);
                }
                return url;
            }
        }

        /// <summary>
        /// Resolves a candidate link against its parent URL, rejects unsupported schemes and
        /// non-local domains, and normalizes parent-directory traversal.
        /// </summary>
        /// <param name="url">The candidate absolute or relative link.</param>
        /// <param name="parentUrl">The page URL from which a relative link is resolved.</param>
        /// <returns>A normalized crawlable URL, or <see langword="null"/> when the link is not crawlable.</returns>
        /// <exception cref="Exception">Propagates unexpected URL-resolution failures after logging them.</exception>
        public string GetFullUrl(string url, string parentUrl)
        {
            string newUrl = null;
            try
            {
                newUrl = this.RemoveUrlEndingSlash(url);


                if (newUrl.StartsWith("mailto:")
                        || newUrl.StartsWith("javascript:")
                        || newUrl.StartsWith("ftp://")
                        || newUrl.StartsWith("skype:")
                        || newUrl.StartsWith("callto:")
                        || newUrl.StartsWith("tencent:")
                        || newUrl.StartsWith("msnim:")
                        || newUrl.StartsWith("file:")
                        || newUrl.StartsWith("ymsgr:")
                        || newUrl.StartsWith("\\")
                        || newUrl.StartsWith("+")
                        || (!newUrl.Contains("?") && (this.EndWithAny(newUrl, new[] { ".js", ".mp3", ".chm", ".wmv", ".flv", ".zip", ".rar", ".jpg", ".gif", ".bmp", ".png" })))
                        //|| newUrl.EndsWith(".mp3")
                        //|| newUrl.EndsWith(".chm")
                        //|| newUrl.EndsWith(".wmv")
                        //|| newUrl.EndsWith(".flv")
                        //|| newUrl.EndsWith(".zip")
                        //|| newUrl.EndsWith(".rar")
                        )
                {
                    return null;
                }

                string tempFullUrl;

                if (Regex.IsMatch(newUrl.ToUpper(), "^HTTP(S){0,1}://", RegexOptions.IgnoreCase))
                {
                    if (!IsAvailableUrl(newUrl))
                    {
                        return null;
                    }

                    string newUrlDomain = GetDomain(newUrl);
                    if (newUrlDomain == null || !_currentDomain.ToUpper().Contains(newUrlDomain.ToUpper()))
                    {
                        return null;
                    }



                    //if (!topDomain.Contains("."))
                    //{

                    //}

                    //{

                    //}

                    //if (!parentUrl.IsNullOrEmpty() && newUrlDomain.ToUpper() != _currentDomain.ToUpper())
                    //{

                    //}

                    tempFullUrl = newUrl;
                }
                else
                {
                    tempFullUrl = parentUrl;

                    string parentFullDomain = GetFullDomain(parentUrl);


                    if (newUrl.StartsWith("/"))
                    {
                        tempFullUrl = parentFullDomain + newUrl;
                    }
                    else if (newUrl.StartsWith("?"))
                    {
                        if (tempFullUrl.Contains("?"))
                        {
                            tempFullUrl = tempFullUrl.Substring(0, tempFullUrl.IndexOf("?")) + newUrl;
                        }
                        else
                        {
                            tempFullUrl += newUrl;
                        }
                    }
                    else
                    {
                        if (parentUrl.EndsWith("/"))
                        {
                            tempFullUrl += newUrl;
                        }
                        else
                        {
                            if (Regex.IsMatch(tempFullUrl.ToUpper(), @"^HTTP(S)?://", RegexOptions.IgnoreCase) && tempFullUrl.LastIndexOf("/") <= 7)
                            {

                                tempFullUrl += "/";
                            }
                            tempFullUrl = tempFullUrl.Substring(0, tempFullUrl.LastIndexOf("/")) + "/" + newUrl;
                        }
                    }


                    if (tempFullUrl.Contains("/../"))//ornewUrl.Contains("../")
                    {
                        if (_currentPageCount > 0 && _currentUrl.ToUpper().StartsWith(newUrl.ToUpper()))
                        {
                            return null;
                        }

                        int domainLength = _currentOriginalFullDomain.Length;
                        while (tempFullUrl.Contains("/../"))
                        {
                            int indexOfParentMark = tempFullUrl.IndexOf("/../");
                            string parentUrlPath;
                            if (indexOfParentMark <= domainLength)
                            {
                                parentUrlPath = _currentOriginalFullDomain;
                            }
                            else
                            {
                                int indexOfParentLevel = tempFullUrl.Substring(0, indexOfParentMark).LastIndexOf("/");
                                parentUrlPath = tempFullUrl.Substring(0, indexOfParentLevel);
                            }

                            string afterPath = tempFullUrl.Substring(indexOfParentMark + 4, tempFullUrl.Length - indexOfParentMark - 4);
                            tempFullUrl = parentUrlPath + "/" + afterPath;
                        }

                        if (!tempFullUrl.ToUpper().StartsWith(_currentProtocol.ToUpper() + "://" + _currentDomain.ToUpper()))
                        {
                            return null;
                        }
                        newUrl = tempFullUrl;
                    }
                }

                return this.RemoveUrlEndingSlash(tempFullUrl);
            }
            catch (Exception e)
            {
                var ex = new Exception($"GetFullUrl failed internally. URL: {url}, new URL: {newUrl}", e);
                SenparcTrace.BaseExceptionLog(ex);
                throw;
            }
        }



        /// <summary>
        /// Crawls one URL through the engine's request and extraction pipeline.
        /// </summary>
        /// <param name="url">The initial URL to crawl.</param>
        /// <returns>A task whose result contains the extracted URL data, or <see langword="null"/> when the URL is rejected.</returns>
        public async Task<UrlData> CrawSingleUrl(string url)
        {
            if (string.IsNullOrEmpty(_currentDomain))
            {
                _currentDomain = this.GetDomain(url);
            }
            return await CrawlUrl(url, null, 0, true, null);
        }

        /// <summary>
        /// Requests one URL, records its status/content metadata, and returns extracted text
        /// for successful text responses. The method also enforces crawl limits and timeout handling.
        /// </summary>
        /// <param name="url">The URL being crawled.</param>
        /// <param name="parentUrl">The parent page that linked to the URL.</param>
        /// <param name="deep">The current crawl depth.</param>
        /// <param name="singleUrl">Whether this is an isolated single-URL request.</param>
        /// <param name="linkText">The anchor text that led to the URL.</param>
        /// <returns>A task whose result contains URL status and extracted content metadata.</returns>
        private async Task<UrlData> CrawlUrl(string url, string parentUrl, int deep, bool singleUrl, string linkText)
        {
            var crawlStopwatch = System.Diagnostics.Stopwatch.StartNew();

            UrlData urlData = null;
            HttpResponseMessage webResponse = null;
            DateTime requestStartTime = DateTime.MinValue;
            DateTime requestEndTime = DateTime.MinValue;
            try
            {

                //if (deep > _maxDeep || _currentUrls.Count >= _maxPageCount)
                //{

                //}

                url = RemoveUrlEndingSlash(url);

                if (!this.IsAvailableUrl(url)
                    || this.ContainsFilterOmitWord(url)
                    || this._currentUrls.ContainsKey(url)
                    )
                {
                    return null;
                }

                if (!this._currentAvaliableUrlTemp.ContainsKey(url))
                {
                    this._currentAvaliableUrlTemp.Add(url, new AvailableUrl(url, parentUrl, deep, linkText, AvailableUrlStatus.Started));
                }
                else if (this._currentAvaliableUrlTemp[url].Status != AvailableUrlStatus.UnStart)
                {
                    return null;
                }

                if (!TryReservePageRequest())
                {
                    return null;
                }


                var responseResult = await RequestPage(url);
                webResponse = responseResult.response;
                requestStartTime = responseResult.requestStartTime;
                requestEndTime = responseResult.requestEndTime;

                var finalRequestUri = webResponse?.RequestMessage?.RequestUri;
                if (finalRequestUri == null || !this.IsAvailableUrl(finalRequestUri.AbsoluteUri))
                {
                    return null;
                }

                this._currentAvaliableUrlTemp[url].Status = AvailableUrlStatus.Finished;


                if (url.ToUpper() != webResponse.RequestMessage.RequestUri.AbsoluteUri.ToUpper())
                {

                    this._currentAvaliableUrlTemp[url].Url = webResponse.RequestMessage.RequestUri.AbsoluteUri;
                    url = webResponse.RequestMessage.RequestUri.AbsoluteUri;
                    if (this._currentUrls.ContainsKey(url) || this.ContainsFilterOmitWord(url))
                    {
                        return null;
                    }
                    else if (!url.IsNullOrEmpty() && !_currentDomain.ToUpper().Contains(this.GetDomain(url).ToUpper()))
                    {
                        return null;
                    }
                }

                if (webResponse.StatusCode != HttpStatusCode.OK)
                {
                    urlData = new UrlData(url, _currentDeep, "", "", (int)webResponse.StatusCode, webResponse.Content.Headers.ContentLength ?? 0, null, (int)TimeSpan.FromTicks(_requestPageTicks).TotalMilliseconds, linkText);
                    return urlData;
                }
                else if (!webResponse.Content.Headers.ContentType?.MediaType?.StartsWith("text") ?? true)
                {
                    urlData = new UrlData(url, _currentDeep, "", "", (int)webResponse.StatusCode, webResponse.Content.Headers.ContentLength ?? 0, null, linkText);
                    return urlData;
                }

                //DateTime dt1 = DateTime.Now;


                string ce = webResponse.Content.Headers.ContentEncoding.FirstOrDefault();
                Stream receiveStream = null;
                receiveStream = SenMapicUtility.GetReceiveStream(ce, webResponse);


                string contentType = webResponse.Content.Headers.ContentType?.MediaType;
                string charterSet = webResponse.Content.Headers.ContentType?.CharSet;


                charterSet = GetCharterSetFromContentType(charterSet);

                if (!contentType.ToUpper().StartsWith("TEXT/"))
                {
                    return null;
                }

                Encoding encode = GetEncodingTypeFormCharterSet(charterSet, true);
                string htmlTotal = GetTrueEncodingHtml(receiveStream, ref encode) ?? "";
                receiveStream.Dispose();

                int htmlByteCount = htmlTotal.IsNullOrEmpty() ? 0 : encode.GetByteCount(htmlTotal); //System.Text.Encoding.Default.GetByteCount(htmlTotal);
                string titleHtml = htmlTotal.Length > 1000 ? htmlTotal.Substring(0, 1000) : htmlTotal;
                urlData = new UrlData(url, deep, htmlTotal, titleHtml, (int)HttpStatusCode.OK, (double)htmlByteCount / 1024, null, (int)TimeSpan.FromTicks(_requestPageTicks).TotalMilliseconds, linkText);

                #region Legacy section
                //DateTime dt2 = DateTime.Now;

                //    (dt2 - dt1).TotalMilliseconds.ToString("###,###ms"),
                //    webResponse.ContentLength,
                //    ((dt2 - dt1).TotalMilliseconds / ((webResponse.ContentLength == 0 ? -1 : webResponse.ContentLength) / 1000)).ToString("###,###ms")));

                //if (_currentDeep == _maxDeep || _currentUrls.Count == _maxPageCount)
                //{

                //}
                #endregion
            }
            catch (WebException e)
            {
                int result = 0;
                if (e.Response is HttpWebResponse)
                {
                    result = (int)((HttpWebResponse)e.Response).StatusCode;
                }
                else
                {
                    result = 9;


                    if (this._currentUrls.Count(z => z.Value.Result == 9) >= this._maxTimeoutTimes)
                    {
                        this.StopBuild();
                    }
                }

                urlData = new UrlData(url, deep, "", "", result, 0, null, linkText);
            }
            catch (Exception e)
            {
                var ex = new Exception($"SitemapDebug failed ({url})", e);

                SenparcTrace.BaseExceptionLog(ex);
                urlData = new UrlData(url, deep, "", "", 0, 0, null, linkText);
            }
            finally
            {
                if (webResponse != null)
                {
                    webResponse.Dispose();
                }

                if (urlData != null)
                {
                    urlData.CrawlTime = requestStartTime != DateTime.MinValue ? requestStartTime : DateTime.UtcNow;
                    urlData.CrawlDurationMilliseconds = crawlStopwatch.ElapsedMilliseconds;
                    TotalPageSizeKB += urlData.SizeKB;

                    int currentRequestMilliSeconds = (int)(requestEndTime - requestStartTime).TotalMilliseconds;
                    _requestPageCount++;
                    _requestPageTicks += (requestEndTime - requestStartTime).Ticks;

                    urlData.ResponseMillionSeconds = currentRequestMilliSeconds;
                }

                if (!singleUrl && (DateTime.Now - this.CurrentSiteStartTime).TotalMinutes >= MaxBuildMinutesForSingleSite)
                {
                    this.StopBuild();
                    SenparcTrace.SendCustomLog("SiteMap", $"SitemapBuild timed out after {MaxBuildMinutesForSingleSite} minutes. Current URL: {url}");
                }
            }
            return urlData;
        }

        /// <summary>
        /// Atomically reserves one page-request slot until the configured maximum is reached.
        /// </summary>
        /// <returns><see langword="true"/> when a slot is reserved; otherwise marks the build as page-limited and returns <see langword="false"/>.</returns>
        private bool TryReservePageRequest()
        {
            var reservedCount = Interlocked.Increment(ref _currentRequestReservationCount);
            if (reservedCount <= _maxPageCount)
            {
                return true;
            }

            Interlocked.Decrement(ref _currentRequestReservationCount);
            ReachMaxPages = true;
            return false;
        }

        /// <summary>
        /// Extracts the charset value from a content-type parameter string.
        /// </summary>
        /// <param name="charterSet">The raw content-type charset parameter text.</param>
        /// <returns>The charset name, or <see langword="null"/> when it cannot be parsed.</returns>
        private static string GetCharterSetFromContentType(string charterSet)
        {
            if (charterSet != null)
            {
                int splitIndex = charterSet.IndexOf(';');
                if (splitIndex != -1 && splitIndex < charterSet.Length - 1)
                {
                    charterSet = charterSet.Substring(splitIndex + 1, charterSet.Length - splitIndex - 1).Trim();
                    int equalIndex = charterSet.IndexOf('=');
                    if (equalIndex != -1 && equalIndex < charterSet.Length - 1)
                    {
                        charterSet = charterSet.Substring(equalIndex + 1, charterSet.Length - equalIndex - 1).Trim();
                    }
                    else
                    {
                        charterSet = null;
                    }
                }
            }
            return charterSet;
        }

        /// <summary>
        /// Resolves a .NET encoding from a charset name, optionally falling back to GB2312.
        /// </summary>
        /// <param name="charterSet">The charset name.</param>
        /// <param name="returnDefaultEncodingIfFailed">Whether to return GB2312 when the charset is unavailable.</param>
        /// <returns>The resolved encoding, or <see langword="null"/> when resolution fails without fallback.</returns>
        private static Encoding GetEncodingTypeFormCharterSet(string charterSet, bool returnDefaultEncodingIfFailed)
        {
            Encoding encode = null;
            try
            {
                encode = Encoding.GetEncoding(charterSet ?? "UTF-8");
            }
            catch
            {
                if (returnDefaultEncodingIfFailed)
                {
                    encode = Encoding.GetEncoding("gb2312");
                }
            }
            #region Legacy section
            //switch (charterSet.ToUpper())
            //{
            //    case "GB2312":
            //        encode = Encoding.GetEncoding("gb2312");
            //        break;
            //    case "UTF-8":
            //    case "ISO-8859-1":
            //        encode = Encoding.UTF8;
            //        break;
            //    default:
            //        encode = System.Text.Encoding.Default;
            //        break;
            //}
            #endregion

            return encode;
        }

        /// <summary>
        /// Reads an HTML response stream and updates the encoding when the document declares
        /// a different charset after the initial sample.
        /// </summary>
        /// <param name="receiveStream">The response stream to read.</param>
        /// <param name="encode">The initial encoding; receives a detected replacement when available.</param>
        /// <returns>The decoded HTML text.</returns>
        private static string GetTrueEncodingHtml(Stream receiveStream, ref Encoding encode)
        {
            //encode = Encoding.GetEncoding("gb2312");
            using (StreamReader sr = new StreamReader(receiveStream, encode))
            {
                //string html = sr.ReadToEnd();

                char[] readbuffer = new char[256];
                int n = sr.Read(readbuffer, 0, 256);
                //StringBuilder htmlSB = new StringBuilder();
                string html = null;

                int charCount = 0;
                bool charterChecked = false;

                List<char> cacheChar = new List<char>();
                cacheChar.AddRange(readbuffer.Clone() as char[]);
                while (n > 0)
                {
                    charCount += 256;
                    string str = new string(readbuffer, 0, n);
                    html += str;

                    if (!charterChecked && charCount > 1000)
                    {
                        charterChecked = true;

                        string newCharSet = Regex.Match(html, charSetPttern).Groups["charset"].Value;
                        if (!newCharSet.IsNullOrEmpty())
                        {
                            Encoding newEncoding = GetEncodingTypeFormCharterSet(newCharSet, false);
                            if (newEncoding != null)
                            {
                                if (newEncoding.WebName == encode.WebName)
                                {
                                    html += sr.ReadToEnd();
                                    break;
                                }
                                else
                                {

                                    //byte[] newBytes = cacheChar.Select(z=> Convert.FromBase64CharArray(cacheChar.ToArray(), 0, cacheChar.Count);
                                    byte[] newBytes = encode.GetBytes(html);
                                    string previousHtml = newEncoding.GetString(newBytes, 0, html.Length);
                                    encode = newEncoding;
                                    using (StreamReader newSr = new StreamReader(receiveStream, encode))
                                    {
                                        html = previousHtml + newSr.ReadToEnd();
                                        break;
                                    }
                                }
                            }
                        }
                    }

                    n = sr.Read(readbuffer, 0, 256);

                    if (!charterChecked)
                    {
                        cacheChar.AddRange(readbuffer.Clone() as char[]);
                    }
                }

                return html;
            }
            #region Legacy section
            //StringBuilder htmlSB = new StringBuilder();
            //StreamReader sr = new StreamReader(receiveStream,encode);
            ////List<byte[]> bufferList = new List<byte[]>();

            ////byte[] readbufferByte = new byte[256];
            //char[] readbuffer = new char[256];
            //int n = sr.Read(readbuffer, 0, 256);
            ////bufferList.Add(readbufferByte.Clone() as byte[]);
            //while (n > 0)
            //{
            //    string str = new string(readbuffer, 0, n);
            //    htmlSB.Append(str);
            //    n = sr.Read(readbuffer, 0, 256);
            //    //bufferList.Add(readbufferByte.Clone() as byte[]);
            //}
            //sr.Dispose();


            ////StringBuilder sbTempHtml = new StringBuilder();
            ////for (int i = 0; i < Math.Min(15, bufferList.Count); i++)
            ////{
            ////    sbTempHtml.Append(encode.GetString(bufferList[i]));
            ////}

            ////string tempHtml = sbTempHtml.ToString();
            ////string pattern = @"(?i)\bcharset=(?<charset>[-a-zA-Z_0-9]+)";
            ////string charterSet = Regex.Match(tempHtml, pattern).Groups["charset"].Value;
            ////if (!charterSet.IsNullOrEmpty())
            ////{
            ////    Encoding finalEncoding = GetEncodingTypeFormCharterSet(charterSet);
            ////    if (finalEncoding != null && finalEncoding != encode)
            ////    {
            ////    }
            ////}

            ////foreach (var item in bufferList)
            ////{
            ////}

            //return htmlSB.ToString();
            #endregion
        }

        /// <summary>
        /// Marks the current site build as stopped so the crawl loop will stop scheduling work.
        /// </summary>
        private void StopBuild()
        {
            this._currentUrlBuildStop = true;
            //this._currentAvaliableUrlTemp.Clear();
        }

        /// <summary>
        /// Determines whether a string ends with any suffix in a supplied sequence.
        /// </summary>
        /// <param name="str">The string to inspect.</param>
        /// <param name="endStr">The candidate suffixes.</param>
        /// <returns><see langword="true"/> when any suffix matches.</returns>
        private bool EndWithAny(string str, IEnumerable<string> endStr)
        {
            foreach (var item in endStr)
            {
                if (str.EndsWith(item))
                {
                    return true;
                }
            }
            return false;
        }


        /// <summary>
        /// Validates that a URL is an HTTP(S) crawl target with no user information and
        /// that its host resolves only to public addresses.
        /// </summary>
        /// <param name="url">The candidate URL.</param>
        /// <returns><see langword="true"/> when the URL is an allowed public crawl target.</returns>
        private bool IsAvailableUrl(string url)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
                || string.IsNullOrWhiteSpace(uri.Host)
                || !string.IsNullOrEmpty(uri.UserInfo))
            {
                return false;
            }

            if (IPAddress.TryParse(uri.Host, out var address))
            {
                return !IsPrivateOrLocalAddress(address);
            }

            if (string.Equals(uri.Host, "localhost", StringComparison.OrdinalIgnoreCase)
                || string.Equals(uri.Host, "localhost.localdomain", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            try
            {
                // Fail closed if a hostname resolves to any private, loopback,
                // link-local, multicast, or otherwise local address.
                var addresses = Dns.GetHostAddresses(uri.Host);
                return addresses.Length > 0 && addresses.All(IsPublicAddress);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Determines whether an address is outside the local/private address ranges rejected by the crawler.
        /// </summary>
        /// <param name="address">The address to inspect.</param>
        /// <returns><see langword="true"/> when the address is considered public.</returns>
        private static bool IsPublicAddress(IPAddress address)
        {
            return !IsPrivateOrLocalAddress(address);
        }

        /// <summary>
        /// Determines whether an address is loopback, local, private, link-local, multicast,
        /// documentation-only, or otherwise unsuitable as a public crawl target.
        /// </summary>
        /// <param name="address">The address to inspect.</param>
        /// <returns><see langword="true"/> when the address must be rejected.</returns>
        private static bool IsPrivateOrLocalAddress(IPAddress address)
        {
            if (address == null)
            {
                return true;
            }

            if (address.IsIPv4MappedToIPv6)
            {
                address = address.MapToIPv4();
            }

            if (IPAddress.IsLoopback(address)
                || IPAddress.Any.Equals(address)
                || IPAddress.IPv6Any.Equals(address)
                || address.IsIPv6LinkLocal
                || address.IsIPv6SiteLocal
                || address.IsIPv6Multicast)
            {
                return true;
            }

            var bytes = address.GetAddressBytes();
            if (address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && bytes.Length == 4)
            {
                return bytes[0] == 0
                    || bytes[0] == 10
                    || (bytes[0] == 100 && bytes[1] >= 64 && bytes[1] <= 127)
                    || bytes[0] == 127
                    || (bytes[0] == 169 && bytes[1] == 254)
                    || (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31)
                    || (bytes[0] == 192 && bytes[1] == 168)
                    || (bytes[0] == 192 && bytes[1] == 0 && bytes[2] == 0)
                    || (bytes[0] == 192 && bytes[1] == 0 && bytes[2] == 2)
                    || (bytes[0] == 198 && bytes[1] >= 18 && bytes[1] <= 19)
                    || (bytes[0] == 198 && bytes[1] == 51 && bytes[2] == 100)
                    || (bytes[0] == 203 && bytes[1] == 0 && bytes[2] == 113)
                    || bytes[0] >= 224;
            }

            if (address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6 && bytes.Length == 16)
            {
                // IPv6 unique-local (fc00::/7) and documentation (2001:db8::/32)
                // addresses are not valid public crawl targets.
                return (bytes[0] & 0xfe) == 0xfc
                    || bytes[0] == 0x20 && bytes[1] == 0x01 && bytes[2] == 0x0d && bytes[3] == 0xb8;
            }

            return false;
        }


        #region Legacy section
        /// <summary>
        /// Parses the configured omit-keyword expressions and removes duplicate rules.
        /// </summary>
        /// <param name="keywords">The raw omit-keyword expressions.</param>
        /// <returns>The parsed filter rules.</returns>
        private List<FilterOmitWord> GetFilterOmitWords(List<string> keywords)
        {
            List<FilterOmitWord> result = new List<FilterOmitWord>();
            foreach (var keyword in keywords)
            {
                var value = this.GetOperatorKind(keyword);
                if (value.Operatorkind != FilterOmitWord.OperatorKind.None &&
                    result.Count(z => z.Keyword == keyword && z.Operatorkind == value.Operatorkind) == 0)
                {
                    result.Add(value);
                }
            }
            return result;
        }

        /// <summary>
        /// Parses the optional leading filter operator from one omit-keyword expression.
        /// </summary>
        /// <param name="keywordWithOperator">A keyword optionally prefixed with <c>?</c>, <c>^</c>, <c>$</c>, or <c>=</c>.</param>
        /// <returns>The parsed keyword and operator kind, or a no-op rule for invalid input.</returns>
        private FilterOmitWord GetOperatorKind(string keywordWithOperator)
        {
            keywordWithOperator = keywordWithOperator.ToUpper().Trim();

            var allKeywordsOperator = new[] { "?", "^", "$", "=" };
            var needKeywordsOperator = new[] { "^", "$", "=" };

            FilterOmitWord result = new FilterOmitWord("error", FilterOmitWord.OperatorKind.None);
            if (keywordWithOperator.IsNullOrEmpty())
            {
                return result;
            }

            if (keywordWithOperator.Length == 1 && needKeywordsOperator.Contains(keywordWithOperator))
            {
                return result;
            }

            string firstChar = keywordWithOperator.Substring(0, 1);

            if (allKeywordsOperator.Contains(firstChar))
            {

                string keyword = keywordWithOperator.Substring(1, keywordWithOperator.Length - 1);
                switch (firstChar)
                {
                    case "?":
                        result = new FilterOmitWord(keyword, FilterOmitWord.OperatorKind.ContainsParameters);
                        break;
                    case "^":
                        result = new FilterOmitWord(keyword, FilterOmitWord.OperatorKind.StartWith);
                        break;
                    case "$":
                        result = new FilterOmitWord(keyword, FilterOmitWord.OperatorKind.EndWith);
                        break;
                    case "=":
                        result = new FilterOmitWord(keyword, FilterOmitWord.OperatorKind.Equal);
                        break;
                    default:
                        throw new Exception("Unknown operator.");
                }
            }
            else
            {

                result = new FilterOmitWord(keywordWithOperator, FilterOmitWord.OperatorKind.Contains);
            }
            return result;
        }

        /// <summary>
        /// Determines whether a URL matches any configured omit rule.
        /// </summary>
        /// <param name="url">The URL to test.</param>
        /// <returns><see langword="true"/> when at least one omit rule matches.</returns>
        private bool ContainsFilterOmitWord(string url)
        {
            if (url.IsNullOrEmpty())
            {
                return false;
            }

            url = url.ToUpper();
            foreach (var filterWord in this.FilterOmitWords)
            {
                switch (filterWord.Operatorkind)
                {
                    case FilterOmitWord.OperatorKind.Contains:
                        if (url.Contains(filterWord.Keyword)) { return true; }
                        break;
                    case FilterOmitWord.OperatorKind.ContainsParameters:
                        int index = url.IndexOf("?");
                        if (index != -1)
                        {
                            url = url.Substring(index, url.Length - index);
                            if (url.Contains(filterWord.Keyword) || filterWord.Keyword.IsNullOrEmpty()) { return true; }
                        }
                        break;
                    case FilterOmitWord.OperatorKind.StartWith:
                        if (url.StartsWith(filterWord.Keyword)) { return true; }
                        break;
                    case FilterOmitWord.OperatorKind.EndWith:
                        if (url.EndsWith(filterWord.Keyword)) { return true; }
                        break;
                    case FilterOmitWord.OperatorKind.Equal:
                        if (url.Equals(filterWord.Keyword)) { return true; }
                        break;
                    case FilterOmitWord.OperatorKind.None:
                    default:
                        continue;
                }
            }

            return false;
        }
        #endregion

        /// <summary>
        /// Initializes the minimum domain fields required by isolated tests that exercise
        /// URL normalization without running a full site build.
        /// </summary>
        public void InitializeForTest()
        {
            #region Legacy section
            _currentProtocol = "http";
            _currentDomain = "www.baidu.com";
            _currentOriginalFullDomain = "http://www.baidu.com";
            #endregion
        }
    }
}

/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: SenMapicTaskItem.cs
    File description: SenMapicTaskItem related implementation

    Created by: Senparc - 20250114

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261119
    Change description: v0.4.13 Updated module behavior, localization metadata, and English source comments

    Modified by: Senparc - 20270102
    Change description: Persist manual crawl text without duplicating its raw HTML.

    Modified by: Senparc - 20270102
    Change description: v1.0.2-preview.7 Add a module dashboard and make saved crawl-task management and details usable.

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using Senparc.Xncf.SenMapic.Domain.SiteMap;
using System;
using System.ComponentModel.DataAnnotations.Schema;

namespace Senparc.Xncf.SenMapic
{
    [Table(Register.DATABASE_PREFIX + nameof(SenMapicTaskItem))]
    public class SenMapicTaskItem : EntityBase<int>
    {
        public int TaskId { get; set; }
        [ForeignKey("TaskId")]
        public virtual SenMapicTask Task { get; set; }
        
        public string Url { get; set; }
        public string ParentUrl { get; set; }
        public int Deep { get; set; }
        public DateTime CrawlTime { get; set; }
        public long PageSize { get; set; }
        public string Title { get; set; }
        public int ResponseMillionSeconds { get; private set; }
        public string Html { get; private set; }
        public int Result { get; private set; }
        public string TitleHtml { get; private set; }
        public string MarkDownHtmlContent { get; private set; }
        public double SizeKB { get; private set; }
        public string Description { get; set; }
        public string Keywords { get; set; }
        public string ContentType { get; set; }
        public int StatusCode { get; set; }
        public string ErrorMessage { get; set; }

        public SenMapicTaskItem() { }

        public SenMapicTaskItem(SenMapicTask task, UrlData urlData, bool includeHtml = true, bool includeRawHtml = true)
        {
            TaskId = task.Id;
            Url = urlData.Url;
            ParentUrl = urlData.ParentUrl;
            Deep = urlData.Deep;
            CrawlTime = urlData.CrawlTime == default ? DateTime.UtcNow : urlData.CrawlTime;
            PageSize = (long)Math.Round(urlData.SizeKB * 1024);
            Title = urlData.Title;
            ResponseMillionSeconds = urlData.ResponseMillionSeconds;
            Html = includeHtml && includeRawHtml ? urlData.Html : null;
            Result = urlData.Result;
            TitleHtml = includeHtml ? urlData.TitleHtml : null;
            MarkDownHtmlContent = includeHtml ? urlData.MarkDownHtmlContent : null;
            SizeKB = urlData.SizeKB;
            StatusCode = urlData.Result;
        }
    }
} 
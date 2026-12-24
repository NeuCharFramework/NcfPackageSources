/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinArticleDtos.cs
    File description: DTOs for official-account content management.

    Created by: Senparc - 20261224

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto
{
    public class WeixinArticleEditDto
    {
        public int Id { get; set; }
        public int AccountId { get; set; }
        public string GroupKey { get; set; }
        public int SortOrder { get; set; }
        public string Title { get; set; }
        public string Author { get; set; }
        public string Digest { get; set; }
        public string ContentSourceUrl { get; set; }
        public string ContentHtml { get; set; }
        public string CoverMediaId { get; set; }
        public string ChangeNote { get; set; }
    }

    public class WeixinArticleListDto
    {
        public int Id { get; set; }
        public int AccountId { get; set; }
        public string Title { get; set; }
        public string Author { get; set; }
        public string Status { get; set; }
        public int CurrentVersionNo { get; set; }
        public string RemoteMediaId { get; set; }
        public DateTime LastUpdateTime { get; set; }
        public DateTime? LastPublishedAt { get; set; }
    }

    public sealed class WeixinArticlePageResult
    {
        public int TotalCount { get; init; }
        public int PageIndex { get; init; }
        public int PageCount { get; init; }
        public IReadOnlyList<WeixinArticleListDto> Items { get; init; } = Array.Empty<WeixinArticleListDto>();
    }
}

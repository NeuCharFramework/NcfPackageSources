/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Index.cshtml.cs
    File description: Official-account semantic query administration.

    Created by: Senparc - 20261227

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Service;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager.Semantic
{
    public sealed class IndexModel : BaseAdminWeixinManagerModel
    {
        public static IReadOnlyList<string> Categories { get; } = new[]
        {
            "weather",
            "datetime",
            "map",
            "nearby",
            "restaurant",
            "news",
            "search",
            "baike",
            "flight",
            "hotel",
            "train",
            "travel",
            "movie",
            "music",
            "cookbook",
            "website",
            "telephone",
            "instruction",
            "coupon",
            "tv",
            "video",
            "stock",
            "novel",
            "app"
        };

        private readonly MpAccountService _accounts;
        private readonly WeixinSemanticService _semantic;

        public IReadOnlyList<MpAccount> Accounts { get; private set; } = Array.Empty<MpAccount>();
        public int AccountId { get; private set; }

        public IndexModel(
            Lazy<XncfModuleService> xncfModuleService,
            MpAccountService accounts,
            WeixinSemanticService semantic)
            : base(xncfModuleService)
        {
            _accounts = accounts;
            _semantic = semantic;
        }

        public async Task OnGetAsync(int accountId = 0)
        {
            Accounts = await _accounts.GetObjectListAsync(
                    0,
                    0,
                    account => account.Enabled,
                    account => account.Id,
                    OrderingType.Descending)
                .ConfigureAwait(false);
            AccountId = accountId > 0
                ? accountId
                : Accounts.FirstOrDefault()?.Id ?? 0;
        }

        public async Task<IActionResult> OnPostQueryAjaxAsync(
            [FromBody] SemanticQueryRequest request)
        {
            if (request == null)
            {
                return Ok(new { }, false, "语义查询参数不能为空。");
            }

            try
            {
                var result = await _semantic.QueryAsync(
                        request.AccountId,
                        request.Query,
                        request.Category,
                        request.City,
                        request.Region,
                        request.Latitude,
                        request.Longitude,
                        User?.Identity?.Name)
                    .ConfigureAwait(false);
                return Ok(
                    new
                    {
                        query = result.Query,
                        category = result.Category,
                        resultType = result.ResultType,
                        semanticCode = result.SemanticCode,
                        errorCode = result.ErrorCode
                    },
                    result.Success,
                    result.Success ? "语义查询成功。" : result.ErrorMessage);
            }
            catch (Exception ex)
            {
                return Ok(new { }, false, ex.Message);
            }
        }

        public sealed class SemanticQueryRequest
        {
            public int AccountId { get; set; }
            public string Query { get; set; }
            public string Category { get; set; }
            public string City { get; set; }
            public string Region { get; set; }
            public float? Latitude { get; set; }
            public float? Longitude { get; set; }
        }
    }
}

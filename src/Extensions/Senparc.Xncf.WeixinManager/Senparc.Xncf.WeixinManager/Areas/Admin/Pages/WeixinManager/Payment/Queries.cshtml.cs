/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Queries.cshtml.cs
    File description: Administrative read-only customs and profit-sharing queries.

    Created by: Senparc - 20261227

    Modified by: Senparc - 20261231
    Change description: v1.1.2-preview.12 Add authenticated red packet record queries.

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Mvc;
using Senparc.Ncf.Service;
using Senparc.Weixin;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.WeixinManager.Domain.Models.VD.Admin.WeixinManager;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Areas.Admin.Pages.WeixinManager.Payment
{
    public sealed class QueriesModel : BaseAdminWeixinManagerModel
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinPaymentReadOnlyService _queries;

        public WeixinPlatformAccountDto[] Accounts { get; private set; }
            = Array.Empty<WeixinPlatformAccountDto>();

        public int AccountId { get; private set; }
        public bool RedPackQueriesEnabled => _queries.RedPackQueriesEnabled;

        public QueriesModel(
            Lazy<XncfModuleService> xncfModuleService,
            WeixinPlatformAccountService accounts,
            WeixinPaymentReadOnlyService queries)
            : base(xncfModuleService)
        {
            _accounts = accounts;
            _queries = queries;
        }

        public async Task OnGetAsync(int accountId = 0)
        {
            Accounts = (await _accounts.GetDtosAsync().ConfigureAwait(false))
                .Where(z => z.PlatformType == PlatformType.TenPayV3 && z.Enabled)
                .ToArray();
            AccountId = Accounts.Any(z => z.Id == accountId)
                ? accountId
                : Accounts.FirstOrDefault()?.Id ?? 0;
        }

        public async Task<IActionResult> OnPostCustomsQueryAjaxAsync(
            [FromBody] CustomsQueryRequest request)
        {
            if (request == null)
            {
                return Ok(new { }, false,
                    "Customs declaration query parameters are incomplete.");
            }

            try
            {
                var result = await _queries.QueryCustomsDeclarationAsync(
                    request.AccountId,
                    request.Customs,
                    request.TransactionId,
                    request.OutTradeNo,
                    request.SubOrderNo,
                    request.SubOrderId,
                    User?.Identity?.Name).ConfigureAwait(false);
                return result.Success
                    ? Ok(result)
                    : Ok(result, false, result.ErrorMessage);
            }
            catch (Exception)
            {
                return Ok(new { }, false,
                    "WeChat Pay customs declaration query could not be completed.");
            }
        }

        public async Task<IActionResult> OnPostProfitSharingQueryAjaxAsync(
            [FromBody] ProfitSharingQueryRequest request)
        {
            if (request == null)
            {
                return Ok(new { }, false,
                    "Profit-sharing query parameters are incomplete.");
            }

            try
            {
                var result = await _queries.QueryProfitSharingAsync(
                    request.AccountId,
                    request.TransactionId,
                    request.OutOrderNo,
                    User?.Identity?.Name).ConfigureAwait(false);
                return result.Success
                    ? Ok(result)
                    : Ok(result, false, result.ErrorMessage);
            }
            catch (Exception)
            {
                return Ok(new { }, false,
                    "WeChat Pay profit-sharing query could not be completed.");
            }
        }

        public async Task<IActionResult> OnPostRedPackQueryAjaxAsync([FromBody] RedPackQueryRequest request)
        {
            var identity = User?.Identity;
            if (identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(identity.Name)
                || XncfRegister is not Register)
                return Forbid();

            if (!ModelState.IsValid || request?.Work == null)
                return BadRequest();

            var result = await _queries.QueryRedPackAsync(request.AccountId, request.BillNo,
                request.Work.Value, identity.Name, HttpContext.RequestAborted).ConfigureAwait(false);
            return result.Success ? Ok(result) : Ok(result, false, result.ErrorCode);
        }

        public sealed class RedPackQueryRequest
        {
            public int AccountId { get; set; }
            public string BillNo { get; set; }
            public bool? Work { get; set; }
        }

        public sealed class CustomsQueryRequest
        {
            public int AccountId { get; set; }
            public string Customs { get; set; }
            public string TransactionId { get; set; }
            public string OutTradeNo { get; set; }
            public string SubOrderNo { get; set; }
            public string SubOrderId { get; set; }
        }

        public sealed class ProfitSharingQueryRequest
        {
            public int AccountId { get; set; }
            public string TransactionId { get; set; }
            public string OutOrderNo { get; set; }
        }
    }
}

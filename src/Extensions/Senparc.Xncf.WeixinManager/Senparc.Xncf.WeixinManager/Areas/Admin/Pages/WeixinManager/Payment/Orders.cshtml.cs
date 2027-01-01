/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Orders.cshtml.cs
    File description: Administrative merchant order query and close-order operations.

    Created by: Senparc - 20261226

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
    public sealed class OrdersModel : BaseAdminWeixinManagerModel
    {
        private readonly WeixinPlatformAccountService _accounts;
        private readonly WeixinPaymentOrderService _orders;

        public WeixinPlatformAccountDto[] Accounts { get; private set; }
            = Array.Empty<WeixinPlatformAccountDto>();

        public int AccountId { get; private set; }

        public OrdersModel(
            Lazy<XncfModuleService> xncfModuleService,
            WeixinPlatformAccountService accounts,
            WeixinPaymentOrderService orders)
            : base(xncfModuleService)
        {
            _accounts = accounts;
            _orders = orders;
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

        public async Task<IActionResult> OnPostQueryAjaxAsync(
            [FromBody] OrderQueryRequest request)
        {
            if (request == null)
            {
                return Ok(new { }, false, "Order query parameters are incomplete.");
            }

            try
            {
                var result = await _orders.QueryAsync(
                    request.AccountId,
                    request.TransactionId,
                    request.OutTradeNo,
                    User?.Identity?.Name).ConfigureAwait(false);
                return result.Success
                    ? Ok(result)
                    : Ok(result, false, result.ErrorMessage);
            }
            catch (Exception)
            {
                return Ok(new { }, false,
                    "WeChat Pay order query could not be completed.");
            }
        }

        public async Task<IActionResult> OnPostCloseAjaxAsync(
            [FromBody] CloseOrderRequest request)
        {
            if (request == null)
            {
                return Ok(new { }, false, "Close-order parameters are incomplete.");
            }

            try
            {
                var result = await _orders.CloseAsync(
                    request.AccountId,
                    request.OutTradeNo,
                    User?.Identity?.Name).ConfigureAwait(false);
                return result.Success
                    ? Ok(result)
                    : Ok(result, false, result.ErrorMessage);
            }
            catch (Exception)
            {
                return Ok(new { }, false,
                    "WeChat Pay close order could not be completed.");
            }
        }

        public sealed class OrderQueryRequest
        {
            public int AccountId { get; set; }
            public string TransactionId { get; set; }
            public string OutTradeNo { get; set; }
        }

        public sealed class CloseOrderRequest
        {
            public int AccountId { get; set; }
            public string OutTradeNo { get; set; }
        }
    }
}

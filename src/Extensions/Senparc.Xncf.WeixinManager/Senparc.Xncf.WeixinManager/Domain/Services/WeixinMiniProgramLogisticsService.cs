/*----------------------------------------------------------------
    Copyright (C) 2027 Senparc
    File name: WeixinMiniProgramLogisticsService.cs
    File description: Audited Mini Program logistics queries and confirmed delivery-order creation.
    Created by: Senparc - 20261231

    Modified by: Senparc - 20261231
    Change description: v1.1.2-preview.12 Add read-only Mini Program logistics queries.

    Modified by: Senparc - 20270101
    Change description: v1.1.2-preview.13 Add confirmed delivery-order creation with server validation.

    Modified by: Senparc - 20270101
    Change description: v1.1.2-preview.14 Add explicitly confirmed delivery-order cancellation.

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using Senparc.Weixin;
using Senparc.Weixin.Entities;
using Senparc.Weixin.WxOpen.AdvancedAPIs;
using Senparc.Weixin.WxOpen.AdvancedAPIs.Delivery;
using Senparc.Weixin.WxOpen.AdvancedAPIs.Delivery.DeliveryJson;
using Senparc.Weixin.WxOpen.AdvancedAPIs.Express;
using Senparc.Weixin.WxOpen.AdvancedAPIs.WeixinExpress;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services;

public sealed record MiniProgramLogisticsQuery(int AccountId, string Operation, string Reference = null,
    string Code = null, string Extra = null, MiniProgramDeliveryOrder Order = null,
    bool Confirmed = false, string Confirmation = null);

public sealed record MiniProgramDeliveryAddress(string Name, string Mobile, string Province, string City,
    string Area, string Address);

public sealed record MiniProgramDeliveryOrder(string OrderId, string OpenId, string DeliveryId, string BusinessId,
    MiniProgramDeliveryAddress Sender, MiniProgramDeliveryAddress Receiver, string GoodsName, int GoodsCount,
    decimal Weight, string Remark);

public sealed record MiniProgramLogisticsOperation(string Name, string Reference = null, string Code = null,
    string Extra = null, bool IsWrite = false);

public interface IWeixinMiniProgramLogisticsClient
{
    Task<MpCommerceResult> QueryAsync(string accessToken, string appId, MiniProgramLogisticsQuery query);
}

public sealed class WeixinMiniProgramLogisticsService(
    IWeixinMiniProgramAccountProvider accounts,
    IWeixinMiniProgramLogisticsClient client,
    IWeixinMiniProgramAnalyticsAuditSink audit)
{
    public static IReadOnlyList<MiniProgramLogisticsOperation> Operations { get; } =
    [
        new("BindAccounts"),
        new("ImmediateDeliveries"),
        new("DeliveryCompanies"),
        new("DeliveryAccounts"),
        new("Printers"),
        new("ExpressCompanies"),
        new("InsuranceStatus"),
        new("ImmediateOrder", "shop_order_id", "shopid"),
        new("DeliveryOrder", "order_id", "delivery_id", "waybill_id"),
        new("DeliveryPath", "waybill_id", "delivery_id", "openid"),
        new("Quota", "delivery_id", "biz_id"),
        new("Trace", "waybill_token", "openid"),
        new("ReturnId", "return_id"),
        new("CancelOrder", "order_id", "delivery_id", "openid", IsWrite: true),
        new("CreateOrder", IsWrite: true)
    ];

    public async Task<MpCommerceResult> QueryAsync(MiniProgramLogisticsQuery query, string operatorName)
    {
        var operation = Operations.FirstOrDefault(x => x.Name == query?.Operation);
        var accountId = query?.AccountId ?? 0;
        MpCommerceResult result;
        try
        {
            if (string.IsNullOrWhiteSpace(operatorName))
                result = new(null, "DENIED");
            else if (operation == null || accountId <= 0 ||
                !Valid(operation.Reference, query.Reference) ||
                !Valid(operation.Code, query.Code) ||
                !Valid(operation.Extra, query.Extra) ||
                (operation.IsWrite && (!query.Confirmed ||
                    !string.Equals(query.Confirmation, ConfirmationTarget(operation, query), StringComparison.Ordinal))) ||
                (!operation.IsWrite && (query.Order != null || query.Confirmed || !string.IsNullOrEmpty(query.Confirmation))))
                result = new(null, "INVALID");
            else
            {
                if (operation.IsWrite &&
                    (operation.Name == "CreateOrder" ? !ValidOrder(query.Order) : query.Order != null))
                    result = new(null, "INVALID");
                else
                {
                    var account = await accounts.GetAsync(accountId).ConfigureAwait(false);
                    if (account == null || account.AccountId != accountId || string.IsNullOrWhiteSpace(account.AccessToken))
                        result = new(null, "UNAVAILABLE");
                    else
                        result = await client.QueryAsync(account.AccessToken, account.AppId, query).ConfigureAwait(false);
                }
            }
        }
        catch (Exception)
        {
            result = new(null, "SDK_ERROR");
        }

        await audit.RecordAsync(accountId, PlatformType.WxOpen, operatorName,
            "mini-program.logistics." + (operation?.Name ?? "invalid"), result.ErrorCode == null,
            operation?.IsWrite == true ? "confirmed-write" : "read-only", result.ErrorCode).ConfigureAwait(false);
        return result;
    }

    private static bool Valid(string field, string value)
    {
        if (field == null) return string.IsNullOrEmpty(value);
        if (string.IsNullOrEmpty(value) || value.Length > 128) return false;
        return value.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.');
    }

    private static string ConfirmationTarget(MiniProgramLogisticsOperation operation,
        MiniProgramLogisticsQuery query)
        => operation.Name == "CreateOrder" ? query.Order?.OrderId : query.Reference;

    private static bool ValidOrder(MiniProgramDeliveryOrder order)
        => order != null && Valid("order_id", order.OrderId) && Valid("openid", order.OpenId)
           && Valid("delivery_id", order.DeliveryId) && Valid("biz_id", order.BusinessId)
           && ValidAddress(order.Sender) && ValidAddress(order.Receiver)
           && SafeText(order.GoodsName, 128) && order.GoodsCount is > 0 and <= 1000
           && order.Weight is >= 0 and <= 100000 && SafeText(order.Remark, 128, allowEmpty: true);

    private static bool ValidAddress(MiniProgramDeliveryAddress address)
        => address != null && SafeText(address.Name, 64) && ValidPhone(address.Mobile)
           && SafeText(address.Province, 32) && SafeText(address.City, 32)
           && SafeText(address.Area, 32) && SafeText(address.Address, 128);

    private static bool SafeText(string value, int max, bool allowEmpty = false)
        => (allowEmpty && string.IsNullOrEmpty(value)) ||
           (!string.IsNullOrWhiteSpace(value) && value.Length <= max && !value.Any(char.IsControl));

    private static bool ValidPhone(string value)
        => !string.IsNullOrWhiteSpace(value) && value.Length <= 32
           && value.All(c => char.IsAsciiDigit(c) || c is '+' or '-' or ' ' or '(' or ')');
}

public sealed class WeixinMiniProgramLogisticsClient : IWeixinMiniProgramLogisticsClient
{
    private const int Timeout = 30000;

    public async Task<MpCommerceResult> QueryAsync(string accessToken, string appId, MiniProgramLogisticsQuery query)
    {
        switch (query.Operation)
        {
            case "BindAccounts":
                return Project(await ExpressApi.GetBindAccountAsync(accessToken, Timeout),
                    r => new { count = r.shop_list?.Count ?? 0 });
            case "ImmediateDeliveries":
                return Project(await ExpressApi.GetAllImmeDeliveryAsync(accessToken, Timeout),
                    r => new { count = r.list?.Count ?? 0 });
            case "DeliveryCompanies":
                return Project(await DeliveryApi.GetAllDeliveryAsync(accessToken, Timeout),
                    r => new { r.count, companies = r.data?.Select(x => new { x.delivery_id, x.delivery_name }).ToArray() });
            case "DeliveryAccounts":
                return Project(await DeliveryApi.GetAllAccountAsync(accessToken, Timeout),
                    r => new { r.count });
            case "Printers":
                return Project(await DeliveryApi.GetPrinterAsync(accessToken, Timeout),
                    r => new { r.count });
            case "ExpressCompanies":
                return Project(await WeixinExpressApi.GetDeliveryListAsync(accessToken, Timeout),
                    r => CountPayload(r));
            case "InsuranceStatus":
                return Project(await WeixinExpressApi.QueryInsuranceFreightOpenStatusAsync(accessToken, Timeout),
                    r => CountPayload(r));
            case "ImmediateOrder":
                return Project(await ExpressApi.GetOrderAsync(accessToken, new Senparc.Weixin.WxOpen.AdvancedAPIs.Express.GetOrderModel
                {
                    shop_order_id = query.Reference,
                    shopid = query.Code
                }, Timeout), r => new { r.order_status, waybill = Mask(r.waybill_id), r.reach_time });
            case "DeliveryOrder":
                return Project(await DeliveryApi.GetOrderAsync(accessToken, new Senparc.Weixin.WxOpen.AdvancedAPIs.Delivery.DeliveryJson.GetOrderModel
                {
                    order_id = query.Reference,
                    delivery_id = query.Code,
                    waybill_id = query.Extra
                }, Timeout), r => new { r.order_status, waybill = Mask(r.waybill_id), r.delivery_id });
            case "DeliveryPath":
                return Project(await DeliveryApi.GetPathAsync(accessToken, new Senparc.Weixin.WxOpen.AdvancedAPIs.Delivery.DeliveryJson.GetPathModel
                {
                    waybill_id = query.Reference,
                    delivery_id = query.Code,
                    openid = query.Extra
                }, Timeout), r => new { r.path_item_num, waybill = Mask(r.waybill_id) });
            case "Quota":
                return Project(await DeliveryApi.GetQuotaAsync(accessToken, new Senparc.Weixin.WxOpen.AdvancedAPIs.Delivery.DeliveryJson.GetQuotaModel
                {
                    delivery_id = query.Reference,
                    biz_id = query.Code
                }, Timeout), r => CountPayload(r));
            case "Trace":
                return Project(await WeixinExpressApi.QueryTraceAsync(accessToken, new WeixinExpressQueryTraceRequest
                {
                    waybill_token = query.Reference,
                    openid = query.Code
                }, Timeout), r => CountPayload(r));
            case "ReturnId":
                return Project(await WeixinExpressApi.GetReturnIdAsync(accessToken, new WeixinExpressReturnIdRequest
                {
                    return_id = query.Reference
                }, Timeout), r => CountPayload(r));
            case "CreateOrder":
            {
                var order = query.Order!;
                var response = await DeliveryApi.AddOrderAsync(accessToken,
                    new Senparc.Weixin.WxOpen.AdvancedAPIs.Delivery.DeliveryJson.AddOrderModel
                {
                    order_id = order.OrderId,
                    openid = order.OpenId,
                    delivery_id = order.DeliveryId,
                    biz_id = order.BusinessId,
                    wx_appid = appId,
                    add_source = 0,
                    custom_remark = order.Remark,
                    sender = Address(order.Sender),
                    receiver = Address(order.Receiver),
                    cargo = new Senparc.Weixin.WxOpen.AdvancedAPIs.Delivery.DeliveryJson.CargoModel
                    {
                        count = order.GoodsCount,
                        weight = order.Weight,
                        detail_list = [new Senparc.Weixin.WxOpen.AdvancedAPIs.Delivery.DeliveryJson.DetailListModel
                        {
                            name = order.GoodsName,
                            count = order.GoodsCount
                        }]
                    }
                }, Timeout);
                return Project(response, r => new
                {
                    orderId = r.order_id,
                    waybill = Mask(r.waybill_id),
                    deliveryResultCode = r.delivery_sesultcode
                });
            }
            case "CancelOrder":
            {
                var response = await DeliveryApi.CancelOrderAsync(accessToken,
                    new Senparc.Weixin.WxOpen.AdvancedAPIs.Delivery.DeliveryJson.CancelOrderModel
                {
                    order_id = query.Reference,
                    delivery_id = query.Code,
                    openid = query.Extra
                }, Timeout);
                return Project(response, r => new { r.delivery_resultcode });
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(query));
        }
    }

    private static object CountPayload(object response)
    {
        var json = Newtonsoft.Json.Linq.JObject.FromObject(response);
        json.Remove("errmsg");
        json.Remove("P2PData");
        json.Remove("Hints");
        return new { errcode = json.Value<int?>("errcode") ?? json.Value<int?>("ErrorCodeValue"), keys = json.Properties().Select(p => p.Name).Take(12).ToArray() };
    }

    private static string Mask(string value) => string.IsNullOrEmpty(value) ? null :
        value.Length <= 6 ? "***" : "***" + value[^4..];

    private static Senparc.Weixin.WxOpen.AdvancedAPIs.Delivery.DeliveryJson.SenderOrReceiverModel
        Address(MiniProgramDeliveryAddress value) => new()
    {
        name = value.Name,
        mobile = value.Mobile,
        province = value.Province,
        city = value.City,
        area = value.Area,
        address = value.Address
    };

    private static MpCommerceResult Project<T>(T response, Func<T, object> project) where T : WxJsonResult
    {
        if (response == null) return new(null, "EMPTY");
        if (response.ErrorCodeValue != 0) return new(null, response.ErrorCodeValue.ToString());
        var summary = project(response);
        return new(summary, summary == null ? "EMPTY" : null);
    }
}

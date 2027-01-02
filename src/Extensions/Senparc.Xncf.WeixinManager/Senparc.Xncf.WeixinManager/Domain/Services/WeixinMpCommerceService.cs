/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinMpCommerceService.cs
    File description: Read-only, audited MP card, invoice and merchant queries.

    Created by: Senparc - 20261231

    Modified by: Senparc - 20261231
    Change description: v1.1.2-preview.12 Add read-only official-account card, invoice and merchant queries.

    Modified by: Senparc - 20270102
    Change description: v1.1.2-preview.17 Improve payment queries and customer-service synchronization feedback.

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Enums;
using Senparc.Weixin;
using Senparc.Weixin.Entities;
using Senparc.Weixin.MP.AdvancedAPIs;
using Senparc.Weixin.MP.AdvancedAPIs.Card;
using Senparc.Weixin.MP.AdvancedAPIs.MerChant;
using Senparc.Weixin.MP.AdvancedAPIs.NewTmpl;
using Senparc.Weixin.MP.Containers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services;

public sealed record MpCommerceQuery(int AccountId, string Operation, string Reference = null,
    string Code = null, int Page = 1);

public sealed record MpCommerceOperation(string Name, string Reference = null, string Code = null,
    bool Paged = false);

public sealed record MpCommerceResult(object Summary, string ErrorCode = null);

public interface IWeixinMpCommerceClient
{
    Task<MpCommerceResult> QueryAsync(string appId, MpCommerceQuery query);
}

public sealed class WeixinMpCommerceService(IWeixinSemanticAccountProvider accounts,
    IWeixinMpCommerceClient client, IWeixinSemanticAuditSink audit)
{
    public static IReadOnlyList<MpCommerceOperation> Operations { get; } =
    [
        new("Cards", Paged: true),
        new("CardStock", "card_id"),
        new("CardCodes", "card_id"),
        new("CardStatus", "card_id", "code"),
        new("CardCoins"),
        new("InvoiceMerchant"),
        new("InvoiceContact"),
        new("InvoiceFields"),
        new("InvoiceAuth", "order_id"),
        new("InvoiceIssued", "fpqqlsh", "nsrsbh"),
        new("InvoiceStatus", "card_id", "encrypt_code"),
        new("AutoReply"),
        new("Groups"),
        new("Stores", Paged: true),
        new("WiFi", Paged: true),
        new("Subscriptions"),
        new("Categories"),
        new("StoreAudit"),
        new("Scan"),
        new("ShakeAround"),
        new("Shipping"),
        new("Products"),
        new("Order", "order_id")
    ];

    public async Task<MpCommerceResult> QueryAsync(MpCommerceQuery query, string operatorName)
    {
        var operation = Operations.FirstOrDefault(x => x.Name == query?.Operation);
        var accountId = query?.AccountId ?? 0;
        MpCommerceResult result;
        try
        {
            if (string.IsNullOrWhiteSpace(operatorName))
                result = new(null, "DENIED");
            else if (operation == null || accountId <= 0 ||
                query.Page < 1 || query.Page > (operation.Paged ? 10000 : 1) ||
                !ValidInput(operation.Reference, query.Reference) || !ValidInput(operation.Code, query.Code))
                result = new(null, "INVALID");
            else
            {
                var account = await accounts.GetAsync(accountId).ConfigureAwait(false);
                if (account?.Enabled != true || account.Id != accountId || string.IsNullOrWhiteSpace(account.AppId))
                    result = new(null, "UNAVAILABLE");
                else
                {
                    await accounts.EnsureAccessTokenAsync(account).ConfigureAwait(false);
                    result = await client.QueryAsync(account.AppId, query).ConfigureAwait(false);
                }
            }
        }
        catch (Exception)
        {
            // SDK exception messages may contain request URLs and credentials.
            result = new(null, "SDK_ERROR");
        }

        await audit.RecordAsync(accountId, PlatformType.MP, operatorName,
            "official-account.commerce." + (operation?.Name ?? "invalid"), result.ErrorCode == null,
            "read-only", result.ErrorCode).ConfigureAwait(false);
        return result;
    }

    private static bool ValidInput(string field, string value)
    {
        if (field == null) return string.IsNullOrEmpty(value);
        if (string.IsNullOrEmpty(value) || value.Length > (field == "encrypt_code" ? 1024 : 128))
            return false;
        return value.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.' ||
            (field == "encrypt_code" && c is '+' or '/' or '='));
    }
}

public sealed class WeixinMpCommerceClient : IWeixinMpCommerceClient
{
    private const int Timeout = 30000;
    private const int Size = 20;

    public async Task<MpCommerceResult> QueryAsync(string appId, MpCommerceQuery query)
    {
        var offset = (query.Page - 1) * Size;
        var id = query.Reference;
        switch (query.Operation)
        {
            case "Cards":
                return Project(await CardApi.CardBatchGetAsync(appId, offset, Size, null, Timeout),
                    r => new { r.total_num, cards = r.card_id_list?.Select(Mask).ToArray() });
            case "CardStock":
                return Project(await CardApi.CardDetailGetAsync(appId, id, Timeout), r => Stock(r.card));
            case "CardCodes":
                return Project(await CardApi.GetDepositCountAsync(appId, id, Timeout), r => new { r.count });
            case "CardStatus":
                return Project(await CardApi.CardGetAsync(appId, query.Code, id, Timeout),
                    r => new { r.can_consume, status = r.user_card_status.ToString() });
            case "CardCoins":
                return Project(await CardApi.GetCoinsInfoAsync(appId, Timeout),
                    r => new { r.free_coin, r.pay_coin, r.total_coin });
            case "InvoiceMerchant":
                return Project(await InvoiceApi.GetPayMchAsync(appId, Timeout),
                    r => new { mchid = Mask(r.paymch_info?.mchid), appId = Mask(r.paymch_info?.s_pappid) });
            case "InvoiceContact":
                return Project(await InvoiceApi.GetContactAsync(appId, Timeout),
                    r => new { phone = Mask(r.contact?.phone), timeout = r.contact?.time_out });
            case "InvoiceFields":
                return Project(await InvoiceApi.GetAuthFieldAsync(appId, Timeout), r =>
                {
                    var user = r.auth_field?.user_field;
                    var biz = r.auth_field?.biz_field;
                    return new
                    {
                        user = user == null ? null : new { user.show_title, user.show_phone, user.show_email },
                        business = biz == null ? null : new { biz.show_title, biz.show_tax_no, biz.show_addr,
                            biz.show_phone, biz.show_bank_type, biz.show_bank_no }
                    };
                });
            case "InvoiceAuth":
                return Project(await InvoiceApi.GetAuthDataAsync(appId, id, appId, Timeout),
                    r => new { r.invoice_status, r.auth_time });
            case "InvoiceIssued":
                return Project(await InvoiceApi.QueryInvoiceAsync(appId, id, query.Code, Timeout),
                    r => r.invoicedetail == null ? null : new { number = Mask(r.invoicedetail.fphm),
                        date = r.invoicedetail.kprq, hasPdf = !string.IsNullOrEmpty(r.invoicedetail.pdfurl) });
            case "InvoiceStatus":
                return InvoiceStatus(await InvoiceApi.GetInvoiceInfoAsync(appId, id, query.Code, Timeout));
            case "AutoReply":
                return Project(await AutoReplyApi.GetCurrentAutoreplyInfoAsync(appId),
                    r => new { r.is_add_friend_reply_open, r.is_autoreply_open,
                        keywordRules = r.keyword_autoreply_info?.list?.Count ?? 0 });
            case "Groups":
                return Project(await GroupsApi.GetAsync(appId),
                    r => r.groups?.Select(g => new { g.id, g.count }).ToArray());
            case "Stores":
                return Project(await PoiApi.GetPoiListAsync(appId, offset, Size, Timeout),
                    r => new { r.total_count, stores = r.business_list?.Where(x => x.base_info != null)
                        .Select(x => new { id = Mask(x.base_info.poi_id), x.base_info.available_state,
                            x.base_info.update_status }).ToArray() });
            case "WiFi":
                return Project(await WiFiApi.ShopListAsync(appId, query.Page, Size, Timeout),
                    r => r.data == null ? null : new { r.data.totalcount, r.data.pagecount,
                        shops = r.data.records?.Select(x => new { id = Mask(x.shop_id), x.protocol_type }).ToArray() });
            case "StoreAudit":
                return Project(await WxaApi.GetMerchantAuditInfoAsync(appId, Timeout),
                    r => r.data == null ? null : new { r.data.status });
            case "Scan":
                return Project(await ScanApi.MerchantInfoGetAsync(appId, Timeout),
                    r => new { brands = r.brand_tag_list?.Count ?? 0, verified = r.verified_list?.Count ?? 0 });
            case "ShakeAround":
                return Project(await ShakeAroundApi.GetAuditStatusAsync(appId),
                    r => r.data == null ? null : new { r.data.audit_status, r.data.apply_time, r.data.audit_time });
            // These legacy overloads require an access token, not an AppId.
            case "Subscriptions":
                return Project(await NewTmplApi.GetTemplateListAsync(await AccessTokenContainer.GetAccessTokenAsync(appId), Timeout),
                    r => r.data?.Select(t => new { template = Mask(t.priTmplId), t.type }).ToArray());
            case "Categories":
                return Project(await NewTmplApi.GetCategoryAsync(await AccessTokenContainer.GetAccessTokenAsync(appId), Timeout),
                    r => r.data?.Select(c => new { c.id, c.name }).ToArray());
            case "Shipping":
                return Project(await ExpressApi.GetAllExpressAsync(await AccessTokenContainer.GetAccessTokenAsync(appId)),
                    r => r.templates_info?.Select(t => new { t.Id, t.Assumer, t.Valuation }).ToArray());
            case "Products":
                return Project(await ProductApi.GetByStatusAsync(await AccessTokenContainer.GetAccessTokenAsync(appId), 1),
                    r => new { listed = r.products_info?.Count ?? 0 });
            case "Order":
                return Project(await OrderApi.GetByIdOrderAsync(await AccessTokenContainer.GetAccessTokenAsync(appId), id),
                    r => r.order == null ? null : new { r.order.order_status, r.order.product_count, r.order.order_total_price });
            default:
                throw new ArgumentOutOfRangeException(nameof(query));
        }
    }

    internal static MpCommerceResult InvoiceStatus(GetInvoiceInfoResultJson response) =>
        Project(response, r => r.user_info == null ? null : new
        {
            number = Mask(r.user_info.billing_no),
            status = r.user_info.reimburse_status.ToString(),
            r.user_info.billing_time,
            r.user_info.fee,
            r.user_info.tax
        });

    internal static object Stock(CardDetail card)
    {
        var info = card?.general_coupon?.base_info ?? card?.groupon?.base_info ?? card?.gift?.base_info
            ?? card?.cash?.base_info ?? card?.discount?.base_info ?? card?.member_card?.base_info
            ?? card?.scenic_ticket?.base_info ?? card?.movie_ticket?.base_info ?? card?.boarding_pass?.base_info
            ?? card?.lucky_money?.base_info ?? card?.meeting_ticket?.base_info;
        return card == null ? null : new { card.card_type, status = info?.status,
            quantity = info?.sku?.quantity, total = info?.sku?.total_quantity };
    }

    private static string Mask(string value) => string.IsNullOrEmpty(value) ? null :
        value.Length <= 6 ? "***" : "***" + value[^4..];

    private static MpCommerceResult Project<T>(T response, Func<T, object> project) where T : WxJsonResult
    {
        if (response == null) return new(null, "EMPTY");
        if (response.ErrorCodeValue != 0) return new(null, response.ErrorCodeValue.ToString());
        var summary = project(response);
        return new(summary, summary == null ? "EMPTY" : null);
    }
}

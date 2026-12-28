using Microsoft.EntityFrameworkCore;
using Senparc.Ncf.Core.Models;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;

[Table(Register.DATABASE_PREFIX + nameof(WeixinPaymentRecord))]
[Index(nameof(AccountId), nameof(MerchantId), nameof(Id))]
[Index(nameof(AccountId), nameof(OutTradeNo))]
[Index(nameof(AccountId), nameof(OutRefundNo))]
public sealed class WeixinPaymentRecord : EntityBase<int>
{
    public int AccountId { get; private set; }
    [Required, MaxLength(100)] public string MerchantId { get; private set; }
    [MaxLength(100)] public string SubMerchantId { get; private set; }
    [Required, MaxLength(32)] public string Operation { get; private set; }
    [MaxLength(64)] public string TransactionId { get; private set; }
    [MaxLength(64)] public string OutTradeNo { get; private set; }
    [MaxLength(64)] public string OutRefundNo { get; private set; }
    [MaxLength(64)] public string RefundId { get; private set; }
    [MaxLength(64)] public string State { get; private set; }
    public int? TotalFee { get; private set; }
    public int? RefundFee { get; private set; }
    [MaxLength(12)] public string Currency { get; private set; }

    private WeixinPaymentRecord() { }

    public WeixinPaymentRecord(int accountId, string merchantId, string subMerchantId, string operation,
        string transactionId, string outTradeNo, string outRefundNo, string refundId,
        string state, int? totalFee, int? refundFee, string currency)
    {
        AccountId = accountId;
        MerchantId = merchantId;
        SubMerchantId = string.IsNullOrWhiteSpace(subMerchantId) ? null : subMerchantId;
        Operation = operation;
        TransactionId = transactionId;
        OutTradeNo = outTradeNo;
        OutRefundNo = outRefundNo;
        RefundId = refundId;
        State = state;
        TotalFee = totalFee;
        RefundFee = refundFee;
        Currency = currency;
        SetUpdateTime();
    }
}

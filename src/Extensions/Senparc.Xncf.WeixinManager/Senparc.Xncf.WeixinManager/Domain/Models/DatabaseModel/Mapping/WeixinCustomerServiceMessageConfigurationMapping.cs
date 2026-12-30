using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Senparc.Ncf.Core.Models.DataBaseModel;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Mapping;

public sealed class WeixinCustomerServiceMessageConfigurationMapping
    : ConfigurationMappingWithIdBase<WeixinCustomerServiceMessage, int>
{
    public override void Configure(EntityTypeBuilder<WeixinCustomerServiceMessage> builder)
    {
        base.Configure(builder);
        builder.HasIndex(z => new { z.ConversationId, z.MessageAt });
        builder.HasIndex(z => new { z.MpAccountId, z.OpenId, z.MessageAt });
        builder.Property(z => z.Content)
            .HasColumnType(WeixinColumnTypeHelper.UnicodeLongText);
    }
}

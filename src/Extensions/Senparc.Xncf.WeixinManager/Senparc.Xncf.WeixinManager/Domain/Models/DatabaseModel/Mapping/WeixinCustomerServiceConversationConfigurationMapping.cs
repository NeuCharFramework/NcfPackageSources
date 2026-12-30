using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Senparc.Ncf.Core.Models.DataBaseModel;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Mapping;

public sealed class WeixinCustomerServiceConversationConfigurationMapping
    : ConfigurationMappingWithIdBase<WeixinCustomerServiceConversation, int>
{
    public override void Configure(EntityTypeBuilder<WeixinCustomerServiceConversation> builder)
    {
        base.Configure(builder);
        builder.HasIndex(z => new { z.MpAccountId, z.OpenId }).IsUnique();
        builder.HasIndex(z => new { z.MpAccountId, z.Status, z.LastMessageAt });
        builder.HasIndex(z => new { z.MpAccountId, z.AssignedAdminUserId, z.Status });
        builder.Property(z => z.LastMessagePreview)
            .HasColumnType(WeixinColumnTypeHelper.UnicodeLongText);
    }
}

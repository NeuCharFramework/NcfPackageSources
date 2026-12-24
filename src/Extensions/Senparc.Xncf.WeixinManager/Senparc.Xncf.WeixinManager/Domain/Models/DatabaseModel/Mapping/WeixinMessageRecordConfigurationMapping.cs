using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Senparc.Ncf.Core.Models.DataBaseModel;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Mapping
{
    public class WeixinMessageRecordConfigurationMapping : ConfigurationMappingWithIdBase<WeixinMessageRecord, int>
    {
        public override void Configure(EntityTypeBuilder<WeixinMessageRecord> builder)
        {
            base.Configure(builder);
            builder.Property(z => z.Content).HasColumnType("TEXT");
            builder.HasIndex(z => new { z.MpAccountId, z.OpenId, z.ReceivedAt });
            builder.HasIndex(z => new { z.MpAccountId, z.ProcessingStatus });
        }
    }
}

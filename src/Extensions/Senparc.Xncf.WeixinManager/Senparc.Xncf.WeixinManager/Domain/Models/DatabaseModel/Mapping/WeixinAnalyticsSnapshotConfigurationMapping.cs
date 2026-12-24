using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Senparc.Ncf.Core.Models.DataBaseModel;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Mapping
{
    public class WeixinAnalyticsSnapshotConfigurationMapping : ConfigurationMappingWithIdBase<WeixinAnalyticsSnapshot, int>
    {
        public override void Configure(EntityTypeBuilder<WeixinAnalyticsSnapshot> builder)
        {
            base.Configure(builder);
            builder.Property(z => z.DataJson).HasColumnType("TEXT");
            builder.HasIndex(z => new { z.MpAccountId, z.SnapshotDate, z.MetricType }).IsUnique();
        }
    }
}

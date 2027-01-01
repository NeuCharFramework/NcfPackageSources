/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinAnalyticsSnapshotConfigurationMapping.cs
    File description: EF mapping for official-account analytics snapshots.

    Created by: Senparc - 20261224

    Modified by: Senparc - 20261225
    Change description: Store analytics data in provider-appropriate Unicode long-text columns.

----------------------------------------------------------------*/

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
            builder.Property(z => z.DataJson).HasColumnType(WeixinColumnTypeHelper.UnicodeLongText);
            builder.HasIndex(z => new { z.MpAccountId, z.SnapshotDate, z.MetricType }).IsUnique();
        }
    }
}

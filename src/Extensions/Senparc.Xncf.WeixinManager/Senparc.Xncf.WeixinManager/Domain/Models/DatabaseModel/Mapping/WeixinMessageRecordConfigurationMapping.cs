/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinMessageRecordConfigurationMapping.cs
    File description: EF mapping for official-account message records.

    Created by: Senparc - 20261224

    Modified by: Senparc - 20261225
    Change description: Store message content in provider-appropriate Unicode long-text columns.

----------------------------------------------------------------*/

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
            builder.Property(z => z.Content).HasColumnType(WeixinColumnTypeHelper.UnicodeLongText);
            builder.HasIndex(z => new { z.MpAccountId, z.OpenId, z.ReceivedAt });
            builder.HasIndex(z => new { z.MpAccountId, z.ProcessingStatus });
        }
    }
}

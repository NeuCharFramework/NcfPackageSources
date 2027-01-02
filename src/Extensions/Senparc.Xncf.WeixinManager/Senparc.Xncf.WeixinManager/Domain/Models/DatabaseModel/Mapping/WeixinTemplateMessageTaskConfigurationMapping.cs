/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinTemplateMessageTaskConfigurationMapping.cs
    File description: EF mapping for official-account template message tasks.

    Created by: Senparc - 20261224

    Modified by: Senparc - 20261225
    Change description: Store template data in provider-appropriate Unicode long-text columns.

----------------------------------------------------------------*/

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Senparc.Ncf.Core.Models.DataBaseModel;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Mapping
{
    public class WeixinTemplateMessageTaskConfigurationMapping : ConfigurationMappingWithIdBase<WeixinTemplateMessageTask, int>
    {
        public override void Configure(EntityTypeBuilder<WeixinTemplateMessageTask> builder)
        {
            base.Configure(builder);
            builder.Property(z => z.DataJson).HasColumnType(WeixinColumnTypeHelper.UnicodeLongText);
            builder.HasIndex(z => new { z.MpAccountId, z.Status, z.AddTime });
        }
    }
}

/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinArticlePublishRecordConfigurationMapping.cs
    File description: EF mapping for article remote operation records.

    Created by: Senparc - 20261224

----------------------------------------------------------------*/

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Senparc.Ncf.Core.Models.DataBaseModel;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Mapping
{
    public class WeixinArticlePublishRecordConfigurationMapping : ConfigurationMappingWithIdBase<WeixinArticlePublishRecord, int>
    {
        public override void Configure(EntityTypeBuilder<WeixinArticlePublishRecord> builder)
        {
            base.Configure(builder);
            builder.HasIndex(z => new { z.MpAccountId, z.WeixinArticleId, z.AddTime });
            builder.HasIndex(z => z.Status);
        }
    }
}

/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: WeixinArticleVersionConfigurationMapping.cs
    File description: EF mapping for article versions.

    Created by: Senparc - 20261224

    Modified by: Senparc - 20261225
    Change description: Store article content in provider-appropriate Unicode long-text columns.

----------------------------------------------------------------*/

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Senparc.Ncf.Core.Models.DataBaseModel;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Mapping
{
    public class WeixinArticleVersionConfigurationMapping : ConfigurationMappingWithIdBase<WeixinArticleVersion, int>
    {
        public override void Configure(EntityTypeBuilder<WeixinArticleVersion> builder)
        {
            base.Configure(builder);
            builder.HasIndex(z => new { z.WeixinArticleId, z.VersionNo }).IsUnique();
            builder.Property(z => z.ContentHtml).HasColumnType(WeixinColumnTypeHelper.UnicodeLongText);
        }
    }
}

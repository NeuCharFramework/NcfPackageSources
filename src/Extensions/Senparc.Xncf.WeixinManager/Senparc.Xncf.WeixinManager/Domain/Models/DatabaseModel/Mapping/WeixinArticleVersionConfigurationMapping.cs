/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinArticleVersionConfigurationMapping.cs
    File description: EF mapping for article versions.

    Created by: Senparc - 20261224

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
            builder.Property(z => z.ContentHtml).HasColumnType("TEXT");
        }
    }
}

/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinArticleConfigurationMapping.cs
    File description: EF mapping for official-account articles.

    Created by: Senparc - 20261224

----------------------------------------------------------------*/

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Senparc.Ncf.Core.Models.DataBaseModel;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Mapping
{
    public class WeixinArticleConfigurationMapping : ConfigurationMappingWithIdBase<WeixinArticle, int>
    {
        public override void Configure(EntityTypeBuilder<WeixinArticle> builder)
        {
            base.Configure(builder);
            builder.HasIndex(z => new { z.MpAccountId, z.Status, z.LastUpdateTime });
            builder.HasIndex(z => new { z.MpAccountId, z.GroupKey, z.SortOrder });
            builder.HasMany(z => z.Versions)
                .WithOne(z => z.Article)
                .HasForeignKey(z => z.WeixinArticleId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}

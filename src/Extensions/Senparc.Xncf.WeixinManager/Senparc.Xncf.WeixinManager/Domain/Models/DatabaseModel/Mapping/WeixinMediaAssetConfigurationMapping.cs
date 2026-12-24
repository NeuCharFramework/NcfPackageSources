/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinMediaAssetConfigurationMapping.cs
    File description: EF mapping for official-account media metadata.

    Created by: Senparc - 20261224

----------------------------------------------------------------*/

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Senparc.Ncf.Core.Models.DataBaseModel;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Mapping
{
    public class WeixinMediaAssetConfigurationMapping : ConfigurationMappingWithIdBase<WeixinMediaAsset, int>
    {
        public override void Configure(EntityTypeBuilder<WeixinMediaAsset> builder)
        {
            base.Configure(builder);
            builder.HasIndex(z => new { z.MpAccountId, z.MediaType, z.Status });
            builder.HasIndex(z => new { z.MpAccountId, z.RemoteMediaId });
        }
    }
}

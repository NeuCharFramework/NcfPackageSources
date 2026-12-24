/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinMenuVersionConfigurationMapping.cs
    File description: EF mapping for official-account menu versions.

    Created by: Senparc - 20261224

----------------------------------------------------------------*/

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Core.Models.DataBaseModel;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Mapping
{
    public class WeixinMenuVersionConfigurationMapping : ConfigurationMappingWithIdBase<WeixinMenuVersion, int>
    {
        public override void Configure(EntityTypeBuilder<WeixinMenuVersion> builder)
        {
            base.Configure(builder);
            var databaseType = DatabaseConfigurationFactory.Instance.Current?.MultipleDatabaseType;
            var menuJsonColumnType = databaseType switch
            {
                MultipleDatabaseType.Dm => "NCLOB",
                MultipleDatabaseType.SqlServer => "nvarchar(max)",
                _ => "TEXT"
            };
            builder.Property(z => z.MenuJson).HasColumnType(menuJsonColumnType);
            builder.HasIndex(z => new { z.MpAccountId, z.VersionNo }).IsUnique();
            builder.HasIndex(z => new { z.MpAccountId, z.Status });
        }
    }
}

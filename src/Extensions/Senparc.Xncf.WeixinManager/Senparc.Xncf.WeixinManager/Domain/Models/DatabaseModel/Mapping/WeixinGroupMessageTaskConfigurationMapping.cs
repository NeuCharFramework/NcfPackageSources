using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Senparc.Ncf.Core.Models.DataBaseModel;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Mapping
{
    public class WeixinGroupMessageTaskConfigurationMapping : ConfigurationMappingWithIdBase<WeixinGroupMessageTask, int>
    {
        public override void Configure(EntityTypeBuilder<WeixinGroupMessageTask> builder)
        {
            base.Configure(builder);
            builder.HasIndex(z => new { z.MpAccountId, z.Status, z.AddTime });
            builder.Property(z => z.TargetOpenIds)
                .HasColumnType(WeixinColumnTypeHelper.UnicodeLongText);
        }
    }
}

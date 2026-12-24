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
            builder.Property(z => z.DataJson).HasColumnType("TEXT");
            builder.HasIndex(z => new { z.MpAccountId, z.Status, z.AddTime });
        }
    }
}

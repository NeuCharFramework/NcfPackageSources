using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Senparc.Ncf.Core.Models.DataBaseModel;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Mapping
{
    public class WeixinAuditLogConfigurationMapping : ConfigurationMappingWithIdBase<WeixinAuditLog, int>
    {
        public override void Configure(EntityTypeBuilder<WeixinAuditLog> builder)
        {
            base.Configure(builder);
            builder.HasIndex(z => new { z.AccountId, z.AddTime });
            builder.HasIndex(z => z.Action);
        }
    }
}

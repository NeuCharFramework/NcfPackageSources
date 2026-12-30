/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinColumnTypeHelper.cs
    File description: Provides provider-specific Unicode text column types.

    Created by: Senparc - 20261225

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Core.Models.DataBaseModel;

namespace Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Mapping
{
    internal static class WeixinColumnTypeHelper
    {
        public static string UnicodeLongText
        {
            get
            {
                var databaseType = DatabaseConfigurationFactory.Instance.Current?.MultipleDatabaseType;
                return databaseType switch
                {
                    MultipleDatabaseType.Dm => "NCLOB",
                    MultipleDatabaseType.Oracle => "NCLOB",
                    MultipleDatabaseType.SqlServer => "nvarchar(max)",
                    MultipleDatabaseType.MySql => "LONGTEXT",
                    _ => "TEXT"
                };
            }
        }
    }
}

using Microsoft.Extensions.DependencyInjection;
using Senparc.Ncf.Database;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.XncfBase.Database;
using System;
using System.IO;
using Microsoft.AspNetCore.Builder;

namespace Senparc.Xncf.NeuChar.Domain.Models
{
    [MultipleMigrationDbContext(MultipleDatabaseType.Sqlite, typeof(Register))]
    public class NeuCharSenparcEntities_Sqlite : NeuCharSenparcEntities
    {
        public NeuCharSenparcEntities_Sqlite(DbContextOptions<NeuCharSenparcEntities_Sqlite> dbContextOptions) : base(dbContextOptions)
        {
        }

    }


    /// <summary>
    /// design-time DbContext creation (used only to create Code-First database migrations during development; not executed in production)
    /// <para>1、switch to Debug mode</para>
    /// <para>2、run：PM> add-migration [updatename] -c NeuCharSenparcEntities_Sqlite -o Domain/Migrations/Migrations.Sqlite </para>
    /// </summary>
    public class SenparcDbContextFactory_Sqlite : SenparcDesignTimeDbContextFactoryBase<NeuCharSenparcEntities_Sqlite, Register>
    {
        static SenparcDbContextFactory_Sqlite()
        {
            SenparcDbContextFactoryConfig.EnsureDatabaseConfiguration(
                "Senparc.Ncf.Database.Sqlite.SqliteMemoryDatabaseConfiguration, Senparc.Ncf.Database.Sqlite");
        }

        protected override Action<IApplicationBuilder> AppAction => app =>
        {
            //specify another database
            app.UseNcfDatabase("Senparc.Ncf.Database.Sqlite", "Senparc.Ncf.Database.Sqlite", "SqliteMemoryDatabaseConfiguration");
        };

        public SenparcDbContextFactory_Sqlite() : base(SenparcDbContextFactoryConfig.RootDirectoryPath)
        {
        }

        public override NeuCharSenparcEntities_Sqlite CreateDbContext(string[] args)
        {
            SenparcDbContextFactoryConfig.EnsureDatabaseConfiguration(
                "Senparc.Ncf.Database.Sqlite.SqliteMemoryDatabaseConfiguration, Senparc.Ncf.Database.Sqlite");
            return base.CreateDbContext(args);
        }
    }
}

using Microsoft.Extensions.DependencyInjection;
using Senparc.Ncf.Database;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.XncfBase.Database;
using System;
using System.IO;
using Microsoft.AspNetCore.Builder;

namespace Senparc.Xncf.NeuChar.Domain.Models
{
    [MultipleMigrationDbContext(MultipleDatabaseType.SqlServer, typeof(Register))]
    public class NeuCharSenparcEntities_SqlServer : NeuCharSenparcEntities
    {
        public NeuCharSenparcEntities_SqlServer(DbContextOptions<NeuCharSenparcEntities_SqlServer> dbContextOptions) : base(dbContextOptions)
        {
        }
    }


    /// <summary>
    /// design-time DbContext creation (used only to create Code-First database migrations during development; not executed in production)
    /// <para>1、switch to Debug mode</para>
    /// <para>2、run：PM> add-migration [updatename] -c NeuCharSenparcEntities_SqlServer -o Domain/Migrations/Migrations.SqlServer </para>
    /// </summary>
    public class SenparcDbContextFactory_SqlServer : SenparcDesignTimeDbContextFactoryBase<NeuCharSenparcEntities_SqlServer, Register>
    {
        static SenparcDbContextFactory_SqlServer()
        {
            SenparcDbContextFactoryConfig.EnsureDatabaseConfiguration(
                "Senparc.Ncf.Database.SqlServer.SqlServerDatabaseConfiguration, Senparc.Ncf.Database.SqlServer");
        }

        protected override Action<IApplicationBuilder> AppAction => app =>
        {
            //specify another database
            app.UseNcfDatabase("Senparc.Ncf.Database.SqlServer", "Senparc.Ncf.Database.SqlServer", "SqlServerDatabaseConfiguration");
        };

        public SenparcDbContextFactory_SqlServer() : base(SenparcDbContextFactoryConfig.RootDirectoryPath)
        {
        }

        public override NeuCharSenparcEntities_SqlServer CreateDbContext(string[] args)
        {
            SenparcDbContextFactoryConfig.EnsureDatabaseConfiguration(
                "Senparc.Ncf.Database.SqlServer.SqlServerDatabaseConfiguration, Senparc.Ncf.Database.SqlServer");
            return base.CreateDbContext(args);
        }
    }
}

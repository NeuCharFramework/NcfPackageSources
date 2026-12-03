using Microsoft.Extensions.DependencyInjection;
using Senparc.Ncf.Database;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.XncfBase.Database;
using System;
using System.IO;
using Microsoft.AspNetCore.Builder;

namespace Senparc.Xncf.NeuCharChat.Domain.Models
{
    [MultipleMigrationDbContext(MultipleDatabaseType.PostgreSQL, typeof(Register))]
    public class NeuCharChatSenparcEntities_PostgreSQL : NeuCharChatSenparcEntities
    {
        public NeuCharChatSenparcEntities_PostgreSQL(DbContextOptions<NeuCharChatSenparcEntities_PostgreSQL> dbContextOptions) : base(
            dbContextOptions)
        {
        }
    }


    /// <summary>
    /// design-time DbContext creation (used only to create Code-First database migrations during development; not executed in production)
    /// <para>1、switch to Debug mode</para>
    /// <para>2、run：PM> add-migration [updatename] -c NeuCharChatSenparcEntities_PostgreSQL -o Migrations/Migrations.PostgreSQL </para>
    /// </summary>
    public class SenparcDbContextFactory_PostgreSQL : SenparcDesignTimeDbContextFactoryBase<NeuCharChatSenparcEntities_PostgreSQL, Register>
    {
        static SenparcDbContextFactory_PostgreSQL()
        {
            SenparcDbContextFactoryConfig.EnsureDatabaseConfiguration(
                "Senparc.Ncf.Database.PostgreSQL.PostgreSQLDatabaseConfiguration, Senparc.Ncf.Database.PostgreSQL");
        }

        protected override Action<IApplicationBuilder> AppAction => app =>
        {
            //specify another database
            app.UseNcfDatabase("Senparc.Ncf.Database.PostgreSQL", "Senparc.Ncf.Database.PostgreSQL", "PostgreSQLDatabaseConfiguration");
        };

        public SenparcDbContextFactory_PostgreSQL() : base(SenparcDbContextFactoryConfig.RootDirectoryPath)
        {
        }

        public override NeuCharChatSenparcEntities_PostgreSQL CreateDbContext(string[] args)
        {
            SenparcDbContextFactoryConfig.EnsureDatabaseConfiguration(
                "Senparc.Ncf.Database.PostgreSQL.PostgreSQLDatabaseConfiguration, Senparc.Ncf.Database.PostgreSQL");
            return base.CreateDbContext(args);
        }
    }
}

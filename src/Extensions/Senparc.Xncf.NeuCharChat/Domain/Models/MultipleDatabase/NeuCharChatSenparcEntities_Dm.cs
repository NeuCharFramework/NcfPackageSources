using Microsoft.Extensions.DependencyInjection;
using Senparc.Ncf.Database;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.XncfBase.Database;
using System;
using System.IO;
using Microsoft.AspNetCore.Builder;

namespace Senparc.Xncf.NeuCharChat.Domain.Models
{
    [MultipleMigrationDbContext(MultipleDatabaseType.Dm, typeof(Register))]
    public class NeuCharChatSenparcEntities_Dm : NeuCharChatSenparcEntities
    {
        public NeuCharChatSenparcEntities_Dm(DbContextOptions<NeuCharChatSenparcEntities_Dm> dbContextOptions) : base(dbContextOptions)
        {
        }
    }


    /// <summary>
    /// design-time DbContext creation (used only to create Code-First database migrations during development; not executed in production)
    /// <para>1、switch to Debug mode</para>
    /// <para>2、run：PM> add-migration [updatename] -c NeuCharChatSenparcEntities_Dm -o Domain/Migrations/Migrations.Dm </para>
    /// </summary>
    public class SenparcDbContextFactory_Dm : SenparcDesignTimeDbContextFactoryBase<NeuCharChatSenparcEntities_Dm, Register>
    {
        static SenparcDbContextFactory_Dm()
        {
            SenparcDbContextFactoryConfig.EnsureDatabaseConfiguration(
                "Senparc.Ncf.Database.Dm.DmDatabaseConfiguration, Senparc.Ncf.Database.Dm");
        }

        protected override Action<IApplicationBuilder> AppAction => app =>
        {
            //specify another database
            app.UseNcfDatabase("Senparc.Ncf.Database.Dm", "Senparc.Ncf.Database.Dm", "DmDatabaseConfiguration");
        };

        public SenparcDbContextFactory_Dm() : base(SenparcDbContextFactoryConfig.RootDirectoryPath)
        {
        }

        public override NeuCharChatSenparcEntities_Dm CreateDbContext(string[] args)
        {
            SenparcDbContextFactoryConfig.EnsureDatabaseConfiguration(
                "Senparc.Ncf.Database.Dm.DmDatabaseConfiguration, Senparc.Ncf.Database.Dm");
            return base.CreateDbContext(args);
        }
    }
}

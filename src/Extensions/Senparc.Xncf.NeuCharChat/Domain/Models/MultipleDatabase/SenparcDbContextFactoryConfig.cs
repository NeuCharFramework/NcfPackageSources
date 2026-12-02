using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Senparc.Ncf.Core.Models;

namespace Senparc.Xncf.NeuCharChat.Domain.Models
{
    /// <summary>
    /// shared configuration for SenparcDbContextFactory
    /// </summary>
    public static class SenparcDbContextFactoryConfig
    {
        private static string _rootDirectoryPath = null;

        /// <summary>
        /// used to find the App_Data folder and then locate the database connection-string configuration
        /// </summary>
        public static string RootDirectoryPath
        {
            get
            {
                if (_rootDirectoryPath == null)
                {
                    for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
                    {
                        foreach (var webPath in new[]
                        {
                            Path.Combine(directory.FullName, "Senparc.Web"),
                            Path.Combine(directory.FullName, "tools", "NcfWebAdminBaseline", "Senparc.Web")
                        })
                        {
                            if (!File.Exists(Path.Combine(webPath, "appsettings.json"))) continue;
                            _rootDirectoryPath = webPath;
                            return _rootDirectoryPath;
                        }
                    }
                    throw new InvalidOperationException("Design-time Senparc.Web configuration was not found.");
                }

                return _rootDirectoryPath;
            }
        }

        public static void EnsureDatabaseConfiguration(string typeName)
        {
            var type = Type.GetType(typeName, throwOnError: true);
            var configuration = Activator.CreateInstance(type) as IDatabaseConfiguration
                ?? throw new InvalidOperationException(
                    $"Database configuration type is invalid: {typeName}");
            DatabaseConfigurationFactory.Instance.Current = configuration;
        }
    }
}

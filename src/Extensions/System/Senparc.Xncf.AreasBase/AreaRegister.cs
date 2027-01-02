/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: AreaRegister.cs
    File description: AreaRegister related implementation

    Created by: Senparc - 20211215

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261119
    Change description: v0.13.14 Updated module behavior, localization metadata, and English source comments

    Modified by: Senparc - 20261127
    Change description: v0.13.14.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261227
    Change description: v1.0.2-preview.3 Extend Senparc.Xncf.AreasBase capabilities and integration behavior.

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Senparc.CO2NET.Exceptions;
using Senparc.CO2NET.Extensions;
using Senparc.CO2NET.Trace;
using Senparc.Ncf.Core.Areas;
using Senparc.Ncf.Core.AssembleScan;
using Senparc.Ncf.Core.Config;
using Senparc.Ncf.Core.Exceptions;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Database;
using Senparc.Ncf.XncfBase;
using System;
using System.Linq;
using System.Text.Json.Serialization;

namespace Senparc.Xncf.AreasBase
{
    /// <summary>
    /// Provides startup helpers for discovering XNCF area registrations and configuring
    /// their Razor Pages and MVC services.
    /// </summary>
    public static class AreaRegister
    {
        /// <summary>
        /// Applies every discovered <see cref="IAreaRegister"/> authorization configuration.
        /// </summary>
        /// <param name="builder">The MVC builder receiving area configuration.</param>
        /// <param name="env">The current web-host environment.</param>
        /// <param name="eachRegsiterAction">Optional callback invoked for each discovered area registration.</param>
        /// <returns>The configured MVC builder.</returns>
        public static IMvcBuilder AddNcfAreas(this IMvcBuilder builder, /*Microsoft.Extensions.Hosting.IHostEnvironment*/IWebHostEnvironment env, Action<IAreaRegister> eachRegsiterAction = null)
        {
            //Console.WriteLine("XncfRegisterManager:"+ XncfRegisterManager.RegisterList.Select(z=>z.Name).ToJson(true));
            var areaRegisters = XncfRegisterManager.RegisterList.Where(z => z is IAreaRegister).ToArray();

            foreach (var register in areaRegisters)
            {
                var areaRegister = register as IAreaRegister;

                Console.WriteLine("[IAreaRegister] " + register.Name);
                // XNCF area assemblies are discovered dynamically and are not
                // guaranteed to be included by the host entry assembly's
                // default Razor application parts. Register each area assembly
                // before applying its route and authorization conventions so
                // Url.Page can resolve its pages from other assemblies.
                builder.AddApplicationPart(register.GetType().Assembly);
                Console.WriteLine("[IAreaRegister] run AuthorizeConfig:" + areaRegister.AreaPageMenuTree.FirstOrDefault()?.Url);

                areaRegister.AuthorizeConfig(builder, env);

                Console.WriteLine("[IAreaRegister] run AuthorizeConfig finished:" + areaRegister.AreaPageMenuTree.FirstOrDefault()?.Url);

                eachRegsiterAction?.Invoke(areaRegister);
            }


            //AssembleScanHelper.AddAssembleScanItem(assembly =>
            //{
            //    try
            //    {

            //        if (assembly.FullName.StartsWith("Microsoft.Data.SqlClient"))
            //        {
            //            return;
            //        }

            //        var areaRegisterTypes = assembly.GetTypes()
            //                    .Where(z => z.GetInterface(nameof(IAreaRegister)) != null)
            //                    .ToArray();
            //        foreach (var registerType in areaRegisterTypes)
            //        {
            //            Console.WriteLine("[areaRegisterTypes] " + registerType.FullName);
            //            var register = Activator.CreateInstance(registerType, true) as IAreaRegister;
            //            if (register != null)
            //            {
            //                Console.WriteLine("[areaRegisterTypes] run AuthorizeConfig:" + register.AreaPageMenuItems.FirstOrDefault()?.Url);



            //                Console.WriteLine("[areaRegisterTypes] run AuthorizeConfig finished:" + register.AreaPageMenuItems.FirstOrDefault()?.Url);


            //            }
            //            else
            //            {

            //            }
            //        }
            //    }
            //    catch (Exception ex)
            //    {

            //        var message = ex.ToString();
            //        Console.WriteLine(title);
            //        Console.WriteLine(message);
            //        SenparcTrace.SendCustomLog(title, message);
            //    }
            //}, true);

            //all AuthorizeConfig methodalreadyexecutecomplete
            Ncf.Core.Config.SiteConfig.NcfCoreState.AllAuthorizeConfigApplied = true;


            return builder;
        }

        /// <summary>
        /// Starts the NCF web engine, registers Razor Pages, and applies discovered area configurations.
        /// </summary>
        /// <param name="services">The application service collection.</param>
        /// <param name="configuration">The application configuration.</param>
        /// <param name="env">The current web-host environment.</param>
        /// <param name="dllFilePatterns">Optional assembly-name filters used during scanning.</param>
        /// <param name="addRazorPagesConfig">Optional Razor Pages configuration callback.</param>
        /// <param name="eachRegsiterAction">Optional callback invoked for each area registration.</param>
        /// <returns>The startup diagnostic log.</returns>
        public static string StartWebEngine(this IServiceCollection services, IConfiguration configuration, IWebHostEnvironment env,
            string[] dllFilePatterns,
            Action<RazorPagesOptions>? addRazorPagesConfig = null,
            Action<IAreaRegister> eachRegsiterAction = null)
        {
            var builder = services.AddRazorPages(addRazorPagesConfig)

             .AddNcfAreas(env, eachRegsiterAction)
             //.AddJsonOptions(options =>
             //{
             //    options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.Preserve;
             //})
             ;
            Console.WriteLine("临时：StartWebEngine");
            return services.StartNcfEngine(configuration, env, dllFilePatterns);
        }


        /// <summary>
        /// Starts the NCF web engine and configures Razor Pages through a WebApplicationBuilder.
        /// </summary>
        /// <param name="builder">The WebApplicationBuilder being configured.</param>
        /// <param name="dllFilePatterns">Optional assembly-name filters used during scanning.</param>
        /// <param name="addRazorPagesConfig">Optional Razor Pages configuration callback.</param>
        /// <param name="eachRegsiterAction">Optional callback invoked for each area registration.</param>
        /// <returns>The startup diagnostic log.</returns>
        public static string StartWebEngine(this WebApplicationBuilder builder,
                string[] dllFilePatterns,
                Action<RazorPagesOptions>? addRazorPagesConfig = null,
                Action<IAreaRegister> eachRegsiterAction = null)
        {
            var services = builder.Services;

            var startEngineLog = services.StartNcfEngine(builder.Configuration, builder.Environment, dllFilePatterns);


            var mvcBuilder = services.AddRazorPages(addRazorPagesConfig)

                            .AddNcfAreas(builder.Environment, eachRegsiterAction);

            return startEngineLog;
        }
    }
}

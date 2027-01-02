/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Register.Middleware.cs
    File description: Register.Middleware related implementation

    Created by: Senparc - 20250712

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20260731
    Change description: v0.24.0-preview5 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.25.1 Localized Weixin account and administration surfaces

    Modified by: Senparc - 20261127
    Change description: v0.25.1.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20270102
    Change description: Add the account-name fallback route for the built-in production MessageHandler.

----------------------------------------------------------------*/

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using Senparc.CO2NET.Trace;
using Senparc.Ncf.XncfBase;
using Senparc.NeuChar.Context;
using Senparc.NeuChar.Entities;
using Senparc.NeuChar.MessageHandlers;
using Senparc.NeuChar.Middlewares;
using Senparc.Weixin.Entities;
using Senparc.Weixin.Exceptions;
using Senparc.Weixin.MP.Entities.Request;
using Senparc.Weixin.MP.MessageHandlers.Middleware;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.WeixinManager.Domain.Services;
using Senparc.Xncf.WeixinManager.MessageHandler;

namespace Senparc.Xncf.WeixinManager
{
    public partial class Register : IXncfMiddleware
    {
        public static ConcurrentDictionary<string, Type> MpMessageHandlerNames = new ConcurrentDictionary<string, Type>();

        /// <summary>
        /// Builds a message-handler factory that creates the requested Weixin message handler
        /// inside a scoped service provider and applies the account's runtime settings.
        /// </summary>
        /// <typeparam name="TMC">The message-context implementation.</typeparam>
        /// <param name="mpAccountDtoFunc">Resolves the account configuration for the current scope.</param>
        /// <param name="mpMessageHandlerType">The handler type requiring the standard constructor.</param>
        /// <returns>A factory that creates a typed Weixin message handler.</returns>
        /// <exception cref="Exception">Thrown when the handler cannot be constructed with the required signature.</exception>
        public static Func<Stream, PostModel, int, IServiceProvider, MessageHandler<TMC, IRequestMessageBase, IResponseMessageBase>>
            BuildMessageHandlerFunc<TMC>(Func<IServiceProvider, MpAccountDto> mpAccountDtoFunc, Type mpMessageHandlerType)
                where TMC : class, IMessageContext<IRequestMessageBase, IResponseMessageBase>, new()
        {
            Func<Stream, PostModel, int, IServiceProvider, MessageHandler<TMC, IRequestMessageBase, IResponseMessageBase>> 
            messageHandlerFunc = (stream, postModel, maxRecordCount, services) =>
            {
                try
                {
                    using (var middlewareScope = services.CreateScope())
                    {
                        var mpAccountDto = mpAccountDtoFunc(middlewareScope.ServiceProvider);
                        var mpAccountService = middlewareScope.ServiceProvider.GetRequiredService<MpAccountService>();
                        var mpAccount = mpAccountService.GetAccount(mpAccountDto.Id);
                        var credentials = mpAccountService.GetCredentials(mpAccount);

                        var senparcWeixinSetting = new SenparcWeixinSetting();
                        senparcWeixinSetting.WeixinAppId = credentials.AppId;
                        senparcWeixinSetting.WeixinAppSecret = credentials.AppSecret;
                        senparcWeixinSetting.Token = credentials.Token;
                        senparcWeixinSetting.EncodingAESKey = credentials.EncodingAESKey;


                        Senparc.Weixin.Config.SenparcWeixinSetting[$"DynamicMP-{mpAccountDto.Id}"] = senparcWeixinSetting;


                        var messageHandler = Activator.CreateInstance(mpMessageHandlerType, new object[] { mpAccountDto, stream, postModel, maxRecordCount, services });

                        return messageHandler as MessageHandler<TMC, IRequestMessageBase, IResponseMessageBase>;
                    }
                }
                catch (Exception ex)
                {
                    throw new Exception(WeixinManagerResource.Format(
                        "Error.MessageHandlerConstructor",
                        "{0} must provide a constructor with the following parameter order: (MpAccountDto mpAccountDto, Stream inputStream, PostModel postModel, int maxRecordCount, IServiceProvider serviceProvider)",
                        mpMessageHandlerType.FullName), ex);
                }
            };
            return messageHandlerFunc;
        }

        #region Legacy section

        /// <summary>
        /// Discovers attributed Weixin message handlers and registers the module middleware
        /// that dispatches inbound messages to the matching handler.
        /// </summary>
        /// <param name="app">The application builder.</param>
        /// <returns>The configured application builder.</returns>
        public IApplicationBuilder UseMiddleware(IApplicationBuilder app)
        {
            try
            {
                //using (var scope = app.ApplicationServices.CreateScope())

                var messageHandlerTypes = AppDomain.CurrentDomain.GetAssemblies()
                                    .SelectMany(a =>
                                    {
                                        try
                                        {
                                            var aTypes = a.GetTypes();
                                            return aTypes.Where(t =>
                                            {
                                                var attr = t.GetCustomAttributes(false).FirstOrDefault(z => z is MpMessageHandlerAttribute) as MpMessageHandlerAttribute;
                                                if (attr != null)
                                                {
                                                    MpMessageHandlerNames[attr.Name] = t;
                                                    return true;
                                                }
                                                return false;
                                            }
                                                 //!t.IsAbstract &&
                                                 //t is IMessageHandler &&
                                                 );
                                        }
                                        catch
                                        {
                                            return new List<Type>();
                                        }
                                    });

                SenparcTrace.SendCustomLog("Senparc.Xncf.WeixinManager 搜索 MessageHandler", $"搜索到 {messageHandlerTypes.Count()} 个");

                Func<IServiceProvider, MpAccountDto> mpAccountDtoFunc = serviceProvider =>
                {
                    var httpCotextAssessor = serviceProvider.GetRequiredService<IHttpContextAccessor>();
                    var httpContext = httpCotextAssessor.HttpContext;
                    var param = httpContext.Request.Query["parameter"].ToString();

                    if (!int.TryParse(param, out int mpAccountId))
                    {
                        throw new WeixinException(WeixinManagerResource.Get("Error.InvalidId", "Invalid ID."));
                    }

                    var mpAccountService = serviceProvider.GetRequiredService<MpAccountService>();
                    var mpAccountDto = mpAccountService.GetMpAccount(mpAccountId);

                    return mpAccountDto;
                };

                foreach (var mpMessageHandlerNamePair in MpMessageHandlerNames)
                {
                    try
                    {
                        var mpMessageHandlerName = mpMessageHandlerNamePair.Key;
                        var mpMessageHandlerType = mpMessageHandlerNamePair.Value;


                        var messageContextGenericType = mpMessageHandlerType.BaseType.GetGenericArguments().First();






                        var messageHandlerFuncMethodInfo = this.GetType().GetMethod(nameof(BuildMessageHandlerFunc), System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                        var messageHandlerFuncGenericMethodInfo = messageHandlerFuncMethodInfo.MakeGenericMethod(messageContextGenericType);
                        var messageHandlerFunc = messageHandlerFuncGenericMethodInfo.Invoke(null,
                                new object[] { mpAccountDtoFunc, mpMessageHandlerType });


                        var mpUrl = new PathString($"/WeixinMp/{mpMessageHandlerName}");


                        var optionsAction = CreateMessageHandlerOptions(mpAccountDtoFunc);


                        var messageHandlerMiddlewareExType = typeof(Senparc.Weixin.MP.MessageHandlers.Middleware.MessageHandlerMiddlewareExtension);
                        var useMessageHandlerForMpMethodInfo = messageHandlerMiddlewareExType.GetMethod("UseMessageHandlerForMp", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                        var useMessageHandlerForMpGenericMethodInfo = useMessageHandlerForMpMethodInfo.MakeGenericMethod(messageContextGenericType);

                        //invoke app.UseMessageHandlerForMp() extensionmethod
                        useMessageHandlerForMpGenericMethodInfo.Invoke(null, new object[] { app, mpUrl, messageHandlerFunc, optionsAction });

                        #region Legacy section

                        //app.UseMessageHandlerForMp($"/WeixinMp/{mpMessageHandlerName}", messageHandlerFunc, options =>
                        //{


                        //    #region configure SenparcWeixinSetting parameters to provide Token, EncodingAESKey, and related values automatically


                        //    options.AccountSettingFunc = context =>
                        //    {
                        //        var senparcWeixinSetting = new SenparcWeixinSetting();

                        //        var mpAccountDto = mpAccountDtoFunc(context.RequestServices);

                        //        senparcWeixinSetting.WeixinAppId = mpAccountDto.AppId;
                        //        senparcWeixinSetting.WeixinAppSecret = mpAccountDto.AppSecret;
                        //        senparcWeixinSetting.Token = mpAccountDto.Token;
                        //        senparcWeixinSetting.EncodingAESKey = mpAccountDto.EncodingAESKey;
                        //        return senparcWeixinSetting;

                        //    };




                        //    //Config.SenparcWeixinSetting["<Your SenparcWeixinSetting's name filled with Token, AppId and EncodingAESKey>"]; 



                        //    #endregion


                        //    options.DefaultMessageHandlerAsyncEvent = DefaultMessageHandlerAsyncEvent.SelfSynicMethod;


                        //    options.AggregateExceptionCatch = ex =>
                        //    {


                        //    };
                        //});

                        #endregion
                    }
                    catch (Exception ex)
                    {
                        SenparcTrace.BaseExceptionLog(ex);
                        throw;
                    }
                }

                var builtInAccountResolver = new Func<IServiceProvider, MpAccountDto>(serviceProvider =>
                {
                    var account = mpAccountDtoFunc(serviceProvider);
                    var httpContext = serviceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext;
                    var routeName = httpContext?.Request.Path.Value?.Trim('/');
                    if (string.IsNullOrWhiteSpace(routeName) ||
                        !string.Equals(routeName, account?.Name, StringComparison.Ordinal))
                    {
                        throw new WeixinException(WeixinManagerResource.Get(
                            "Error.InvalidId",
                            "The callback path does not match the selected official account."));
                    }

                    return account;
                });
                var builtInHandler = BuildMessageHandlerFunc<WechatAiContext>(
                    builtInAccountResolver,
                    typeof(BuiltInMpMessageHandler));
                app.UseMessageHandlerForMp<WechatAiContext>(
                    new PathString("/WeixinMp"),
                    builtInHandler,
                    CreateMessageHandlerOptions(builtInAccountResolver));

                return app;

            }
            catch (Exception ex)
            {
                SenparcTrace.SendCustomLog("Senparc.Xncf.WeixinManager IXncfMiddleware 异常", ex.Message);
                SenparcTrace.BaseExceptionLog(ex);
                throw;
            }
        }

        private static Action<MessageHandlerMiddlewareOptions<ISenparcWeixinSettingForMP>>
            CreateMessageHandlerOptions(Func<IServiceProvider, MpAccountDto> mpAccountDtoFunc)
        {
            return options =>
            {
                options.AccountSettingFunc = context =>
                {
                    var mpAccountDto = mpAccountDtoFunc(context.RequestServices);
                    var mpAccountService = context.RequestServices.GetRequiredService<MpAccountService>();
                    var mpAccount = mpAccountService.GetAccount(mpAccountDto.Id);
                    var credentials = mpAccountService.GetCredentials(mpAccount);

                    return new SenparcWeixinSetting
                    {
                        WeixinAppId = credentials.AppId,
                        WeixinAppSecret = credentials.AppSecret,
                        Token = credentials.Token,
                        EncodingAESKey = credentials.EncodingAESKey
                    };
                };
                options.DefaultMessageHandlerAsyncEvent = DefaultMessageHandlerAsyncEvent.SelfSynicMethod;
                options.AggregateExceptionCatch = _ => false;
            };
        }

        #endregion


    }
}

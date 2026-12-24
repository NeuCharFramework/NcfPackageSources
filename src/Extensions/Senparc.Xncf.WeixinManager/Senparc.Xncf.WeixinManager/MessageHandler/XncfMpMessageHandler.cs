/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: XncfMpMessageHandler.cs
    File description: XncfMpMessageHandler related implementation

    Created by: Senparc - 20250712

    Modified by: Senparc - 20260702
    Change description: v0.11.0-preview2 synchronize changes within the master/main baseline and complete recursive dependency version handling

    Modified by: Senparc - 20261021
    Change description: v0.24.16 Updated module behavior and related support.

    Modified by: Senparc - 20261103
    Change description: v0.24.16 add AITokenUsageRecorder and related services for token usage tracking

    Modified by: Senparc - 20261119
    Change description: v0.25.1 Localized Weixin account and administration surfaces

    Modified by: Senparc - 20261127
    Change description: v0.25.1.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Senparc.AI.Entities;
using Senparc.AI.AgentKernel;
using Senparc.CO2NET.Extensions;
using Senparc.CO2NET.MessageQueue;
using Senparc.NeuChar.App.AppStore;
using Senparc.NeuChar.Context;
using Senparc.NeuChar.Entities;
using Senparc.Ncf.Service;
using Senparc.Weixin.MP.Entities;
using Senparc.Weixin.MP.Entities.Request;
using Senparc.Weixin.MP.MessageHandlers;
using Senparc.Weixin.MP.AdvancedAPIs;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.AIKernel.Domain.Services;
using Senparc.AI.AgentKernel.Handlers;

namespace Senparc.Xncf.WeixinManager
{
    public class XncfMpMessageHandler<TMC> : MessageHandler<TMC>
        where TMC : WechatAiContext, new()
    {
        protected readonly MpAccountDto _mpAccountDto;
        protected readonly ServiceProvider _services;

        /// <summary>
        /// Initializes a Weixin message handler with public-account context and services.
        /// </summary>
        /// <param name="mpAccountDto">The public-account configuration.</param>
        /// <param name="stream">The inbound request stream.</param>
        /// <param name="postModel">The parsed Weixin post model.</param>
        /// <param name="maxRecordCount">The maximum handler record count.</param>
        /// <param name="services">The service provider used by the handler.</param>
        public XncfMpMessageHandler(MpAccountDto mpAccountDto, Stream stream, PostModel postModel, int maxRecordCount, ServiceProvider services) : this(stream, postModel, maxRecordCount)
        {
            this._mpAccountDto = mpAccountDto;
            this._services = services;
        }

        /// <summary>
        /// Initializes the base Weixin message handler with transport and encryption settings.
        /// </summary>
        /// <param name="inputStream">The inbound request stream.</param>
        /// <param name="postModel">The parsed Weixin post model.</param>
        /// <param name="maxRecordCount">The maximum handler record count.</param>
        /// <param name="onlyAllowEncryptMessage">Whether only encrypted messages are accepted.</param>
        /// <param name="developerInfo">Optional developer information.</param>
        /// <param name="serviceProvider">Optional dependency provider.</param>
        public XncfMpMessageHandler(Stream inputStream, PostModel postModel, int maxRecordCount = 0, bool onlyAllowEncryptMessage = false, DeveloperInfo developerInfo = null, IServiceProvider serviceProvider = null) : base(inputStream, postModel, maxRecordCount, onlyAllowEncryptMessage, developerInfo, serviceProvider)
        {
        }

        /// <summary>
        /// Creates the asynchronous action that runs the AI response flow for one text message.
        /// </summary>
        /// <param name="services">The dependency provider used by the AI context.</param>
        /// <param name="requestMessage">The inbound Weixin text message.</param>
        /// <returns>An action that executes the AI request and sends the response.</returns>
        protected virtual Action RunBot(IServiceProvider services, RequestMessageText requestMessage) => async () =>
        {
            var dt = SystemTime.Now;


            //var modelName = "gpt-35-turbo";//text-davinci-003


            var iWantToRun = await WechatAiContext.GetIWantToRunAsync(services, _mpAccountDto, requestMessage.FromUserName);
            AgentAiHandler agentAiHandler = iWantToRun.AgentAiHandler;

            //sendto AI model，getresult
            var aiModelService = services.GetService<AIModelService>();
            var result = aiModelService == null
                ? await iWantToRun.RunChatAsync(requestMessage.Content)
                : await aiModelService.RunChatWithUsageAsync(
                    iWantToRun,
                    requestMessage.Content,
                    modelAlias: "WeixinManager.XncfMpMessageHandler",
                    source: "WeixinManager.XncfMpMessageHandler");
            await Console.Out.WriteLineAsync("AI result.Output:" + result.OutputString);
            if (result == null)
            {
                await Console.Out.WriteLineAsync("result is null");
            }





            //var sendresult = await Senparc.Weixin.MP.AdvancedAPIs.CustomApi.SendTextAsync(_mpAccountDto.AppId, requestMessage.FromUserName, resultMsg);
            //await Console.Out.WriteLineAsync(sendresult.ToJson());



            await AfterRunBotAsync(services, requestMessage, _mpAccountDto, result, dt);
        };

        /// <summary>
        /// Sends the AI result back to the inbound Weixin user and logs elapsed time.
        /// </summary>
        /// <param name="serviceProvider">The request dependency provider.</param>
        /// <param name="requestMessage">The inbound text message.</param>
        /// <param name="mpAccountDto">The public-account configuration.</param>
        /// <param name="senparcAiResult">The AI result to send.</param>
        /// <param name="startTime">The start timestamp used for elapsed-time reporting.</param>
        protected virtual async Task AfterRunBotAsync(IServiceProvider serviceProvider, RequestMessageText requestMessage, MpAccountDto mpAccountDto, SenparcAiResult senparcAiResult, DateTimeOffset startTime)
        {
            //asyncsend AI resulttouser

            Console.WriteLine("MpAccountDTO：" + mpAccountDto.ToJson(true));
            var resultMsg = $"{senparcAiResult.OutputString}\r\n -- AI 计算耗时：{SystemTime.DiffTotalMS(startTime)}毫秒";
            Console.WriteLine("公众号客服消息2：" + resultMsg);

            var result = await Senparc.Weixin.MP.AdvancedAPIs.CustomApi.SendTextAsync(mpAccountDto.AppId, requestMessage.FromUserName, resultMsg);
            await Console.Out.WriteLineAsync(result.ToJson());

        }

        public override async Task<IResponseMessageBase> OnTextRequestAsync(RequestMessageText requestMessage)
        {
            var messageService = _services?.GetService<ServiceBase<WeixinMessageRecord>>();
            var messageRecord = (WeixinMessageRecord)null;
            if (messageService != null && _mpAccountDto != null)
            {
                messageRecord = new WeixinMessageRecord(
                    _mpAccountDto.Id,
                    requestMessage.FromUserName,
                    "text",
                    null,
                    requestMessage.Content);
                await messageService.SaveObjectAsync(messageRecord).ConfigureAwait(false);
            }

            var autoReplyHandled = await TryHandleAutoReplyAsync(
                requestMessage, messageRecord, messageService).ConfigureAwait(false);
            if (autoReplyHandled)
            {
                return this.CreateResponseMessage<ResponseMessageNoResponse>();
            }

            //var responseMessage = this.CreateResponseMessage<ResponseMessageText>();

            //return responseMessage;

            var services = base.ServiceProvider;

            var smq = new SenparcMessageQueue();
            var smqKey = "WechatBot:" + requestMessage.MsgId;
            smq.Add(smqKey, RunBot(services, requestMessage));


            return this.CreateResponseMessage<ResponseMessageNoResponse>();


            var reponseMessage = this.CreateResponseMessage<ResponseMessageText>();
            reponseMessage.Content = "消息已收到，正在思考中……";
            return reponseMessage;
        }

        private async Task<bool> TryHandleAutoReplyAsync(
            RequestMessageText requestMessage,
            WeixinMessageRecord messageRecord,
            ServiceBase<WeixinMessageRecord> messageService)
        {
            if (_services == null || _mpAccountDto == null)
            {
                return false;
            }

            var ruleService = _services.GetService<ServiceBase<WeixinAutoReplyRule>>();
            if (ruleService == null)
            {
                return false;
            }

            var rules = await ruleService.GetFullListAsync(
                z => z.MpAccountId == _mpAccountDto.Id && z.Enabled,
                z => z.Priority,
                Ncf.Core.Enums.OrderingType.Ascending).ConfigureAwait(false);
            var normalizedText = requestMessage.Content?.Trim() ?? string.Empty;
            var rule = rules.FirstOrDefault(z =>
                string.Equals(z.TriggerType, "keyword", StringComparison.OrdinalIgnoreCase)
                && (z.Keywords ?? string.Empty).Split('|', StringSplitOptions.RemoveEmptyEntries)
                    .Any(keyword => string.Equals(keyword.Trim(), normalizedText, StringComparison.OrdinalIgnoreCase)));
            rule ??= rules.FirstOrDefault(z =>
                string.Equals(z.TriggerType, "fallback", StringComparison.OrdinalIgnoreCase));
            if (rule == null || !string.Equals(rule.ReplyType, "text", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            try
            {
                var result = await CustomApi.SendTextAsync(
                    _mpAccountDto.AppId,
                    requestMessage.FromUserName,
                    rule.ReplyContent).ConfigureAwait(false);
                if (messageRecord != null && messageService != null)
                {
                    if (result.errcode == 0)
                    {
                        messageRecord.MarkProcessed();
                    }
                    else
                    {
                        messageRecord.MarkFailed(result.errmsg);
                    }
                    await messageService.SaveObjectAsync(messageRecord).ConfigureAwait(false);
                }
                return result.errcode == 0;
            }
            catch (Exception ex)
            {
                Senparc.CO2NET.Trace.SenparcTrace.BaseExceptionLog(ex);
                if (messageRecord != null && messageService != null)
                {
                    messageRecord.MarkFailed(ex.Message);
                    await messageService.SaveObjectAsync(messageRecord).ConfigureAwait(false);
                }
                return false;
            }
        }


        public override IResponseMessageBase DefaultResponseMessage(IRequestMessageBase requestMessage)
        {
            var responseMessage = this.CreateResponseMessage<ResponseMessageText>();
            responseMessage.Content = "欢迎访问公众号：" + _mpAccountDto.Name;
            return responseMessage;
        }
    }
}

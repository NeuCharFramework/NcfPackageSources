/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: BuiltInMpMessageHandler.cs
    File description: Built-in production handler for Weixin official accounts

    Created by: Senparc - 20270102

    Modified by: Senparc - 20270102
    Change description: Add a built-in official-account callback handler and message persistence.

----------------------------------------------------------------*/

using Microsoft.Extensions.DependencyInjection;
using Senparc.Ncf.Service;
using Senparc.NeuChar.Entities;
using Senparc.Weixin.MP.Entities;
using Senparc.Weixin.MP.Entities.Request;
using Senparc.Weixin.MP.MessageHandlers;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.MessageHandler;

/// <summary>
/// Handles official-account callbacks when no application-specific MessageHandler
/// is registered for the selected account name.
/// </summary>
public sealed class BuiltInMpMessageHandler : XncfMpMessageHandler<WechatAiContext>
{
    public BuiltInMpMessageHandler(
        MpAccountDto mpAccountDto,
        Stream inputStream,
        PostModel postModel,
        int maxRecordCount,
        ServiceProvider services)
        : base(mpAccountDto, inputStream, postModel, maxRecordCount, services)
    {
    }

    protected override Action RunBot(IServiceProvider services, RequestMessageText requestMessage)
    {
        if (string.IsNullOrWhiteSpace(_mpAccountDto?.PromptRangeCode))
        {
            return static () => { };
        }

        return base.RunBot(services, requestMessage);
    }

    public override async Task<IResponseMessageBase> OnEventRequestAsync(IRequestMessageEventBase requestMessage)
    {
        await PersistRequestAsync(
                requestMessage,
                "event",
                requestMessage.Event.ToString(),
                IsUserInteractionEvent(requestMessage.Event.ToString()))
            .ConfigureAwait(false);
        return CreateResponseMessage<ResponseMessageNoResponse>();
    }

    public override Task<IResponseMessageBase> OnImageRequestAsync(RequestMessageImage requestMessage)
        => PersistAndIgnoreAsync(requestMessage, "image");

    public override Task<IResponseMessageBase> OnVoiceRequestAsync(RequestMessageVoice requestMessage)
        => PersistAndIgnoreAsync(requestMessage, "voice");

    public override Task<IResponseMessageBase> OnVideoRequestAsync(RequestMessageVideo requestMessage)
        => PersistAndIgnoreAsync(requestMessage, "video");

    public override Task<IResponseMessageBase> OnShortVideoRequestAsync(RequestMessageShortVideo requestMessage)
        => PersistAndIgnoreAsync(requestMessage, "shortvideo");

    public override Task<IResponseMessageBase> OnLocationRequestAsync(RequestMessageLocation requestMessage)
        => PersistAndIgnoreAsync(requestMessage, "location");

    public override Task<IResponseMessageBase> OnLinkRequestAsync(RequestMessageLink requestMessage)
        => PersistAndIgnoreAsync(requestMessage, "link");

    public override Task<IResponseMessageBase> OnFileRequestAsync(RequestMessageFile requestMessage)
        => PersistAndIgnoreAsync(requestMessage, "file");

    public override Task<IResponseMessageBase> OnUnknownTypeRequestAsync(RequestMessageUnknownType requestMessage)
        => PersistAndIgnoreAsync(requestMessage, "unknown");

    public override IResponseMessageBase DefaultResponseMessage(IRequestMessageBase requestMessage)
        => CreateResponseMessage<ResponseMessageNoResponse>();

    internal static string CreatePayload(IRequestMessageBase requestMessage)
    {
        var payload = new Dictionary<string, object>(StringComparer.Ordinal);
        foreach (var property in requestMessage.GetType()
                     .GetProperties(BindingFlags.Instance | BindingFlags.Public)
                     .Where(property => property.CanRead && property.GetIndexParameters().Length == 0)
                     .OrderBy(property => property.Name, StringComparer.Ordinal))
        {
            if (IsSensitiveProperty(property.Name))
            {
                continue;
            }

            var value = property.GetValue(requestMessage);
            if (value == null)
            {
                continue;
            }

            var valueType = value.GetType();
            payload[property.Name] = value is string text
                ? Limit(text, 1000)
                : valueType.IsPrimitive || valueType.IsEnum ||
                  value is decimal or DateTime or DateTimeOffset or Guid
                    ? value
                    : Limit(JsonSerializer.Serialize(value, valueType), 1000);
        }

        var json = JsonSerializer.Serialize(payload);
        while (json.Length > 4000 && payload.Count > 0)
        {
            payload.Remove(payload.Keys.Last());
            json = JsonSerializer.Serialize(payload);
        }

        return json;
    }

    private Task<IResponseMessageBase> PersistAndIgnoreAsync(IRequestMessageBase requestMessage, string messageType)
        => PersistAndIgnoreAsync(requestMessage, messageType, null);

    private async Task<IResponseMessageBase> PersistAndIgnoreAsync(
        IRequestMessageBase requestMessage,
        string messageType,
        string eventType)
    {
        await PersistRequestAsync(requestMessage, messageType, eventType, includeInCustomerService: true)
            .ConfigureAwait(false);
        return CreateResponseMessage<ResponseMessageNoResponse>();
    }

    private async Task PersistRequestAsync(
        IRequestMessageBase requestMessage,
        string messageType,
        string eventType,
        bool includeInCustomerService)
    {
        if (_mpAccountDto == null || _mpAccountDto.Id <= 0)
        {
            throw new InvalidOperationException("无法确定当前微信公众号，不能保存入站消息。");
        }

        var openId = requestMessage.FromUserName?.Trim();
        if (string.IsNullOrWhiteSpace(openId) || openId.Length > 100)
        {
            throw new InvalidOperationException("微信入站消息缺少有效的发送者 OpenId。");
        }

        var messageService = _services.GetRequiredService<ServiceBase<WeixinMessageRecord>>();
        var record = new WeixinMessageRecord(
            _mpAccountDto.Id,
            openId,
            messageType,
            eventType,
            CreatePayload(requestMessage));
        await messageService.SaveObjectAsync(record).ConfigureAwait(false);

        try
        {
            if (includeInCustomerService)
            {
                await _services.GetRequiredService<WeixinCustomerServiceService>()
                    .RecordInboundAsync(
                        _mpAccountDto.Id,
                        openId,
                        messageType,
                        Limit(CreatePayload(requestMessage), 1000))
                    .ConfigureAwait(false);
            }

            await ApplySubscriptionEventAsync(eventType, openId).ConfigureAwait(false);
            await ApplyOperationCallbackAsync(requestMessage, eventType).ConfigureAwait(false);
            record.MarkProcessed();
            await messageService.SaveObjectAsync(record).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            record.MarkFailed(ex.Message);
            await messageService.SaveObjectAsync(record).ConfigureAwait(false);
            Senparc.CO2NET.Trace.SenparcTrace.BaseExceptionLog(ex);
            throw;
        }
    }

    private async Task ApplySubscriptionEventAsync(
        string eventType,
        string openId)
    {
        if (!string.Equals(eventType, "subscribe", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(eventType, "unsubscribe", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var users = _services.GetService<ServiceBase<WeixinUser>>();
        if (users == null)
        {
            return;
        }

        var user = await users.GetObjectAsync(
                item => item.MpAccountId == _mpAccountDto.Id && item.OpenId == openId)
            .ConfigureAwait(false);
        if (user != null)
        {
            user.SetSubscribeStatus(string.Equals(eventType, "subscribe", StringComparison.OrdinalIgnoreCase));
            await users.SaveObjectAsync(user).ConfigureAwait(false);
        }
    }

    private async Task ApplyOperationCallbackAsync(
        IRequestMessageBase requestMessage,
        string eventType)
    {
        if (string.Equals(eventType, "MASSSENDJOBFINISH", StringComparison.OrdinalIgnoreCase))
        {
            var messageId = GetRequestValue(requestMessage, "MsgID", "MsgId");
            var status = GetRequestValue(requestMessage, "Status");
            if (string.IsNullOrWhiteSpace(messageId) || string.IsNullOrWhiteSpace(status))
            {
                throw new InvalidOperationException("微信群发完成回调缺少 MsgID 或 Status。");
            }

            var tasks = _services.GetRequiredService<ServiceBase<WeixinGroupMessageTask>>();
            var task = await tasks.GetObjectAsync(
                    item => item.MpAccountId == _mpAccountDto.Id && item.RemoteMessageId == messageId)
                .ConfigureAwait(false);
            if (task != null)
            {
                task.RecordRemoteStatus(Limit(status, 30));
                await tasks.SaveObjectAsync(task).ConfigureAwait(false);
            }
            return;
        }

        if (string.Equals(eventType, "TEMPLATESENDJOBFINISH", StringComparison.OrdinalIgnoreCase))
        {
            var messageId = GetRequestValue(requestMessage, "MsgID", "MsgId");
            var status = GetRequestValue(requestMessage, "Status");
            if (string.IsNullOrWhiteSpace(messageId) || string.IsNullOrWhiteSpace(status))
            {
                throw new InvalidOperationException("模板消息完成回调缺少 MsgID 或 Status。");
            }

            var tasks = _services.GetRequiredService<ServiceBase<WeixinTemplateMessageTask>>();
            var task = await tasks.GetObjectAsync(
                    item => item.MpAccountId == _mpAccountDto.Id && item.RemoteMessageId == messageId)
                .ConfigureAwait(false);
            if (task != null)
            {
                if (string.Equals(status, "success", StringComparison.OrdinalIgnoreCase))
                {
                    task.MarkSent(messageId);
                }
                else if (string.Equals(status, "failed", StringComparison.OrdinalIgnoreCase))
                {
                    task.MarkFailed(GetRequestValue(requestMessage, "Error") ?? status);
                }
                else
                {
                    throw new InvalidOperationException($"未知的模板消息完成状态：{status}");
                }

                await tasks.SaveObjectAsync(task).ConfigureAwait(false);
            }
            return;
        }

        if (!string.Equals(eventType, "PUBLISHJOBFINISH", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var publishId = GetRequestValue(requestMessage, "PublishId", "PublishID");
        var publishStatus = GetRequestValue(requestMessage, "Status");
        if (string.IsNullOrWhiteSpace(publishId) || string.IsNullOrWhiteSpace(publishStatus))
        {
            throw new InvalidOperationException("文章发布完成回调缺少 PublishId 或 Status。");
        }

        var publishRecords = _services.GetRequiredService<ServiceBase<WeixinArticlePublishRecord>>();
        var publishRecord = await publishRecords.GetObjectAsync(
                item => item.MpAccountId == _mpAccountDto.Id && item.RemotePublishId == publishId)
            .ConfigureAwait(false);
        if (publishRecord == null)
        {
            return;
        }

        var succeeded = string.Equals(publishStatus, "success", StringComparison.OrdinalIgnoreCase);
        if (!succeeded && !string.Equals(publishStatus, "failed", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"未知的文章发布完成状态：{publishStatus}");
        }

        var errorCode = GetRequestValue(requestMessage, "FailCode", "ErrorCode");
        var errorMessage = GetRequestValue(requestMessage, "FailMsg", "Error", "ErrorMessage");
        publishRecord.MarkCompleted(succeeded, errorCode, errorMessage);
        await publishRecords.SaveObjectAsync(publishRecord).ConfigureAwait(false);

        var articles = _services.GetRequiredService<ServiceBase<WeixinArticle>>();
        var article = await articles.GetObjectAsync(
                item => item.Id == publishRecord.WeixinArticleId &&
                        item.MpAccountId == _mpAccountDto.Id)
            .ConfigureAwait(false);
        if (article == null || publishRecord.WeixinArticleVersionId <= 0)
        {
            return;
        }

        var versions = _services.GetRequiredService<ServiceBase<WeixinArticleVersion>>();
        var version = await versions.GetObjectAsync(
                item => item.Id == publishRecord.WeixinArticleVersionId &&
                        item.WeixinArticleId == article.Id)
            .ConfigureAwait(false);
        if (version != null && article.CurrentVersionNo == version.VersionNo)
        {
            article.MarkPublishCompleted(succeeded);
            await articles.SaveObjectAsync(article).ConfigureAwait(false);
        }
    }

    private static string GetRequestValue(IRequestMessageBase requestMessage, params string[] names)
    {
        var property = requestMessage.GetType()
            .GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .FirstOrDefault(item => item.CanRead && item.GetIndexParameters().Length == 0 &&
                                    names.Any(name =>
                                        string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase)));
        return property?.GetValue(requestMessage)?.ToString()?.Trim();
    }

    private static bool IsUserInteractionEvent(string eventType)
        => !string.Equals(eventType, "MASSSENDJOBFINISH", StringComparison.OrdinalIgnoreCase)
           && !string.Equals(eventType, "PUBLISHJOBFINISH", StringComparison.OrdinalIgnoreCase)
           && !string.Equals(eventType, "TEMPLATESENDJOBFINISH", StringComparison.OrdinalIgnoreCase);

    private static bool IsSensitiveProperty(string propertyName)
        => propertyName.Contains("token", StringComparison.OrdinalIgnoreCase)
           || propertyName.Contains("secret", StringComparison.OrdinalIgnoreCase)
           || propertyName.Contains("signature", StringComparison.OrdinalIgnoreCase)
           || propertyName.Contains("encrypt", StringComparison.OrdinalIgnoreCase)
           || propertyName.Contains("raw", StringComparison.OrdinalIgnoreCase);

    private static string Limit(string value, int maxLength)
        => value.Length <= maxLength ? value : value[..maxLength];
}

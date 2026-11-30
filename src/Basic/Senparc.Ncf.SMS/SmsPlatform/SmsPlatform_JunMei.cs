/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: SmsPlatform_JunMei.cs
    File description: SmsPlatform_JunMei related implementation

    Created by: Senparc - 20200724

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261119
    Change description: v0.20.13-preview13 Updated SMS integration support and related localization metadata

    Modified by: Senparc - 20261127
    Change description: v0.20.13.2-preview14 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Core.Extensions;
using Senparc.Ncf.Log;
using Senparc.Ncf.SMS;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Xml.Linq;

namespace Senparc.Ncf.SMS
{
    public class SmsPlatform_JunMei : SmsPlatform, ISmsPlatform
    {
        /// <summary>
        /// Initializes a JunMei SMS provider with its account credentials.
        /// </summary>
        /// <param name="smsServiceAddress">An optional endpoint override.</param>
        /// <param name="smsAccountCORPID">The JunMei account or corporation identifier.</param>
        /// <param name="smsAccountName">The JunMei account name.</param>
        /// <param name="smsAccountPassword">The JunMei account password.</param>
        /// <param name="smsAccountSubNumber">The JunMei sub-number.</param>
        public SmsPlatform_JunMei(string smsServiceAddress, string smsAccountCORPID, string smsAccountName, string smsAccountPassword, string smsAccountSubNumber)
            : base(SmsPlatformType.JunMei, smsServiceAddress, smsAccountCORPID, smsAccountName, smsAccountPassword, smsAccountSubNumber)
        {

        }

        /// <summary>
        /// Gets the fixed JunMei endpoint used by the legacy provider API.
        /// </summary>
        public override string SmsServiceAddress => "http://120.77.14.55:8888/sms.aspx";

        /// <inheritdoc cref="ISmsPlatform.Send(string, string)"/>
        /// <remarks>
        /// Long content is split into provider-sized segments. The method returns
        /// <see cref="SmsResult.成功"/> only when the provider response reports success;
        /// transport or parsing failures are logged and returned as
        /// <see cref="SmsResult.未知错误"/>.
        /// </remarks>
        public override SmsResult Send(string content, string number)
        {
            SmsResult smsResult = SmsResult.未知错误;
            try
            {
                Encoding encoding = Encoding.UTF8;
                int contentIndex = 0;
                int limitedLetterCount = 65 * 4;

                List<string> messageList = new List<string>();
                while (contentIndex < content.Length)
                {
                    string limitedContent = content.Substring(contentIndex, Math.Min(limitedLetterCount, content.Length - contentIndex));
                    messageList.Add(limitedContent);
                    contentIndex += limitedLetterCount;
                }

                for (int i = 0; i < messageList.Count; i++)
                {
                    var msg = messageList[i];
                    if (messageList.Count > 1)
                    {
                        msg = $" [{i + 1}/{messageList.Count}]" + msg;
                    }
                    string encodedLimitedConent = UrlEncode(msg, encoding);

                    var url = $"{SmsServiceAddress}?action=send&userid={Setting.SmsAccountCORPID}&account={Setting.SmsAccountName}&password={Setting.SmsAccountPassword}&mobile={number}&content={encodedLimitedConent}";
                    var resultDoc = XDocument.Load(url);
                    var status = resultDoc.Root.Element("returnstatus").Value;
                    var message = resultDoc.Root.Element("message").Value;
                    if (message.ToUpper() == "OK")
                    {
                        smsResult = SmsResult.成功;
                        LogUtility.SmsLogger.Info($"发送短信成功：{content}，号码：{number}。状态：{status}（{message}）。发送通道：JunMei");
                    }
                    Thread.Sleep(200);
                }
            }
            catch (Exception)
            {
                LogUtility.SmsLogger.Error($"发送短信失败：{content}，号码：{number}。发送通道：JunMei");
            }
            return smsResult;
        }

        /// <inheritdoc />
        public override string GetLastCount()
        {
            var url = $"{SmsServiceAddress}?action=overage&userid={Setting.SmsAccountCORPID}&account={Setting.SmsAccountName}&password={Setting.SmsAccountPassword}";
            var resultDoc = XDocument.Load(url);
            return $"overage: {resultDoc.Root.Element("overage").Value}, sendTotal: {resultDoc.Root.Element("sendTotal").Value}";

        }

        /// <summary>
        /// Indicates that inbound reply retrieval is no longer supported by this implementation.
        /// </summary>
        /// <returns>This method never returns successfully.</returns>
        /// <exception cref="Exception">Always thrown because the legacy reply API was removed.</exception>
        public ReplyMessageCollection GetReplyMessages()
        {
            throw new Exception("此方法已修改，请查看文档！");

            //var url =
            //    $"{SmsServiceAddress}/Mo.asp?CORPID={Setting.SmsAccountCORPID}&USERNAME={Setting.SmsAccountName}&PASSWORD={Setting.SmsAccountPassword}";

            //var replyMessageCollection = new ReplyMessageCollection();
            //var wc = new WebClient();
            //var result = wc.DownloadString(url);
            //if (result == "0")
            //{
            //    return replyMessageCollection;
            //}

            //var msgs = result.Split(new[] { "|;|" }, StringSplitOptions.RemoveEmptyEntries);
            //msgs.AsParallel().ForAll(z =>
            //{
            //    var datas = z.Split(new[] { "|^|" }, StringSplitOptions.RemoveEmptyEntries);
            //    var replyMessage = new ReplyMessage()
            //    {
            //        State = int.Parse(datas[0]),
            //        Id = int.Parse(datas[1]),
            //        PhoneNumber = datas[2],
            //        DateTime = DateTime.Parse(datas[3])
            //    };
            //    replyMessageCollection.MsgCollection.Add(replyMessage);
            //});
            //return replyMessageCollection;
        }
    }

}

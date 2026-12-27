/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinPaymentNotificationController.cs
    File description: Bounded legacy WeChat Pay payment and refund notification endpoint.

    Created by: Senparc - 20261227

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.OHS.Local.Controllers
{
    /// <summary>
    /// Receives legacy XML callbacks. The endpoint returns provider-safe XML and never
    /// reports success until the notification service has verified the merchant signature.
    /// </summary>
    [ApiController]
    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    [Route("api/Senparc.Xncf.WeixinManager/payment")]
    public sealed class WeixinPaymentNotificationController : ControllerBase
    {
        private readonly WeixinPaymentNotificationService _service;

        public WeixinPaymentNotificationController(
            WeixinPaymentNotificationService service)
        {
            _service = service;
        }

        [HttpPost("{accountId:int}/notify")]
        [RequestSizeLimit(WeixinPaymentNotificationService.MaxNotificationBodyBytes)]
        [Consumes("text/xml", "application/xml", "text/plain")]
        public Task<IActionResult> NotifyAsync(
            int accountId,
            CancellationToken cancellationToken)
            => ReceiveAsync(
                accountId,
                null,
                cancellationToken);

        [HttpPost("{accountId:int}/refund-notify")]
        [RequestSizeLimit(WeixinPaymentNotificationService.MaxNotificationBodyBytes)]
        [Consumes("text/xml", "application/xml", "text/plain")]
        public Task<IActionResult> RefundNotifyAsync(
            int accountId,
            CancellationToken cancellationToken)
            => ReceiveAsync(
                accountId,
                WeixinPaymentNotificationKind.Refund,
                cancellationToken);

        private async Task<IActionResult> ReceiveAsync(
            int accountId,
            WeixinPaymentNotificationKind? kind,
            CancellationToken cancellationToken)
        {
            try
            {
                var body = await ReadBodyAsync(cancellationToken).ConfigureAwait(false);
                var result = kind.HasValue
                    ? kind.Value == WeixinPaymentNotificationKind.Payment
                        ? await _service.ReceivePaymentAsync(accountId, body).ConfigureAwait(false)
                        : await _service.ReceiveRefundAsync(accountId, body).ConfigureAwait(false)
                    : await _service.ReceiveNotificationAsync(accountId, body).ConfigureAwait(false);
                return Render(result);
            }
            catch (NotificationBodyException ex)
            {
                var result = await _service.RejectAsync(
                    accountId,
                    kind ?? WeixinPaymentNotificationKind.Payment,
                    ex.ErrorCode).ConfigureAwait(false);
                return Render(result);
            }
            catch (Exception)
            {
                var result = await _service.RejectAsync(
                    accountId,
                    kind ?? WeixinPaymentNotificationKind.Payment,
                    "BODY_READ_FAILED").ConfigureAwait(false);
                return Render(result);
            }
        }

        private async Task<string> ReadBodyAsync(CancellationToken cancellationToken)
        {
            if (Request.ContentLength.HasValue
                && Request.ContentLength.Value > WeixinPaymentNotificationService.MaxNotificationBodyBytes)
            {
                throw new NotificationBodyException("BODY_TOO_LARGE");
            }

            using var reader = new StreamReader(
                Request.Body,
                Encoding.UTF8,
                detectEncodingFromByteOrderMarks: true,
                leaveOpen: true);
            var body = await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(body))
            {
                throw new NotificationBodyException("BODY_EMPTY");
            }

            if (Encoding.UTF8.GetByteCount(body)
                > WeixinPaymentNotificationService.MaxNotificationBodyBytes)
            {
                throw new NotificationBodyException("BODY_TOO_LARGE");
            }

            return body;
        }

        private IActionResult Render(WeixinPaymentNotificationResult result)
        {
            var accepted = result.Accepted;
            Response.StatusCode = accepted
                ? StatusCodes.Status200OK
                : result.ErrorCode == "BODY_TOO_LARGE"
                    ? StatusCodes.Status413PayloadTooLarge
                    : StatusCodes.Status400BadRequest;
            return Content(
                accepted
                    ? "<xml><return_code><![CDATA[SUCCESS]]></return_code><return_msg><![CDATA[OK]]></return_msg></xml>"
                    : "<xml><return_code><![CDATA[FAIL]]></return_code><return_msg><![CDATA[INVALID_NOTIFICATION]]></return_msg></xml>",
                "application/xml",
                Encoding.UTF8);
        }

        private sealed class NotificationBodyException : Exception
        {
            public string ErrorCode { get; }

            public NotificationBodyException(string errorCode)
                : base(errorCode)
            {
                ErrorCode = errorCode;
            }
        }
    }
}

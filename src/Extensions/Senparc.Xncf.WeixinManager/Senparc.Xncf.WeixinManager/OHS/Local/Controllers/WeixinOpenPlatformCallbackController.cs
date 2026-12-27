/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinOpenPlatformCallbackController.cs
    File description: Public, signature-verified Open Platform callback endpoint.

    Created by: Senparc - 20261227

----------------------------------------------------------------*/

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Senparc.Xncf.WeixinManager.Domain.Services;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.OHS.Local.Controllers
{
    /// <summary>
    /// Receives Weixin Open Platform component callbacks and authorization redirects.
    /// Secrets and access tokens are never returned by this endpoint.
    /// </summary>
    [ApiController]
    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    [Route("api/Senparc.Xncf.WeixinManager/open-platform")]
    public sealed class WeixinOpenPlatformCallbackController : ControllerBase
    {
        private const int MaximumCallbackBodyBytes = 1_048_576;
        private readonly WeixinOpenPlatformService _service;

        public WeixinOpenPlatformCallbackController(WeixinOpenPlatformService service)
        {
            _service = service;
        }

        /// <summary>
        /// Completes Weixin's encrypted callback URL verification or the authorization redirect.
        /// </summary>
        [HttpGet("{accountId:int}/callback")]
        public async Task<IActionResult> GetAsync(
            int accountId,
            CancellationToken cancellationToken)
        {
            var timestamp = Request.Query["timestamp"].ToString();
            var nonce = Request.Query["nonce"].ToString();
            var msgSignature = Request.Query["msg_signature"].ToString();
            var echoString = Request.Query["echostr"].ToString();
            if (!string.IsNullOrWhiteSpace(echoString))
            {
                try
                {
                    var response = await _service.VerifyCallbackAsync(
                        accountId,
                        timestamp,
                        nonce,
                        msgSignature,
                        echoString,
                        "open-platform-handshake").ConfigureAwait(false);
                    return Content(response, "text/plain");
                }
                catch (Exception ex)
                {
                    return CallbackError(
                        StatusCodes.Status400BadRequest,
                        "callback_verification_failed",
                        ex.Message);
                }
            }

            var authorizationCode = Request.Query["auth_code"].ToString();
            if (!string.IsNullOrWhiteSpace(authorizationCode))
            {
                var state = Request.Query["state"].ToString();
                if (!_service.ValidateAuthorizationState(accountId, state))
                {
                    return CallbackError(
                        StatusCodes.Status400BadRequest,
                        "invalid_state",
                        "The authorization callback state was missing, invalid, or expired.");
                }

                int? expiresIn = null;
                var expiresInValue = Request.Query["expires_in"].ToString();
                if (!string.IsNullOrWhiteSpace(expiresInValue))
                {
                    if (!int.TryParse(expiresInValue, out var parsedExpiresIn)
                        || parsedExpiresIn <= 0
                        || parsedExpiresIn > 86400)
                    {
                        return CallbackError(
                            StatusCodes.Status400BadRequest,
                            "invalid_expires_in",
                            "The authorization callback expiry value was invalid.");
                    }
                    expiresIn = parsedExpiresIn;
                }

                try
                {
                    var result = await _service.CompleteAuthorizationCallbackAsync(
                        accountId,
                        authorizationCode,
                        state,
                        expiresIn,
                        "open-platform-authorization").ConfigureAwait(false);
                    return Ok(new
                    {
                        success = true,
                        accountId = result.Id,
                        authorizerAppId = result.AuthorizerAppId,
                        nickName = result.NickName,
                        lastSyncedAt = result.LastSyncedAt
                    });
                }
                catch (Exception ex)
                {
                    return CallbackError(
                        StatusCodes.Status502BadGateway,
                        "authorization_callback_failed",
                        ex.Message);
                }
            }

            return CallbackError(
                StatusCodes.Status400BadRequest,
                "callback_data_missing",
                "The callback must contain echostr or auth_code.");
        }

        /// <summary>
        /// Receives an encrypted component VerifyTicket or authorization event.
        /// </summary>
        [HttpPost("{accountId:int}/callback")]
        [RequestSizeLimit(MaximumCallbackBodyBytes)]
        public async Task<IActionResult> PostAsync(
            int accountId,
            CancellationToken cancellationToken)
        {
            try
            {
                await _service.ReceiveCallbackAsync(
                    accountId,
                    Request.Query["timestamp"].ToString(),
                    Request.Query["nonce"].ToString(),
                    Request.Query["msg_signature"].ToString(),
                    await ReadBodyAsync(cancellationToken).ConfigureAwait(false),
                    "open-platform-callback",
                    cancellationToken).ConfigureAwait(false);
                return Content("success", "text/plain");
            }
            catch (Exception ex)
            {
                return CallbackError(
                    StatusCodes.Status400BadRequest,
                    "callback_processing_failed",
                    ex.Message);
            }
        }

        private async Task<string> ReadBodyAsync(CancellationToken cancellationToken)
        {
            if (Request.ContentLength.HasValue
                && Request.ContentLength.Value > MaximumCallbackBodyBytes)
            {
                throw new InvalidOperationException(
                    "The Open Platform callback body is too large.");
            }

            using var reader = new System.IO.StreamReader(
                Request.Body,
                System.Text.Encoding.UTF8,
                detectEncodingFromByteOrderMarks: true,
                leaveOpen: true);
            var body = await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(body))
            {
                throw new InvalidOperationException(
                    "The Open Platform callback body was empty.");
            }
            if (System.Text.Encoding.UTF8.GetByteCount(body) > MaximumCallbackBodyBytes)
            {
                throw new InvalidOperationException(
                    "The Open Platform callback body is too large.");
            }
            return body;
        }

        private IActionResult CallbackError(int statusCode, string code, string message)
            => StatusCode(statusCode, new
            {
                success = false,
                errorCode = code,
                errorMessage = message
            });
    }
}

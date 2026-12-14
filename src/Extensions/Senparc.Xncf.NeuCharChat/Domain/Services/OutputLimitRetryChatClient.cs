/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: OutputLimitRetryChatClient.cs
    File description: Retry explicitly rejected output limits at the model request boundary

    Created by: Senparc - 20261212

----------------------------------------------------------------*/

using System;
using System.ClientModel;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.AI;

namespace Senparc.Xncf.NeuCharChat.Domain.Services;

internal sealed class OutputLimitRetryChatClient(IChatClient inner, Action<int, int> onRetry) : IChatClient
{
    private static readonly Regex ExplicitLimit = new(
        @"\b(?:max_output_tokens|max_completion_tokens|max_tokens)\b.{0,160}?(?:<=\s*|\b(?:at most|less than or equal to)\s+|\b(?:maximum|max)(?:\s+(?:allowed|value|of|is|for|this|model|tokens?))*\s*[:=]?\s*)(?<limit>\d[\d,]*)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Singleline,
        TimeSpan.FromSeconds(1));

    public async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages,
        ChatOptions options = null, CancellationToken cancellationToken = default)
    {
        try
        {
            return await inner.GetResponseAsync(messages, options, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (TryGetRetryOptions(exception, options, out _))
        {
            TryGetRetryOptions(exception, options, out var retry);
            onRetry(options.MaxOutputTokens.Value, retry.MaxOutputTokens.Value);
            return await inner.GetResponseAsync(messages, retry, cancellationToken).ConfigureAwait(false);
        }
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await using var first = inner.GetStreamingResponseAsync(messages, options, cancellationToken)
            .GetAsyncEnumerator(cancellationToken);
        bool hasNext;
        ChatOptions retry = null;
        try
        {
            hasNext = await first.MoveNextAsync().ConfigureAwait(false);
        }
        catch (Exception exception) when (TryGetRetryOptions(exception, options, out retry))
        {
            hasNext = false;
        }

        if (retry != null)
        {
            onRetry(options.MaxOutputTokens.Value, retry.MaxOutputTokens.Value);
            await foreach (var update in inner.GetStreamingResponseAsync(messages, retry, cancellationToken)
                               .WithCancellation(cancellationToken).ConfigureAwait(false))
                yield return update;
            yield break;
        }

        while (hasNext)
        {
            yield return first.Current;
            hasNext = await first.MoveNextAsync().ConfigureAwait(false);
        }
    }

    private static bool TryGetRetryOptions(Exception exception, ChatOptions options, out ChatOptions retry)
    {
        retry = null;
        var status = exception switch
        {
            ClientResultException client => client.Status,
            HttpRequestException http when http.StatusCode.HasValue => (int)http.StatusCode.Value,
            _ => 0
        };
        if (status != (int)HttpStatusCode.BadRequest || options?.MaxOutputTokens is not > 1)
            return false;

        var match = ExplicitLimit.Match(exception.Message);
        if (!match.Success || !int.TryParse(match.Groups["limit"].Value.Replace(",", ""),
                NumberStyles.None, CultureInfo.InvariantCulture, out var limit)
            || limit <= 0 || limit >= options.MaxOutputTokens)
            return false;

        retry = options.Clone();
        retry.MaxOutputTokens = limit;
        return true;
    }

    public object GetService(Type serviceType, object serviceKey = null) =>
        serviceType == typeof(IChatClient) ? this : inner.GetService(serviceType, serviceKey);

    public void Dispose() => inner.Dispose();
}

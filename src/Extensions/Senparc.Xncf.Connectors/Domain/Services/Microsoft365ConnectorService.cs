/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Microsoft365ConnectorService.cs
    File description: Web OAuth and Microsoft Graph operations for Microsoft 365 Connector

    Created by: Senparc - 20261203

    Modified by: Senparc - 20261203
    Change description: v1.0.0-preview.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.0-preview.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261218
    Change description: Complete Microsoft 365 callbacks from protected OAuth state without requiring a browser session cookie.

    Modified by: Senparc - 20261218
    Change description: Trace Microsoft 365 authorization persistence stages without logging tokens or authorization codes.

    Modified by: Senparc - 20261218
    Change description: Preserve a valid OAuth token when optional Graph profile loading is unavailable.

    Modified by: Senparc - 20261218
    Change description: Surface safe Microsoft identity token-endpoint error details for OAuth troubleshooting.

    Modified by: Senparc - 20261218
    Change description: Clear stale connector test status after successful Web OAuth token persistence.

    Modified by: Senparc - 20261218
    Change description: Add scope-aware Graph actions for mail folders, drafts, updates, and deletes.

    Modified by: Senparc - 20261218
    Change description: v1.1.0-preview.5 Improve connector action selection and OAuth result handling.

    Modified by: Senparc - 20261227
    Change description: v1.1.0-preview.5 Extend Senparc.Xncf.Connectors capabilities and integration behavior.

----------------------------------------------------------------*/

using System.Collections.Concurrent;
using System.Globalization;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Senparc.Xncf.Connectors.Abstractions;
using Senparc.Xncf.Connectors.Domain.Models.DatabaseModel;

namespace Senparc.Xncf.Connectors.Domain.Services;

public sealed class Microsoft365ConnectorService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> TokenLocks = new(StringComparer.Ordinal);
    private const string GraphRoot = "https://graph.microsoft.com/v1.0/";
    private readonly ConnectorsSenparcEntities _db;
    private readonly ConnectorSecretProtector _secrets;
    private readonly Microsoft365TokenStore _tokenStore;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<Microsoft365ConnectorService> _logger;

    public Microsoft365ConnectorService(
        ConnectorsSenparcEntities db,
        ConnectorSecretProtector secrets,
        Microsoft365TokenStore tokenStore,
        IHttpClientFactory httpClientFactory,
        ILogger<Microsoft365ConnectorService> logger)
    {
        _db = db;
        _secrets = secrets;
        _tokenStore = tokenStore;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public string GetCallbackPath() => "/Admin/Connectors/Microsoft365/OAuthCallback";

    public string BuildCallbackUrl(string scheme, string host, string? pathBase) =>
        $"{scheme}://{host}{pathBase}{GetCallbackPath()}";

    public async Task<string> BuildAuthorizeUrlAsync(
        string instanceId,
        int adminUserId,
        string redirectUri,
        CancellationToken cancellationToken)
    {
        var instance = await GetInstanceAsync(instanceId, cancellationToken, requireEnabled: false).ConfigureAwait(false);
        var existingToken = await ReadOAuthTokenAsync(instance.PublicId, cancellationToken).ConfigureAwait(false);
        if (existingToken != null && existingToken.AdminUserId != adminUserId)
        {
            throw new Microsoft365ConnectorException(
                "This Microsoft 365 connector is owned by another NCF administrator. Use a separate NCF installation or connector.");
        }
        var config = ConnectorConfigurationCodec.Read(instance.ConfigJson);
        var clientId = Required(config, "clientId", "Application (client) ID");
        _ = RequiredSecret(config, "clientSecret", "Client secret");
        var tenantId = Required(config, "tenantId", "Tenant ID");
        var verifier = Base64Url(RandomNumberGenerator.GetBytes(64));
        var state = _secrets.Protect(JsonSerializer.Serialize(new OAuthState(
            instance.PublicId,
            adminUserId,
            clientId,
            tenantId,
            redirectUri,
            verifier,
            DateTimeOffset.UtcNow)));
        var challenge = Base64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        var scopes = BuildScopes(instance);
        var query = QueryString.Create(new Dictionary<string, string?>
        {
            ["client_id"] = clientId,
            ["response_type"] = "code",
            ["redirect_uri"] = redirectUri,
            ["response_mode"] = "query",
            ["scope"] = string.Join(' ', scopes),
            ["state"] = state,
            ["code_challenge"] = challenge,
            ["code_challenge_method"] = "S256",
            ["prompt"] = "select_account"
        });
        return $"https://login.microsoftonline.com/{Uri.EscapeDataString(tenantId)}/oauth2/v2.0/authorize{query}";
    }

    public async Task<Microsoft365OAuthCallbackResult> CompleteAuthorizationAsync(
        string stateText,
        string code,
        CancellationToken cancellationToken)
    {
        OAuthState state;
        try
        {
            state = JsonSerializer.Deserialize<OAuthState>(_secrets.Unprotect(stateText), JsonOptions)
                    ?? throw new JsonException();
        }
        catch (Exception ex) when (ex is JsonException or CryptographicException or FormatException)
        {
            throw new Microsoft365ConnectorException("Microsoft 365 authorization state is invalid or expired.", ex);
        }

        if (state.CreatedAt < DateTimeOffset.UtcNow.AddMinutes(-10)
            || state.CreatedAt > DateTimeOffset.UtcNow.AddMinutes(2))
        {
            throw new Microsoft365ConnectorException("Microsoft 365 authorization state is invalid or expired.");
        }

        var adminUserId = state.AdminUserId;
        _logger.LogInformation(
            "Microsoft 365 OAuth callback state validated for connector instance {InstanceId}.",
            state.InstanceId);
        var instance = await GetInstanceAsync(state.InstanceId, cancellationToken, requireEnabled: false).ConfigureAwait(false);
        var existingToken = await ReadOAuthTokenAsync(instance.PublicId, cancellationToken).ConfigureAwait(false);
        if (existingToken != null && existingToken.AdminUserId != adminUserId)
        {
            throw new Microsoft365ConnectorException(
                "This Microsoft 365 connector is owned by another NCF administrator.");
        }
        var config = ConnectorConfigurationCodec.Read(instance.ConfigJson);
        var clientSecret = RequiredSecret(config, "clientSecret", "Client secret");
        if (!string.Equals(Required(config, "clientId", "Application (client) ID"), state.ClientId, StringComparison.Ordinal))
        {
            throw new Microsoft365ConnectorException("The Microsoft 365 connector configuration changed during sign-in. Please start again.");
        }

        _logger.LogInformation(
            "Microsoft 365 OAuth state validated for connector instance {InstanceId}; exchanging the authorization code.",
            instance.PublicId);
        var token = await ExchangeTokenAsync(state, code, null, clientSecret, cancellationToken).ConfigureAwait(false);
        GraphProfile? account = null;
        try
        {
            account = await GetProfileAsync(token.AccessToken, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is Microsoft365ConnectorException or HttpRequestException or JsonException)
        {
            _logger.LogWarning(
                ex,
                "Microsoft 365 OAuth token was issued for connector instance {InstanceId}, but the Graph profile could not be loaded.",
                instance.PublicId);
        }
        var displayName = string.IsNullOrWhiteSpace(account?.DisplayName)
            ? ConnectorsResource.Get("Connector.M365.Name", "Microsoft 365")
            : account.DisplayName;
        var userPrincipalName = account?.UserPrincipalName ?? account?.Mail;
        var oauth = new Microsoft365OAuthToken(
            token.AccessToken,
            token.RefreshToken,
            DateTimeOffset.UtcNow.AddSeconds(Math.Max(60, token.ExpiresIn - 60)),
            account?.Id ?? string.Empty,
            displayName,
            userPrincipalName,
            adminUserId,
            state.RedirectUri,
            token.Scope);
        await _tokenStore.WriteAsync(
                instance.PublicId,
                JsonSerializer.Serialize(oauth, JsonOptions),
                cancellationToken)
            .ConfigureAwait(false);
        instance.ClearTestResult();
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        _logger.LogInformation(
            "Microsoft 365 OAuth token persisted and stale test status cleared for connector instance {InstanceId}.",
            instance.PublicId);
        return new Microsoft365OAuthCallbackResult(
            instance.PublicId,
            displayName,
            userPrincipalName ?? displayName);
    }

    public async Task DisconnectAsync(string instanceId, int adminUserId, CancellationToken cancellationToken)
    {
        var instance = await GetInstanceAsync(instanceId, cancellationToken, requireEnabled: false).ConfigureAwait(false);
        var token = await ReadOAuthTokenAsync(instance.PublicId, cancellationToken).ConfigureAwait(false);
        if (token != null && token.AdminUserId != adminUserId)
        {
            throw new Microsoft365ConnectorException("Only the Microsoft 365 account owner can disconnect this connector.");
        }

        _tokenStore.Delete(instance.PublicId);
    }

    public void DeleteLocalToken(string instanceId) => _tokenStore.Delete(instanceId);

    public async Task<ConnectorMicrosoft365Status> GetStatusAsync(string instanceId, CancellationToken cancellationToken)
    {
        var instance = await _db.ConnectorInstances
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.PublicId == instanceId, cancellationToken)
            .ConfigureAwait(false);
        if (instance == null || !string.Equals(instance.ConnectorKey, Microsoft365Connector.ProviderKey, StringComparison.OrdinalIgnoreCase))
        {
            return ConnectorMicrosoft365Status.NotConnected;
        }
        Microsoft365OAuthToken? token;
        try
        {
            token = await ReadOAuthTokenAsync(instance.PublicId, cancellationToken).ConfigureAwait(false);
        }
        catch (Microsoft365ConnectorException ex)
        {
            _logger.LogWarning(
                ex,
                "Microsoft 365 OAuth token could not be read for connector instance {InstanceId}.",
                instance.PublicId);
            return ConnectorMicrosoft365Status.NotConnected;
        }
        if (token == null)
        {
            _logger.LogInformation(
                "Microsoft 365 OAuth token is not present for connector instance {InstanceId}.",
                instance.PublicId);
        }
        return token == null
            ? ConnectorMicrosoft365Status.NotConnected
            : new ConnectorMicrosoft365Status(
                true,
                token.DisplayName,
                token.UserPrincipalName,
                token.AdminUserId,
                ParseGrantedScopes(token.Scope));
    }

    public async Task<ConnectorTestResult> TestAsync(string instanceId, CancellationToken cancellationToken)
    {
        try
        {
            var token = await GetValidTokenAsync(
                    instanceId,
                    cancellationToken,
                    requireEnabled: false)
                .ConfigureAwait(false);
            var profile = await GetProfileAsync(token.AccessToken, cancellationToken).ConfigureAwait(false);
            return new ConnectorTestResult(
                true,
                ConnectorsResource.Format(
                    "Connector.M365.ConnectedAs",
                    "Connected as {0}.",
                    profile.UserPrincipalName ?? profile.DisplayName));
        }
        catch (Microsoft365ConnectorException ex)
        {
            return new ConnectorTestResult(false, ex.Message);
        }
    }

    public async Task<string> InvokeAsync(
        string instanceId,
        string actionKey,
        IReadOnlyDictionary<string, string> arguments,
        CancellationToken cancellationToken)
    {
        var token = await GetValidTokenAsync(instanceId, cancellationToken).ConfigureAwait(false);
        var grantedScopes = ParseGrantedScopes(token.Scope);
        var missingScopes = RequiredScopes(actionKey)
            .Where(scope => !HasScope(grantedScopes, scope))
            .ToArray();
        if (missingScopes.Length > 0)
        {
            throw new Microsoft365ConnectorException(
                $"Microsoft Graph permission is not granted for this action: {string.Join(", ", missingScopes)}. Reconnect Microsoft 365 after granting it.");
        }

        if (actionKey.Equals(Microsoft365Connector.ReadDailyBriefAction, StringComparison.OrdinalIgnoreCase))
        {
            var mailTask = InvokeMailAsync(instanceId, arguments, cancellationToken);
            var calendarTask = InvokeCalendarAsync(instanceId, arguments, cancellationToken);
            var plannerTask = InvokePlannerAsync(instanceId, cancellationToken);
            var todoTask = InvokeTodoAsync(instanceId, cancellationToken);
            await Task.WhenAll(mailTask, calendarTask, plannerTask, todoTask).ConfigureAwait(false);
            return JsonSerializer.Serialize(new
            {
                generatedAt = DateTimeOffset.UtcNow,
                outlookMail = JsonSerializer.Deserialize<JsonElement>(mailTask.Result),
                outlookCalendar = JsonSerializer.Deserialize<JsonElement>(calendarTask.Result),
                planner = JsonSerializer.Deserialize<JsonElement>(plannerTask.Result),
                todo = JsonSerializer.Deserialize<JsonElement>(todoTask.Result)
            }, JsonOptions);
        }

        return actionKey.ToLowerInvariant() switch
        {
            Microsoft365Connector.ReadMailAction => await InvokeMailAsync(instanceId, arguments, cancellationToken).ConfigureAwait(false),
            Microsoft365Connector.ReadCalendarAction => await InvokeCalendarAsync(instanceId, arguments, cancellationToken).ConfigureAwait(false),
            Microsoft365Connector.ReadPlannerAction => await InvokePlannerAsync(instanceId, cancellationToken).ConfigureAwait(false),
            Microsoft365Connector.ReadTodoAction => await InvokeTodoAsync(instanceId, cancellationToken).ConfigureAwait(false),
            Microsoft365Connector.ListMailFoldersAction => await InvokeMailFoldersAsync(instanceId, cancellationToken).ConfigureAwait(false),
            Microsoft365Connector.CreateMailDraftAction => await CreateMailDraftAsync(instanceId, arguments, cancellationToken).ConfigureAwait(false),
            Microsoft365Connector.UpdateMailAction => await UpdateMailAsync(instanceId, arguments, cancellationToken).ConfigureAwait(false),
            Microsoft365Connector.DeleteMailAction => await DeleteMailAsync(instanceId, arguments, cancellationToken).ConfigureAwait(false),
            Microsoft365Connector.SendMailAction => await SendMailToSelfAsync(instanceId, arguments, cancellationToken).ConfigureAwait(false),
            _ => throw new Microsoft365ConnectorException("The Microsoft 365 action is not supported.")
        };
    }

    private async Task<string> InvokeMailAsync(
        string instanceId,
        IReadOnlyDictionary<string, string> arguments,
        CancellationToken cancellationToken)
    {
        var (start, end) = ResolveRange(arguments);
        var filter = Uri.EscapeDataString($"receivedDateTime ge {start:O} and receivedDateTime lt {end:O}");
        var folderId = arguments.TryGetValue("folderId", out var requestedFolderId)
            ? requestedFolderId?.Trim()
            : null;
        var resource = string.IsNullOrWhiteSpace(folderId)
            ? "me/mailFolders/inbox/messages"
            : $"me/mailFolders/{Uri.EscapeDataString(folderId)}/messages";
        return await GraphGetPagedJsonAsync(
                instanceId,
                $"{resource}?$filter={filter}&$select=id,subject,from,receivedDateTime,importance,isRead,webLink&$orderby=receivedDateTime desc&$top=50",
                maxPages: 10,
                cancellationToken)
            .ConfigureAwait(false);
    }

    private Task<string> InvokeMailFoldersAsync(
        string instanceId,
        CancellationToken cancellationToken) =>
        GraphGetPagedJsonAsync(
            instanceId,
            "me/mailFolders?$select=id,displayName,parentFolderId,childFolderCount,totalItemCount,unreadItemCount,isHidden&includeHiddenFolders=true&$top=100",
            maxPages: 10,
            cancellationToken);

    private async Task<string> CreateMailDraftAsync(
        string instanceId,
        IReadOnlyDictionary<string, string> arguments,
        CancellationToken cancellationToken)
    {
        var subject = Required(arguments, "subject", "Subject");
        var body = Required(arguments, "body", "Body");
        var payload = JsonSerializer.Serialize(new
        {
            subject,
            body = new { contentType = "Text", content = body }
        }, JsonOptions);
        return await SendGraphAsync(
                (await GetValidTokenAsync(instanceId, cancellationToken).ConfigureAwait(false)).AccessToken,
                HttpMethod.Post,
                "me/messages",
                payload,
                cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task<string> UpdateMailAsync(
        string instanceId,
        IReadOnlyDictionary<string, string> arguments,
        CancellationToken cancellationToken)
    {
        var messageId = Required(arguments, "messageId", "Message ID");
        var changes = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        if (arguments.TryGetValue("subject", out var subject) && !string.IsNullOrWhiteSpace(subject))
        {
            changes["subject"] = subject.Trim();
        }
        if (arguments.TryGetValue("body", out var body) && !string.IsNullOrWhiteSpace(body))
        {
            changes["body"] = new { contentType = "Text", content = body };
        }
        if (arguments.TryGetValue("isRead", out var isRead)
            && bool.TryParse(isRead, out var readState))
        {
            changes["isRead"] = readState;
        }
        if (changes.Count == 0)
        {
            throw new Microsoft365ConnectorException("Provide at least one message field to update.");
        }
        var token = await GetValidTokenAsync(instanceId, cancellationToken).ConfigureAwait(false);
        await SendGraphAsync(
                token.AccessToken,
                HttpMethod.Patch,
                $"me/messages/{Uri.EscapeDataString(messageId)}",
                JsonSerializer.Serialize(changes, JsonOptions),
                cancellationToken)
            .ConfigureAwait(false);
        return JsonSerializer.Serialize(new { success = true, messageId }, JsonOptions);
    }

    private async Task<string> DeleteMailAsync(
        string instanceId,
        IReadOnlyDictionary<string, string> arguments,
        CancellationToken cancellationToken)
    {
        var messageId = Required(arguments, "messageId", "Message ID");
        var token = await GetValidTokenAsync(instanceId, cancellationToken).ConfigureAwait(false);
        await SendGraphAsync(
                token.AccessToken,
                HttpMethod.Delete,
                $"me/messages/{Uri.EscapeDataString(messageId)}",
                null,
                cancellationToken)
            .ConfigureAwait(false);
        return JsonSerializer.Serialize(new { success = true, messageId }, JsonOptions);
    }

    private async Task<string> InvokeCalendarAsync(
        string instanceId,
        IReadOnlyDictionary<string, string> arguments,
        CancellationToken cancellationToken)
    {
        var (start, end) = ResolveRange(arguments);
        var query = QueryString.Create(new Dictionary<string, string?>
        {
            ["startDateTime"] = start.ToString("O"),
            ["endDateTime"] = end.ToString("O")
        });
        return await GraphGetPagedJsonAsync(
                instanceId,
                $"me/calendarView{query}&$select=id,subject,start,end,location,organizer,isAllDay,webLink&$orderby=start/dateTime&$top=100",
                maxPages: 10,
                cancellationToken)
            .ConfigureAwait(false);
    }

    private Task<string> InvokePlannerAsync(string instanceId, CancellationToken cancellationToken) =>
        GraphGetPagedJsonAsync(
            instanceId,
            "me/planner/tasks?$select=id,title,planId,bucketId,percentComplete,priority,dueDateTime,createdDateTime&$top=200",
            maxPages: 10,
            cancellationToken);

    private async Task<string> InvokeTodoAsync(string instanceId, CancellationToken cancellationToken)
    {
        var token = await GetValidTokenAsync(instanceId, cancellationToken).ConfigureAwait(false);
        var lists = await GraphGetPagedWithTokenAsync(
                token.AccessToken,
                "me/todo/lists?$select=id,displayName,isOwner,isShared",
                maxPages: 10,
                cancellationToken)
            .ConfigureAwait(false);
        using var document = JsonDocument.Parse(lists);
        var result = new List<JsonElement>();
        foreach (var list in document.RootElement.GetProperty("value").EnumerateArray())
        {
            var id = list.GetProperty("id").GetString();
            if (string.IsNullOrWhiteSpace(id))
            {
                continue;
            }
            var tasksJson = await GraphGetPagedWithTokenAsync(
                    token.AccessToken,
                    $"me/todo/lists/{Uri.EscapeDataString(id)}/tasks?$filter=status ne 'completed'&$select=id,title,status,importance,dueDateTime,reminderDateTime,body,createdDateTime&$top=100",
                    maxPages: 10,
                    cancellationToken)
                .ConfigureAwait(false);
            using var tasks = JsonDocument.Parse(tasksJson);
            result.Add(JsonSerializer.SerializeToElement(new
            {
                id,
                displayName = list.GetProperty("displayName").GetString(),
                tasks = tasks.RootElement.GetProperty("value")
            }));
        }
        return JsonSerializer.Serialize(new { value = result }, JsonOptions);
    }

    private async Task<string> SendMailToSelfAsync(
        string instanceId,
        IReadOnlyDictionary<string, string> arguments,
        CancellationToken cancellationToken)
    {
        var subject = Required(arguments, "subject", "Subject");
        var body = Required(arguments, "body", "Body");
        var token = await GetValidTokenAsync(instanceId, cancellationToken).ConfigureAwait(false);
        var account = token.UserPrincipalName ?? throw new Microsoft365ConnectorException(
            "The connected Microsoft 365 account does not provide a mailbox address. Reconnect the account.");
        var payload = JsonSerializer.Serialize(new
        {
            message = new
            {
                subject,
                body = new { contentType = "Text", content = body },
                toRecipients = new[] { new { emailAddress = new { address = account } } }
            },
            saveToSentItems = true
        }, JsonOptions);
        await SendGraphAsync(
                token.AccessToken,
                HttpMethod.Post,
                "me/sendMail",
                payload,
                cancellationToken)
            .ConfigureAwait(false);
        return JsonSerializer.Serialize(new
        {
            success = true,
            recipient = account,
            subject
        }, JsonOptions);
    }

    private async Task<string> GraphGetPagedJsonAsync(
        string instanceId,
        string path,
        int maxPages,
        CancellationToken cancellationToken)
    {
        var token = await GetValidTokenAsync(instanceId, cancellationToken).ConfigureAwait(false);
        return await GraphGetPagedWithTokenAsync(
                token.AccessToken,
                path,
                maxPages,
                cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task<string> GraphGetPagedWithTokenAsync(
        string accessToken,
        string path,
        int maxPages,
        CancellationToken cancellationToken)
    {
        var values = new List<JsonElement>();
        var nextLink = path;
        for (var page = 0; page < maxPages && !string.IsNullOrWhiteSpace(nextLink); page++)
        {
            var json = await SendGraphAsync(
                    accessToken,
                    HttpMethod.Get,
                    nextLink,
                    null,
                    cancellationToken)
                .ConfigureAwait(false);
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.TryGetProperty("value", out var pageValues)
                && pageValues.ValueKind == JsonValueKind.Array)
            {
                values.AddRange(pageValues.EnumerateArray().Select(item => item.Clone()));
            }
            nextLink = document.RootElement.TryGetProperty("@odata.nextLink", out var link)
                ? link.GetString()
                : null;
        }
        return JsonSerializer.Serialize(new { value = values }, JsonOptions);
    }

    private async Task<string> SendGraphAsync(
        string accessToken,
        HttpMethod method,
        string path,
        string? payload,
        CancellationToken cancellationToken)
    {
        Uri uri;
        if (Uri.TryCreate(path, UriKind.Absolute, out var absolute))
        {
            if (!absolute.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase)
                || !absolute.Host.Equals("graph.microsoft.com", StringComparison.OrdinalIgnoreCase)
                || !absolute.IsDefaultPort)
            {
                throw new Microsoft365ConnectorException(
                    "Microsoft Graph returned an unsafe next-page address.");
            }
            uri = absolute;
        }
        else
        {
            uri = new Uri(GraphRoot + path);
        }
        using var request = new HttpRequestMessage(method, uri);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        if (payload != null)
        {
            request.Content = new StringContent(payload, Encoding.UTF8, "application/json");
        }
        using var response = await _httpClientFactory.CreateClient(nameof(Microsoft365ConnectorService))
            .SendAsync(request, cancellationToken)
            .ConfigureAwait(false);
        var content = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            var message = ExtractGraphError(content) ?? $"Microsoft Graph returned HTTP {(int)response.StatusCode}.";
            _logger.LogWarning("Microsoft Graph action failed with HTTP {StatusCode}; response={Message}", (int)response.StatusCode, message);
            throw new Microsoft365ConnectorException(
                response.StatusCode == System.Net.HttpStatusCode.Forbidden
                    ? "Microsoft Graph denied the action. Reconnect Microsoft 365 and approve the required permission."
                    : message);
        }
        return content;
    }

    private async Task<Microsoft365OAuthToken> GetValidTokenAsync(
        string instanceId,
        CancellationToken cancellationToken,
        bool requireEnabled = true)
    {
        var instance = await GetInstanceAsync(instanceId, cancellationToken, requireEnabled).ConfigureAwait(false);
        var config = ConnectorConfigurationCodec.Read(instance.ConfigJson);
        var token = await ReadOAuthTokenAsync(instance.PublicId, cancellationToken).ConfigureAwait(false)
            ?? throw new Microsoft365ConnectorException(
                "Microsoft 365 is not connected. Save the connector and choose Connect Microsoft 365.");
        if (token.ExpiresAt > DateTimeOffset.UtcNow.AddMinutes(2))
        {
            return token;
        }
        var gate = TokenLocks.GetOrAdd(instance.PublicId, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            token = await ReadOAuthTokenAsync(instance.PublicId, cancellationToken).ConfigureAwait(false)
                ?? throw new Microsoft365ConnectorException("Microsoft 365 is not connected.");
            if (token.ExpiresAt > DateTimeOffset.UtcNow.AddMinutes(2))
            {
                return token;
            }
            if (string.IsNullOrWhiteSpace(token.RefreshToken))
            {
                throw new Microsoft365ConnectorException(
                    "The Microsoft 365 refresh token is unavailable. Reconnect Microsoft 365.");
            }

            var tenantId = Required(config, "tenantId", "Tenant ID");
            var clientId = Required(config, "clientId", "Application (client) ID");
            var clientSecret = RequiredSecret(config, "clientSecret", "Client secret");
            var refreshed = await ExchangeTokenAsync(
                    new OAuthState(
                        instanceId,
                        token.AdminUserId,
                        clientId,
                        tenantId,
                        token.RedirectUri,
                        string.Empty,
                        DateTimeOffset.UtcNow),
                    null,
                    token.RefreshToken,
                    clientSecret,
                    cancellationToken)
                .ConfigureAwait(false);
            var updated = token with
            {
                AccessToken = refreshed.AccessToken,
                RefreshToken = string.IsNullOrWhiteSpace(refreshed.RefreshToken)
                    ? token.RefreshToken
                    : refreshed.RefreshToken,
                ExpiresAt = DateTimeOffset.UtcNow.AddSeconds(Math.Max(60, refreshed.ExpiresIn - 60)),
                Scope = refreshed.Scope ?? token.Scope
            };
            await _tokenStore.WriteAsync(
                    instance.PublicId,
                    JsonSerializer.Serialize(updated, JsonOptions),
                    cancellationToken)
                .ConfigureAwait(false);
            return updated;
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<TokenResponse> ExchangeTokenAsync(
        OAuthState state,
        string? code,
        string? refreshToken,
        string clientSecret,
        CancellationToken cancellationToken)
    {
        var body = new Dictionary<string, string>
        {
            ["client_id"] = state.ClientId,
            ["client_secret"] = clientSecret,
            ["redirect_uri"] = state.RedirectUri
        };
        if (!string.IsNullOrWhiteSpace(code))
        {
            body["grant_type"] = "authorization_code";
            body["code"] = code;
            body["code_verifier"] = state.CodeVerifier;
        }
        else
        {
            body["grant_type"] = "refresh_token";
            body["refresh_token"] = refreshToken ?? string.Empty;
        }

        using var content = new FormUrlEncodedContent(body);
        using var response = await _httpClientFactory.CreateClient(nameof(Microsoft365ConnectorService))
            .PostAsync(
                $"https://login.microsoftonline.com/{Uri.EscapeDataString(state.TenantId)}/oauth2/v2.0/token",
                content,
                cancellationToken)
            .ConfigureAwait(false);
        var text = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            var oauthError = ParseOAuthError(text);
            _logger.LogWarning(
                "Microsoft 365 token exchange failed with HTTP {StatusCode}; error={ErrorCode}; description={ErrorDescription}.",
                (int)response.StatusCode,
                oauthError.Code ?? "unknown",
                oauthError.Description ?? "none");
            throw new Microsoft365ConnectorException(
                DescribeOAuthError(oauthError)
                    ?? "Microsoft 365 sign-in or token refresh failed. Confirm the Web app registration, client secret, redirect URI, and PKCE settings, then reconnect.");
        }
        var token = JsonSerializer.Deserialize<TokenResponse>(text, JsonOptions)
            ?? throw new Microsoft365ConnectorException("Microsoft 365 returned an invalid token response.");
        if (string.IsNullOrWhiteSpace(token.AccessToken) || token.ExpiresIn <= 0)
        {
            throw new Microsoft365ConnectorException("Microsoft 365 returned an incomplete token response.");
        }
        return token;
    }

    private async Task<GraphProfile> GetProfileAsync(string accessToken, CancellationToken cancellationToken)
    {
        var json = await SendGraphAsync(
                accessToken,
                HttpMethod.Get,
                "me?$select=id,displayName,userPrincipalName,mail",
                null,
                cancellationToken)
            .ConfigureAwait(false);
        var profile = JsonSerializer.Deserialize<GraphProfile>(json, JsonOptions)
            ?? throw new Microsoft365ConnectorException("Microsoft Graph returned an invalid user profile.");
        if (!string.IsNullOrWhiteSpace(profile.Mail))
        {
            profile = profile with { UserPrincipalName = profile.Mail };
        }
        return profile;
    }

    private async Task<ConnectorInstance> GetInstanceAsync(
        string instanceId,
        CancellationToken cancellationToken,
        bool requireEnabled = true) =>
        await _db.ConnectorInstances.FirstOrDefaultAsync(
                item => item.PublicId == instanceId
                        && item.ConnectorKey == Microsoft365Connector.ProviderKey
                        && (!requireEnabled || item.Enabled),
                cancellationToken)
            .ConfigureAwait(false)
        ?? throw new Microsoft365ConnectorException(
            "The Microsoft 365 connector does not exist or is disabled.");

    private async Task<Microsoft365OAuthToken?> ReadOAuthTokenAsync(
        string instanceId,
        CancellationToken cancellationToken)
    {
        var json = await _tokenStore.ReadAsync(instanceId, cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }
        try
        {
            return JsonSerializer.Deserialize<Microsoft365OAuthToken>(json, JsonOptions);
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Unable to read stored Microsoft 365 OAuth token.");
            return null;
        }
    }

    public static bool IsActionAuthorized(
        string actionKey,
        IReadOnlyCollection<string> grantedScopes)
    {
        var required = RequiredScopes(actionKey);
        return required.Length == 0
            || required.All(scope => HasScope(grantedScopes, scope));
    }

    private static string[] RequiredScopes(string actionKey) =>
        actionKey.ToLowerInvariant() switch
        {
            Microsoft365Connector.ReadDailyBriefAction =>
                ["Mail.Read", "Calendars.Read", "Tasks.Read"],
            Microsoft365Connector.ReadMailAction =>
                ["Mail.Read"],
            Microsoft365Connector.ReadCalendarAction =>
                ["Calendars.Read"],
            Microsoft365Connector.ReadPlannerAction or Microsoft365Connector.ReadTodoAction =>
                ["Tasks.Read"],
            Microsoft365Connector.ListMailFoldersAction =>
                ["MailboxFolder.Read"],
            Microsoft365Connector.CreateMailDraftAction
                or Microsoft365Connector.UpdateMailAction
                or Microsoft365Connector.DeleteMailAction =>
                ["Mail.ReadWrite"],
            Microsoft365Connector.SendMailAction =>
                ["Mail.Send"],
            _ => []
        };

    private static IReadOnlyList<string> ParseGrantedScopes(string? scope) =>
        (scope ?? string.Empty)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(item => item.StartsWith("https://graph.microsoft.com/", StringComparison.OrdinalIgnoreCase)
                ? item["https://graph.microsoft.com/".Length..]
                : item)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(item => item, StringComparer.OrdinalIgnoreCase)
            .ToArray();

    private static bool HasScope(IReadOnlyCollection<string> grantedScopes, string requiredScope) =>
        grantedScopes.Contains(requiredScope, StringComparer.OrdinalIgnoreCase)
        || requiredScope.Equals("Mail.Read", StringComparison.OrdinalIgnoreCase)
            && grantedScopes.Contains("Mail.ReadWrite", StringComparer.OrdinalIgnoreCase);

    private static string[] BuildScopes(ConnectorInstance instance)
    {
        var enabled = ConnectorConfigurationCodec.ReadList(instance.EnabledActionsJson);
        var scopes = new List<string> { "openid", "profile", "offline_access" };
        void AddGraph(string scope)
        {
            var value = "https://graph.microsoft.com/" + scope;
            if (!scopes.Contains(value, StringComparer.OrdinalIgnoreCase))
            {
                scopes.Add(value);
            }
        }

        if (enabled.Any(action => action is Microsoft365Connector.ReadDailyBriefAction
            or Microsoft365Connector.ReadMailAction))
        {
            AddGraph("Mail.Read");
        }
        if (enabled.Any(action => action is Microsoft365Connector.CreateMailDraftAction
            or Microsoft365Connector.UpdateMailAction
            or Microsoft365Connector.DeleteMailAction))
        {
            AddGraph("Mail.ReadWrite");
        }
        if (enabled.Contains(Microsoft365Connector.ListMailFoldersAction, StringComparer.OrdinalIgnoreCase))
        {
            AddGraph("MailboxFolder.Read");
        }
        if (enabled.Any(action => action is Microsoft365Connector.ReadDailyBriefAction
            or Microsoft365Connector.ReadCalendarAction))
        {
            AddGraph("Calendars.Read");
        }
        if (enabled.Any(action => action is Microsoft365Connector.ReadDailyBriefAction
            or Microsoft365Connector.ReadPlannerAction
            or Microsoft365Connector.ReadTodoAction))
        {
            AddGraph("Tasks.Read");
        }
        if (enabled.Contains(Microsoft365Connector.SendMailAction, StringComparer.OrdinalIgnoreCase))
        {
            AddGraph("Mail.Send");
        }
        AddGraph("User.Read");
        return scopes.ToArray();
    }

    private static (DateTimeOffset start, DateTimeOffset end) ResolveRange(
        IReadOnlyDictionary<string, string> arguments)
    {
        var now = DateTimeOffset.UtcNow;
        var utcToday = new DateTimeOffset(now.Year, now.Month, now.Day, 0, 0, 0, TimeSpan.Zero);
        var start = ParseDate(arguments, "startTime", utcToday);
        var end = ParseDate(arguments, "endTime", start.AddDays(1));
        if (start >= end)
        {
            throw new Microsoft365ConnectorException("The Microsoft 365 start time must be earlier than the end time.");
        }
        if (end - start > TimeSpan.FromDays(31))
        {
            throw new Microsoft365ConnectorException("The Microsoft 365 query range cannot exceed 31 days.");
        }
        return (start, end);
    }

    private static DateTimeOffset ParseDate(
        IReadOnlyDictionary<string, string> arguments,
        string key,
        DateTimeOffset fallback)
    {
        if (!arguments.TryGetValue(key, out var value) || string.IsNullOrWhiteSpace(value))
        {
            return fallback;
        }
        return DateTimeOffset.TryParse(
            value,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out var parsed)
            ? parsed.ToUniversalTime()
            : throw new Microsoft365ConnectorException($"The Microsoft 365 {key} value is not a valid date or time.");
    }

    private static string? ExtractGraphError(string content)
    {
        try
        {
            using var document = JsonDocument.Parse(content);
            return document.RootElement.GetProperty("error").GetProperty("message").GetString();
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or KeyNotFoundException)
        {
            return null;
        }
    }

    private static OAuthError ParseOAuthError(string content)
    {
        try
        {
            using var document = JsonDocument.Parse(content);
            var root = document.RootElement;
            var code = root.TryGetProperty("error", out var error)
                ? error.GetString()
                : null;
            var description = root.TryGetProperty("error_description", out var errorDescription)
                ? errorDescription.GetString()
                : null;
            return new OAuthError(code, NormalizeOAuthErrorDescription(description));
        }
        catch (JsonException)
        {
            return new OAuthError(null, null);
        }
    }

    private static string? NormalizeOAuthErrorDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return null;
        }

        var normalized = description.Trim();
        return normalized.Length <= 500 ? normalized : normalized[..500];
    }

    private static string? DescribeOAuthError(OAuthError error) =>
        HasOAuthCode(error, "AADSTS7000218")
            ? ConnectorsResource.Get(
                "Connector.M365.Error.PublicClientRequired",
                "Microsoft Entra requires a client secret for this application. Configure the Web app client secret and reconnect.")
            : HasOAuthCode(error, "AADSTS7000215")
                ? ConnectorsResource.Get(
                    "Connector.M365.Error.ClientSecretInvalid",
                    "The Microsoft Entra client secret is invalid or expired. Enter the secret value, not its secret ID, and reconnect.")
            : HasOAuthCode(error, "AADSTS700016")
                ? ConnectorsResource.Get(
                    "Connector.M365.Error.ApplicationNotFound",
                    "Microsoft Entra could not find this application in the selected tenant. Check that the Application (client) ID and Tenant ID belong together.")
                : error.Code?.ToUpperInvariant() switch
        {
            "AADSTS50011" =>
                ConnectorsResource.Get(
                    "Connector.M365.Error.RedirectUriMismatch",
                    "The OAuth redirect URI does not match the Microsoft Entra app registration. Register the clean callback URI shown on the Connector page exactly."),
            "AADSTS54005" =>
                ConnectorsResource.Get(
                    "Connector.M365.Error.CodeAlreadyRedeemed",
                    "The Microsoft Entra authorization code was already redeemed. Start a new Microsoft 365 connection and do not refresh or reuse the callback page."),
            "AADSTS70008" or "AADSTS70000" =>
                ConnectorsResource.Get(
                    "Connector.M365.Error.CodeExpiredOrPkceMismatch",
                    "The Microsoft Entra authorization code expired or the PKCE verifier did not match. Start a new Microsoft 365 connection."),
            "INVALID_CLIENT" =>
                ConnectorsResource.Get(
                    "Connector.M365.Error.InvalidClient",
                    "Microsoft Entra rejected the Web client application. Check the Application (client) ID, Tenant ID, Web redirect URI, and client secret."),
            _ => error.Description
        };

    private static bool HasOAuthCode(OAuthError error, string code) =>
        string.Equals(error.Code, code, StringComparison.OrdinalIgnoreCase)
        || error.Description?.Contains(code, StringComparison.OrdinalIgnoreCase) == true;

    private static string Required(IReadOnlyDictionary<string, string> values, string key, string label) =>
        values.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : throw new Microsoft365ConnectorException($"Configure {label} before using Microsoft 365.");

    private string RequiredSecret(
        IReadOnlyDictionary<string, string> values,
        string key,
        string label)
    {
        var stored = Required(values, key, label);
        try
        {
            var value = _secrets.Unprotect(stored);
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new Microsoft365ConnectorException($"Configure {label} before using Microsoft 365.");
            }
            return value.Trim();
        }
        catch (Microsoft365ConnectorException)
        {
            throw;
        }
        catch (Exception ex) when (ex is CryptographicException or InvalidOperationException)
        {
            throw new Microsoft365ConnectorException(
                $"The stored {label} can no longer be decrypted. Edit the connector and enter it again.",
                ex);
        }
    }

    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private sealed record OAuthState(
        string InstanceId,
        int AdminUserId,
        string ClientId,
        string TenantId,
        string RedirectUri,
        string CodeVerifier,
        DateTimeOffset CreatedAt);

    private sealed record OAuthError(string? Code, string? Description);

    public sealed record ConnectorMicrosoft365Status(
        bool Connected,
        string? DisplayName,
        string? UserPrincipalName,
        int? OwnerAdminUserId,
        IReadOnlyList<string> GrantedScopes)
    {
        public static ConnectorMicrosoft365Status NotConnected { get; } = new(false, null, null, null, []);
    }

    public sealed record Microsoft365OAuthCallbackResult(
        string InstanceId,
        string DisplayName,
        string UserPrincipalName);

    private sealed record Microsoft365OAuthToken(
        string AccessToken,
        string? RefreshToken,
        DateTimeOffset ExpiresAt,
        string AccountId,
        string DisplayName,
        string? UserPrincipalName,
        int AdminUserId,
        string RedirectUri,
        string? Scope);

    private sealed class TokenResponse
    {
        [JsonPropertyName("access_token")]
        public string AccessToken { get; init; } = string.Empty;

        [JsonPropertyName("refresh_token")]
        public string? RefreshToken { get; init; }

        [JsonPropertyName("expires_in")]
        public int ExpiresIn { get; init; }

        [JsonPropertyName("scope")]
        public string? Scope { get; init; }
    }

    private sealed record GraphProfile(
        string Id,
        string DisplayName,
        string? UserPrincipalName,
        string? Mail);
}

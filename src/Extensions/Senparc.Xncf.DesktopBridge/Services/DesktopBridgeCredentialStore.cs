/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: DesktopBridgeCredentialStore.cs
    File description: Related implementation.

    Created by: Senparc - 20260801

    Modified by: Senparc - 20260804
    Change description: v0.3.0-preview3 Updated module behavior and related support.

    Modified by: Senparc - 20260804
    Change description: v0.3.0-preview3 Updated module behavior and related support.

    Modified by: Senparc - 20261103
    Change description: v0.4.8 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.4.12 Localized DesktopBridge pairing and runtime surfaces

    Modified by: Senparc - 20261127
    Change description: v0.4.12.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preivew.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using Senparc.Ncf.Shared.Abstractions.NeuBell;
using Senparc.Xncf.DesktopBridge.Models;

namespace Senparc.Xncf.DesktopBridge.Services;

/// <summary>
/// Maintains bounded desktop pairing requests and short-lived authorized sessions.
/// Tokens are stored only as SHA-256 hashes and authorization comparisons use constant-time equality.
/// </summary>
public sealed class DesktopBridgeCredentialStore
{
    public static readonly TimeSpan PairingLifetime = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(24);
    public const int PollIntervalSeconds = 2;

    private const int MaxPendingPerAddress = 3;
    private const int MaxPendingRequests = 100;
    private const int MaxActiveSessions = 100;
    private const string DeviceCodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    private readonly object _gate = new();
    private readonly byte[]? _legacyTokenHash;
    private readonly INeuBellPublisher? _neuBellPublisher;
    private readonly Dictionary<Guid, PendingPairing> _pendingPairings = new();
    private readonly Dictionary<Guid, SessionCredential> _sessions = new();

    /// <summary>
    /// Initializes the store using the optional legacy environment token and NeuBell publisher.
    /// </summary>
    /// <param name="neuBellPublisher">Optional publisher used to notify administrators of pairing changes.</param>
    public DesktopBridgeCredentialStore(INeuBellPublisher? neuBellPublisher = null)
        : this(Environment.GetEnvironmentVariable(DesktopBridgeTokenValidator.TokenEnvironmentVariable), neuBellPublisher)
    {
    }

    internal DesktopBridgeCredentialStore(string? legacyToken, INeuBellPublisher? neuBellPublisher = null)
    {
        _neuBellPublisher = neuBellPublisher;
        if (!string.IsNullOrWhiteSpace(legacyToken))
        {
            _legacyTokenHash = HashToken(legacyToken);
        }
    }

    public bool IsConfigured
    {
        get
        {
            lock (_gate)
            {
                CleanupExpiredLocked(DateTimeOffset.UtcNow);
                return _legacyTokenHash is { Length: > 0 } || _sessions.Count > 0;
            }
        }
    }

    /// <summary>
    /// Creates a bounded desktop pairing request with a device code and one-time polling secret.
    /// </summary>
    /// <param name="clientName">The display name of the desktop client.</param>
    /// <param name="remoteAddress">The client network address used for rate limiting and display.</param>
    /// <returns>The request ID, device code, polling secret, expiration, and poll interval.</returns>
    /// <exception cref="DesktopBridgePairingRateLimitException">Thrown when pending request limits are exceeded.</exception>
    public DesktopBridgePairingCreateResponse CreatePairingRequest(
        string? clientName,
        string? remoteAddress)
    {
        var now = DateTimeOffset.UtcNow;
        var normalizedAddress = Normalize(remoteAddress, "Unknown address", 128);
        var normalizedClientName = Normalize(clientName, "NcfDesktopApp GUI", 80);

        lock (_gate)
        {
            CleanupExpiredLocked(now);
            var pendingForAddress = _pendingPairings.Values.Count(pairing =>
                pairing.Status == PairingStatus.Pending &&
                string.Equals(pairing.RemoteAddress, normalizedAddress, StringComparison.Ordinal));
            if (pendingForAddress >= MaxPendingPerAddress || _pendingPairings.Count >= MaxPendingRequests)
            {
                throw new DesktopBridgePairingRateLimitException();
            }

            var requestId = Guid.NewGuid();
            var pollSecret = CreateToken();
            var deviceCode = CreateUniqueDeviceCodeLocked();
            var expiresAt = now.Add(PairingLifetime);
            _pendingPairings[requestId] = new PendingPairing(
                requestId,
                deviceCode,
                normalizedClientName,
                normalizedAddress,
                HashToken(pollSecret),
                now,
                expiresAt);
            NotifyNeuBellChanged();

            return new DesktopBridgePairingCreateResponse(
                requestId,
                deviceCode,
                pollSecret,
                expiresAt,
                $"/Admin/DesktopBridge/Index?uid={Register.ModuleUid}",
                PollIntervalSeconds);
        }
    }

    /// <summary>
    /// Polls the status of a pairing request using its request ID and secret.
    /// </summary>
    /// <param name="requestId">The pairing request identifier.</param>
    /// <param name="pollSecret">The polling secret returned when the request was created.</param>
    /// <returns>The pending, approved, denied, expired, or invalid pairing state.</returns>
    public DesktopBridgePairingPollResult Poll(Guid requestId, string? pollSecret)
    {
        if (requestId == Guid.Empty || string.IsNullOrWhiteSpace(pollSecret))
        {
            return DesktopBridgePairingPollResult.Invalid;
        }

        var now = DateTimeOffset.UtcNow;
        var suppliedSecretHash = HashToken(pollSecret);
        lock (_gate)
        {
            if (!_pendingPairings.TryGetValue(requestId, out var pairing) ||
                !CryptographicOperations.FixedTimeEquals(suppliedSecretHash, pairing.PollSecretHash))
            {
                CleanupExpiredLocked(now);
                return DesktopBridgePairingPollResult.Invalid;
            }

            if (pairing.ExpiresAt <= now)
            {
                _pendingPairings.Remove(requestId);
                CleanupExpiredLocked(now);
                return new DesktopBridgePairingPollResult("expired", null, null, "The pairing request has expired. Start a new request.");
            }

            CleanupExpiredLocked(now);
            return pairing.Status switch
            {
                PairingStatus.Pending => new DesktopBridgePairingPollResult("pending"),
                PairingStatus.Denied => new DesktopBridgePairingPollResult(
                    "denied",
                    null,
                    null,
                    "The administrator denied this pairing request."),
                PairingStatus.Approved when !string.IsNullOrEmpty(pairing.SessionTokenDelivery) =>
                    new DesktopBridgePairingPollResult(
                        "approved",
                        pairing.SessionTokenDelivery,
                        pairing.SessionExpiresAt),
                _ => DesktopBridgePairingPollResult.Invalid
            };
        }
    }

    /// <summary>
    /// Approves a pending pairing and creates a bounded session credential.
    /// </summary>
    /// <param name="requestId">The pairing request identifier.</param>
    /// <param name="approvedBy">The administrator display name.</param>
    /// <returns><see langword="true"/> when approval creates a session.</returns>
    public bool Approve(Guid requestId, string? approvedBy)
    {
        var now = DateTimeOffset.UtcNow;
        lock (_gate)
        {
            CleanupExpiredLocked(now);
            if (!_pendingPairings.TryGetValue(requestId, out var pairing) ||
                pairing.Status != PairingStatus.Pending ||
                pairing.ExpiresAt <= now ||
                _sessions.Count >= MaxActiveSessions)
            {
                return false;
            }

            var sessionId = Guid.NewGuid();
            var sessionToken = CreateToken();
            var sessionExpiresAt = now.Add(SessionLifetime);
            _sessions[sessionId] = new SessionCredential(
                sessionId,
                pairing.ClientName,
                pairing.RemoteAddress,
                Normalize(approvedBy, "NCF administrator", 80),
                HashToken(sessionToken),
                now,
                sessionExpiresAt);

            pairing.Status = PairingStatus.Approved;
            pairing.SessionId = sessionId;
            pairing.SessionTokenDelivery = sessionToken;
            pairing.SessionExpiresAt = sessionExpiresAt;
            NotifyNeuBellChanged();
            return true;
        }
    }

    /// <summary>
    /// Denies a pending pairing request.
    /// </summary>
    /// <param name="requestId">The pairing request identifier.</param>
    /// <returns><see langword="true"/> when a pending request was denied.</returns>
    public bool Deny(Guid requestId)
    {
        var now = DateTimeOffset.UtcNow;
        lock (_gate)
        {
            CleanupExpiredLocked(now);
            if (!_pendingPairings.TryGetValue(requestId, out var pairing) ||
                pairing.Status != PairingStatus.Pending)
            {
                return false;
            }

            pairing.Status = PairingStatus.Denied;
            NotifyNeuBellChanged();
            return true;
        }
    }

    /// <summary>
    /// Revokes an active desktop session and cancels its authorization token.
    /// </summary>
    /// <param name="sessionId">The session identifier.</param>
    /// <returns><see langword="true"/> when a session was revoked.</returns>
    public bool Revoke(Guid sessionId)
    {
        lock (_gate)
        {
            if (!_sessions.Remove(sessionId, out var session))
            {
                return false;
            }

            session.RevocationSource.Cancel(throwOnFirstException: false);

            foreach (var pairing in _pendingPairings.Values.Where(x => x.SessionId == sessionId))
            {
                pairing.Status = PairingStatus.Denied;
                pairing.SessionTokenDelivery = null;
                pairing.SessionExpiresAt = null;
            }

            NotifyNeuBellChanged();
            return true;
        }
    }

    /// <summary>
    /// Publishes a best-effort NeuBell change notification after pairing or
    /// session state changes. Completed notifications are ignored; asynchronous
    /// failures are observed without changing the already committed store state.
    /// </summary>
    private void NotifyNeuBellChanged()
    {
        if (_neuBellPublisher == null)
        {
            return;
        }

        var notification = _neuBellPublisher.NotifyChangedAsync(DesktopBridgeNeuBellProvider.ProviderIdValue);
        if (!notification.IsCompletedSuccessfully)
        {
            _ = notification.AsTask();
        }
    }

    /// <summary>
    /// Returns non-expired pending pairing requests for administrator display.
    /// </summary>
    /// <returns>A snapshot ordered by creation time.</returns>
    public IReadOnlyList<DesktopBridgePendingPairingView> GetPendingPairings()
    {
        lock (_gate)
        {
            CleanupExpiredLocked(DateTimeOffset.UtcNow);
            return _pendingPairings.Values
                .Where(x => x.Status == PairingStatus.Pending)
                .OrderBy(x => x.CreatedAt)
                .Select(x => new DesktopBridgePendingPairingView(
                    x.RequestId,
                    x.DeviceCode,
                    x.ClientName,
                    x.RemoteAddress,
                    x.CreatedAt,
                    x.ExpiresAt))
                .ToArray();
        }
    }

    /// <summary>
    /// Returns non-expired active sessions for administrator display.
    /// </summary>
    /// <returns>A snapshot ordered by approval time.</returns>
    public IReadOnlyList<DesktopBridgeSessionView> GetSessions()
    {
        lock (_gate)
        {
            CleanupExpiredLocked(DateTimeOffset.UtcNow);
            return _sessions.Values
                .OrderByDescending(x => x.ApprovedAt)
                .Select(x => new DesktopBridgeSessionView(
                    x.SessionId,
                    x.ClientName,
                    x.RemoteAddress,
                    x.ApprovedBy,
                    x.ApprovedAt,
                    x.ExpiresAt,
                    x.LastUsedAt))
                .ToArray();
        }
    }

    /// <summary>
    /// Checks whether a legacy or paired session token authorizes the caller.
    /// </summary>
    /// <param name="suppliedToken">The token supplied by the desktop client.</param>
    /// <returns><see langword="true"/> when the token is valid and unexpired.</returns>
    public bool IsAuthorized(string? suppliedToken)
    {
        return TryAuthorize(suppliedToken, out _);
    }

    /// <summary>
    /// Authorizes a token and returns the revocation token associated with a paired session.
    /// </summary>
    /// <param name="suppliedToken">The token supplied by the desktop client.</param>
    /// <param name="sessionRevoked">Receives a token canceled when the paired session is revoked or expires.</param>
    /// <returns><see langword="true"/> when authorization succeeds.</returns>
    public bool TryAuthorize(string? suppliedToken, out CancellationToken sessionRevoked)
    {
        sessionRevoked = CancellationToken.None;
        if (string.IsNullOrWhiteSpace(suppliedToken))
        {
            return false;
        }

        var now = DateTimeOffset.UtcNow;
        var suppliedHash = HashToken(suppliedToken);
        lock (_gate)
        {
            CleanupExpiredLocked(now);
            if (_legacyTokenHash is { Length: > 0 } &&
                CryptographicOperations.FixedTimeEquals(suppliedHash, _legacyTokenHash))
            {
                return true;
            }

            foreach (var session in _sessions.Values)
            {
                if (!CryptographicOperations.FixedTimeEquals(suppliedHash, session.TokenHash))
                {
                    continue;
                }

                session.LastUsedAt = now;
                sessionRevoked = session.RevocationSource.Token;
                return true;
            }

            return false;
        }
    }

    /// <summary>
    /// Removes expired pairing/session records while the store lock is held.
    /// </summary>
    /// <param name="now">The current UTC timestamp used for expiry comparison.</param>
    private void CleanupExpiredLocked(DateTimeOffset now)
    {
        foreach (var requestId in _pendingPairings
                     .Where(x => x.Value.ExpiresAt <= now)
                     .Select(x => x.Key)
                     .ToArray())
        {
            _pendingPairings.Remove(requestId);
        }

        foreach (var sessionId in _sessions
                     .Where(x => x.Value.ExpiresAt <= now)
                     .Select(x => x.Key)
                     .ToArray())
        {
            if (_sessions.Remove(sessionId, out var session))
            {
                session.RevocationSource.Cancel(throwOnFirstException: false);
            }
        }
    }

    /// <summary>
    /// Generates a unique human-readable device code while the store lock is held.
    /// </summary>
    /// <returns>A grouped device code using the configured alphabet.</returns>
    private string CreateUniqueDeviceCodeLocked()
    {
        Span<char> characters = stackalloc char[12];
        string code;
        do
        {
            for (var i = 0; i < characters.Length; i++)
            {
                characters[i] = DeviceCodeAlphabet[RandomNumberGenerator.GetInt32(DeviceCodeAlphabet.Length)];
            }

            code = $"{characters[..4]}-{characters[4..8]}-{characters[8..]}";
        }
        while (_pendingPairings.Values.Any(x => string.Equals(x.DeviceCode, code, StringComparison.Ordinal)));

        return code;
    }

    /// <summary>
    /// Creates a cryptographically random URL-safe pairing/session token.
    /// </summary>
    /// <returns>A base64url-encoded 32-byte token.</returns>
    private static string CreateToken() => WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));

    /// <summary>
    /// Hashes a token for constant-time storage and comparison.
    /// </summary>
    /// <param name="token">The token to hash.</param>
    /// <returns>The SHA-256 digest.</returns>
    private static byte[] HashToken(string token) => SHA256.HashData(Encoding.UTF8.GetBytes(token));

    /// <summary>
    /// Trims a user-facing value, applies a fallback, and enforces a maximum length.
    /// </summary>
    /// <param name="value">The supplied value.</param>
    /// <param name="fallback">The value used when input is blank.</param>
    /// <param name="maximumLength">The maximum retained length.</param>
    /// <returns>The normalized bounded value.</returns>
    private static string Normalize(string? value, string fallback, int maximumLength)
    {
        var normalized = string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
        return normalized.Length <= maximumLength ? normalized : normalized[..maximumLength];
    }

    private enum PairingStatus
    {
        Pending,
        Approved,
        Denied
    }

    private sealed class PendingPairing
    {
        /// <summary>
        /// Initializes one pending desktop pairing request.
        /// </summary>
        /// <param name="requestId">The pairing request identifier.</param>
        /// <param name="deviceCode">The human-readable device code.</param>
        /// <param name="clientName">The normalized client name.</param>
        /// <param name="remoteAddress">The originating remote address.</param>
        /// <param name="pollSecretHash">The hashed polling secret.</param>
        /// <param name="createdAt">The creation timestamp.</param>
        /// <param name="expiresAt">The expiration timestamp.</param>
        public PendingPairing(
            Guid requestId,
            string deviceCode,
            string clientName,
            string remoteAddress,
            byte[] pollSecretHash,
            DateTimeOffset createdAt,
            DateTimeOffset expiresAt)
        {
            RequestId = requestId;
            DeviceCode = deviceCode;
            ClientName = clientName;
            RemoteAddress = remoteAddress;
            PollSecretHash = pollSecretHash;
            CreatedAt = createdAt;
            ExpiresAt = expiresAt;
        }

        public Guid RequestId { get; }
        public string DeviceCode { get; }
        public string ClientName { get; }
        public string RemoteAddress { get; }
        public byte[] PollSecretHash { get; }
        public DateTimeOffset CreatedAt { get; }
        public DateTimeOffset ExpiresAt { get; }
        public PairingStatus Status { get; set; }
        public Guid? SessionId { get; set; }
        public string? SessionTokenDelivery { get; set; }
        public DateTimeOffset? SessionExpiresAt { get; set; }
    }

    private sealed class SessionCredential
    {
        /// <summary>
        /// Initializes an approved desktop session credential.
        /// </summary>
        /// <param name="sessionId">The session identifier.</param>
        /// <param name="clientName">The normalized client name.</param>
        /// <param name="remoteAddress">The originating remote address.</param>
        /// <param name="approvedBy">The administrator approval identity.</param>
        /// <param name="tokenHash">The session token digest.</param>
        /// <param name="approvedAt">The approval timestamp.</param>
        /// <param name="expiresAt">The expiration timestamp.</param>
        public SessionCredential(
            Guid sessionId,
            string clientName,
            string remoteAddress,
            string approvedBy,
            byte[] tokenHash,
            DateTimeOffset approvedAt,
            DateTimeOffset expiresAt)
        {
            SessionId = sessionId;
            ClientName = clientName;
            RemoteAddress = remoteAddress;
            ApprovedBy = approvedBy;
            TokenHash = tokenHash;
            ApprovedAt = approvedAt;
            ExpiresAt = expiresAt;
        }

        public Guid SessionId { get; }
        public string ClientName { get; }
        public string RemoteAddress { get; }
        public string ApprovedBy { get; }
        public byte[] TokenHash { get; }
        public DateTimeOffset ApprovedAt { get; }
        public DateTimeOffset ExpiresAt { get; }
        public DateTimeOffset? LastUsedAt { get; set; }
        public CancellationTokenSource RevocationSource { get; } = new();
    }
}

public sealed record DesktopBridgePairingPollResult(
    string Status,
    string? SessionToken = null,
    DateTimeOffset? SessionExpiresAt = null,
    string? Message = null)
{
    public static DesktopBridgePairingPollResult Invalid { get; } = new("invalid");
}

public sealed class DesktopBridgePairingRateLimitException : Exception
{
    /// <summary>
    /// Initializes the standard desktop pairing rate-limit exception.
    /// </summary>
    public DesktopBridgePairingRateLimitException()
        : base("Pairing requests are being sent too frequently. Try again later.")
    {
    }
}

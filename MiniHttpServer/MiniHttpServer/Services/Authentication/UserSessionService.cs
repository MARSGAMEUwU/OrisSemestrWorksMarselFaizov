using System.Collections.Concurrent;
using MiniHttpServer.Framework.Authentication;

namespace MiniHttpServer.Services.Authentication;

public sealed class UserSessionService : IUserSessionService
{
    private readonly Dictionary<string, SessionInfo> _sessions = new();
    public static readonly TimeSpan SiteLifetime = TimeSpan.FromHours(5);
    private readonly TimeSpan SessionLifetime;

    private readonly TimeProvider _clock;

    public UserSessionService() : this(TimeProvider.System) { }

    internal UserSessionService(TimeProvider clock, TimeSpan? lifetime = null) { _clock = clock; SessionLifetime = lifetime ?? TimeSpan.FromMinutes(30); }
    
    public string CreateSession(int userId)
    {
        string sessionId = Guid.NewGuid().ToString("N");
        var session = new SessionInfo(userId, _clock.GetUtcNow().Add(SessionLifetime));
        if (!_sessions.TryAdd(sessionId, session))
            throw new InvalidOperationException("Не удалось создать уникальный сеанс.");
        return sessionId;
    }

    /// <inheritdoc />
    public int? GetUserId(string? sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId) || !_sessions.TryGetValue(sessionId, out var session))
            return null;

        if (session.ExpiresAt <= _clock.GetUtcNow())
        {
            _sessions.Remove(sessionId, out _);
            return null;
        }
        return session.UserId;
    }

    /// <inheritdoc />
    public void RemoveSession(string? sessionId)
    {
        if (!string.IsNullOrWhiteSpace(sessionId))
            _sessions.Remove(sessionId, out _);
    }
}

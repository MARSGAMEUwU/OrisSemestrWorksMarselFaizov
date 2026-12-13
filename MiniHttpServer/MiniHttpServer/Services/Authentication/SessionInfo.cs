namespace MiniHttpServer.Services.Authentication;

internal sealed record SessionInfo(int UserId, DateTimeOffset ExpiresAt);

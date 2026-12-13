namespace MiniHttpServer.Framework.Authentication;

public interface IUserSessionService
{
    const string CookieName = "sessionId";

    /// <summary>
    /// вот дела
    /// </summary>
    /// <param name="userId"></param>
    /// <returns></returns>
    string CreateSession(int userId);
    int? GetUserId(string? sessionId);
    void RemoveSession(string? sessionId);
}
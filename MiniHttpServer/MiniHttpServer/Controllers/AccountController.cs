using MiniHttpServer.Framework;
using MiniHttpServer.Framework.Authentication;
using MiniHttpServer.Services.Authentication;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.Framework.Results;
using MiniHttpServer.Models;
using MiniHttpServer.Services.Data;
using Npgsql;

namespace MiniHttpServer.Controllers;

[Controller]
public sealed class AccountController : BaseController
{
    private static readonly PasswordHasher<Account> Hasher = new();
    // Формат адреса для обычного поля HTML type="email".
    private const string EmailPattern = @"\A[a-z0-9.!#$%&'*+/=?^_`{|}~-]+@[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?(?:\.[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?)*\z";
    private const string Fields = "u.id,u.name,u.nickname,u.email,u.editor_mod AS EditorMod,to_char(u.birth_date,'DD.MM.YYYY') AS BirthDate";
    internal static async Task<Account?> Find(int? id) =>
        (await BangDatabase.Query<Account>($"SELECT {Fields} FROM users u WHERE u.id=@id", ("id",id ?? 0))).SingleOrDefault();

    private Task<Account?> Current() => Find(CurrentUserId);

    [Post]
    public async Task<IHttpResult> Register(string name, string nickname, string email, string birthDate, string password)
    {
        name = name.Trim();
        email = email.Trim().ToLowerInvariant();
        nickname = nickname.Trim().ToLowerInvariant();
        if (name.Length is 0 or > 100 || !Regex.IsMatch(nickname, @"\A[a-z0-9_]{3,32}\z") ||
            email.Length > 255 || !Regex.IsMatch(email, EmailPattern) ||
            !DateOnly.TryParseExact(birthDate,"yyyy-MM-dd",out var date) || date.Year < 1900 ||
            date > DateOnly.FromDateTime(DateTime.Today) || password.Length is < 8 or > 128)
            return Json(new { Message = "Проверьте поля регистрации." }, HttpResponseStatus.BadRequest);

        var hash = Hasher.HashPassword(new Account(), password);
        const string sql = """
            WITH account AS (
              INSERT INTO users(name,nickname,email,birth_date)
              VALUES (@name,@nick,@email,@date) RETURNING id
            )
            INSERT INTO user_credentials(user_id,password_hash) SELECT id,@hash FROM account
            """;
        await using var connection = await BangDatabase.OpenAsync();
        await using var command = BangDatabase.Command(connection, sql, ("name",name), ("nick",nickname), ("email",email), ("date",date), ("hash",hash));
        try { await command.ExecuteNonQueryAsync(); }
        catch (PostgresException ex) when (ex.SqlState == "23505")
        { return Json(new { Message = "Этот ник или email уже занят." }, HttpResponseStatus.Conflict); }
        return Json(new { Success = true }, HttpResponseStatus.Created);
    }

    [Post]
    public async Task<IHttpResult> Login(string login, string password)
    {
        await using var connection = await BangDatabase.OpenAsync();
        await using var command = BangDatabase.Command(connection,
            $"SELECT {Fields},c.password_hash FROM users u JOIN user_credentials c ON c.user_id=u.id WHERE u.nickname=@login OR u.email=@login",
            ("login", login.Trim().ToLowerInvariant()));
        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync() || Hasher.VerifyHashedPassword(new Account(),(string)reader["password_hash"],password) == PasswordVerificationResult.Failed)
            return Json(new { Message = "Неверный логин или пароль." }, HttpResponseStatus.Unauthorized);
        var user = new Account
        {
            Id = (int)reader["id"],
            Name = (string)reader["name"],
            Nickname = (string)reader["nickname"],
            Email = (string)reader["email"],
            EditorMod = (bool)reader["EditorMod"],
            BirthDate = (string)reader["BirthDate"]
        };
        SessionService.RemoveSession(SessionId);
        Cookie(SessionService.CreateSession(user.Id), (int)UserSessionService.SiteLifetime.TotalSeconds);
        return Json(new { Success = true, User = user });
    }

    [Get, Authorize]
    public async Task<IHttpResult> Me() => Json(new { User = await Current() });

    [Get, Authorize]
    public async Task<IHttpResult> Profile() => await Current() is Account user
        ? Page("User/Account.html", user) : Html("Аккаунт отсутствует.", HttpResponseStatus.NotFound);

    [Post]
    public IHttpResult Logout()
    {
        SessionService.RemoveSession(SessionId);
        Cookie("",0);
        return Json(new { Success = true });
    }

    private void Cookie(string value, int seconds) => Context.Response.AppendHeader("Set-Cookie",
        $"{IUserSessionService.CookieName}={value}; Path=/; Max-Age={seconds}; HttpOnly; SameSite=Lax" + (Context.Request.IsSecureConnection ? "; Secure" : ""));
}

using System.Net.Sockets;
using MiniHttpServer.Controllers;
using MiniHttpServer.Framework.Handlers;
using MiniHttpServer.Services.Authentication;

namespace MiniHttpServer.Authentication.Tests;

[TestClass]
public class ControllerTests
{
    private readonly HttpListener listener = new();
    private readonly CookieContainer cookies = new();
    private readonly UserSessionService sessions = new();
    private HttpClient client = null!;
    private ControllersHandler handler = null!;

    [TestInitialize]
    public void Start()
    {
        using var port = new TcpListener(IPAddress.Loopback, 0);
        port.Start();
        var address = new Uri($"http://127.0.0.1:{((IPEndPoint)port.LocalEndpoint).Port}/");
        port.Stop();
        listener.Prefixes.Add(address.AbsoluteUri);
        listener.Start();
        client = new HttpClient(new HttpClientHandler { CookieContainer = cookies }) { BaseAddress = address };
        handler = new ControllersHandler(typeof(AccountController).Assembly, sessions);
        string settings = Path.Combine(AppContext.BaseDirectory, "settings.json");
        if (!File.Exists(settings))
            File.WriteAllText(settings, """{"Path":"connection"}""");
    }

    [TestCleanup]
    public void Stop()
    {
        client.Dispose();
        listener.Close();
    }

    private async Task<HttpResponseMessage> Send(string path, Dictionary<string, string>? form = null)
    {
        using var body = form == null ? null : new FormUrlEncodedContent(form);
        var pending = body == null ? client.GetAsync(path) : client.PostAsync(path, body);
        var context = await listener.GetContextAsync().WaitAsync(TimeSpan.FromSeconds(5));
        await handler.HandleAsync(context);
        return await pending;
    }

    [TestMethod]
    public async Task GuestCannotOpenProfile()
    {
        using var response = await Send("account/profile");
        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task LogoutRevokesSession()
    {
        string id = sessions.CreateSession(7);
        cookies.Add(client.BaseAddress!, new Cookie("sessionId", id, "/"));
        using var response = await Send("account/logout", new());
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.IsNull(sessions.GetUserId(id));
        Assert.IsNull(cookies.GetCookies(client.BaseAddress!)["sessionId"]);
    }
}
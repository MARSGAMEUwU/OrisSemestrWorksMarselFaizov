using MiniHttpServer.Framework.Authentication;
using MiniHttpServer.Framework.Results;
using MiniHttpServer.HtmlTemplating;

namespace MiniHttpServer.Framework.Controllers;

public abstract class BaseController
{
    protected HttpListenerContext Context { get; private set; } = null!;
    protected IUserSessionService SessionService { get; private set; } = null!;

    protected string? SessionId => Context.Request.Cookies[IUserSessionService.CookieName]?.Value;
    protected int? CurrentUserId => SessionService.GetUserId(SessionId);

    /// <summary>Передаёт контроллеру текущий запрос и общий сервис сеансов.</summary>
    public void Initialize(HttpListenerContext context, IUserSessionService sessionService)
    {
        Context = context;
        SessionService = sessionService;
    }

    protected IHttpResult Html(string html, HttpResponseStatus status = HttpResponseStatus.OK) => new HtmlResult(html, status);

    protected IHttpResult Json(object? data, HttpResponseStatus status = HttpResponseStatus.OK) => new JsonResult(data, status);

    protected IHttpResult Page(string templatePath, object dataModel) =>
        new PageResult(templatePath, dataModel, new HtmlTemplateRenderer());
}

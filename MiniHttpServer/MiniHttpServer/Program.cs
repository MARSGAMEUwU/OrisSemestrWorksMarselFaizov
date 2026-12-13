using MiniHttpServer.Services.Authentication;
using MiniHttpServer.Framework;
using MiniHttpServer.Framework.Handlers;

try
{
    var loggingHandler = new LoggingHandler();
    var staticFilesHandler = new StaticFilesHandler();
    var sessionService = new UserSessionService(TimeProvider.System, UserSessionService.SiteLifetime);
    var controllersHandler = new ControllersHandler(typeof(Program).Assembly, sessionService, typeof(MiniHttpServer.Controllers.AccountController), typeof(MiniHttpServer.Controllers.CardController));
    var notFoundHandler = new NotFoundHandler();
    loggingHandler.SetNext(staticFilesHandler);
    staticFilesHandler.SetNext(controllersHandler);
    controllersHandler.SetNext(notFoundHandler);

    HttpServer server = new(loggingHandler);
    Task listening = server.Start();
    while (true)
    {
        switch (Console.ReadLine())
        {
            case "stop":
                server.Stop();
                await listening;
                return;
            case null:
                return;
        }
    }
}
catch (Exception ex)
{
    Console.WriteLine($"Ошибка приложения: {ex.Message}");
    Environment.ExitCode = 1;
}

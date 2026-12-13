namespace MiniHttpServer.Framework.Handlers;

public class LoggingHandler : RequestHandler
{
    public override Task HandleAsync(HttpListenerContext context)
    {
        Console.WriteLine($"Получен запрос {context.Request.HttpMethod} -> {context.Request.Url?.AbsolutePath}");
        Console.WriteLine($"Получен запрос {context.Request.HttpMethod} -> {context.Request.Url}");
        return HandleNextAsync(context);
    }
}

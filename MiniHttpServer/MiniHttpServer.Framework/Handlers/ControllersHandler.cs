using System.Collections.Specialized;
using System.Globalization;
using System.Web;
using MiniHttpServer.Framework.Authentication;
using System.Reflection;
using System.Text;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.Framework.Results;
using MiniHttpServer.Framework.Configuration;

namespace MiniHttpServer.Framework.Handlers;

public class ControllersHandler(Assembly controllerAssembly, IUserSessionService sessionService, params Type[] applicationControllers) : RequestHandler
{
    private readonly IUserSessionService _sessionService = sessionService;

    public override async Task HandleAsync(HttpListenerContext context)
    {
        Type? verb = context.Request.HttpMethod switch
        {
            "GET" => typeof(GetAttribute),
            "POST" => typeof(PostAttribute),
            _ => null
        };

        string prefix = "/" + ConfigurationManager.Instance.Settings.Path.Trim('/') + "/";
        string path = context.Request.Url!.AbsolutePath;
        if (verb is null)
        {
            await HandleNextAsync(context);
            return;
        }

        string route = path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? path[prefix.Length..] : path.TrimStart('/');
        string[] parts = route.TrimEnd('/').Split('/');
        if (parts.Length != 2 || parts[0].Length == 0 || parts[1].Length == 0)
        {
            await HandleNextAsync(context);
            return;
        }

        Type? controller = (applicationControllers.Length == 0 ? controllerAssembly.GetTypes() : applicationControllers).FirstOrDefault(type =>
            type.IsSubclassOf(typeof(BaseController)) && !type.IsAbstract && !type.ContainsGenericParameters &&
            type.IsDefined(typeof(ControllerAttribute)) &&
            type.Name.Equals(parts[0] + "Controller", StringComparison.OrdinalIgnoreCase));

        MethodInfo? action = controller?.GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .FirstOrDefault(method => method.Name.Equals(parts[1], StringComparison.OrdinalIgnoreCase) &&
                method.IsDefined(verb) && !method.ContainsGenericParameters);

        if (controller is null || action is null)
        {
            await HandleNextAsync(context);
            return;
        }

        using HttpListenerResponse response = context.Response;
        response.Headers[HttpResponseHeader.Server] = "MiniHttpServer";
        response.ContentType = "text/plain; charset=utf-8";
        try
        {
            if (!IsAuthorized(context.Request.Cookies[IUserSessionService.CookieName]?.Value, controller, action))
            {
                response.StatusCode = (int)HttpResponseStatus.Unauthorized;
                response.ContentLength64 = 0;
                return;
            }

            if (!typeof(IHttpResult).IsAssignableFrom(action.ReturnType) && action.ReturnType != typeof(Task<IHttpResult>))
                throw new InvalidOperationException("Метод контроллера должен возвращать IHttpResult.");

            object?[] arguments = await ReadArgumentsAsync(context.Request, action);
            var instance = (BaseController)Activator.CreateInstance(controller)!;
            instance.Initialize(context, _sessionService);
            object? value = action.Invoke(instance, arguments);
            if (value is Task<IHttpResult> task)
                value = await task;
            if (value is not IHttpResult result)
                throw new InvalidOperationException("Метод контроллера вернул пустой результат.");

            await result.ExecuteAsync(response);
        }
        catch (TargetInvocationException ex) when (ex.InnerException is HttpRequestException { StatusCode: not null } error)
        {
            WriteError(response, (HttpResponseStatus)error.StatusCode.Value, error.Message);
        }
        catch (HttpRequestException ex) when (ex.StatusCode.HasValue)
        {
            WriteError(response, (HttpResponseStatus)ex.StatusCode.Value, ex.Message);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка контроллера: {ex.GetBaseException().Message}");
            try
            {
                response.StatusCode = (int)HttpResponseStatus.InternalServerError;
                response.ContentLength64 = 0;
            }
            catch (InvalidOperationException)
            {
                response.Abort();
            }
        }
    }

    internal bool IsAuthorized(string? sessionId, Type controllerType, MethodInfo method)
    {
        if (!controllerType.IsDefined(typeof(AuthorizeAttribute), true) &&
            !method.IsDefined(typeof(AuthorizeAttribute), true))
            return true;

        return _sessionService.GetUserId(sessionId).HasValue;
    }

    private static async Task<object?[]> ReadArgumentsAsync(HttpListenerRequest request, MethodInfo action)
    {
        var values = request.HttpMethod == "POST" ? new NameValueCollection() : request.QueryString;
        if (request.HttpMethod == "POST" && request.HasEntityBody)
        {
            string? mediaType = request.ContentType?.Split(';')[0].Trim();
            if (!string.Equals(mediaType, "application/x-www-form-urlencoded", StringComparison.OrdinalIgnoreCase))
            {
                throw new HttpRequestException("Ожидается форма application/x-www-form-urlencoded.", null, (System.Net.HttpStatusCode)HttpResponseStatus.BadRequest);
            }

            using var reader = new StreamReader(request.InputStream, request.ContentEncoding);
            string body = await reader.ReadToEndAsync();
            values = HttpUtility.ParseQueryString(body, request.ContentEncoding);
        }
        ParameterInfo[] parameters = action.GetParameters();
        object?[] arguments = new object?[parameters.Length];
        for (int i = 0; i < parameters.Length; i++)
        {
            ParameterInfo parameter = parameters[i];
            string? value = values[parameter.Name!];
            if (value is null && parameter.HasDefaultValue)
            {
                arguments[i] = parameter.DefaultValue;
                continue;
            }

            string? error = null;
            if (value is null)
                error = $"Отсутствует параметр {parameter.Name}.";
            else
            {
                try
                {
                    Type type = Nullable.GetUnderlyingType(parameter.ParameterType) ?? parameter.ParameterType;
                    arguments[i] = Convert.ChangeType(value, type, CultureInfo.InvariantCulture);
                }
                catch (Exception ex) when (ex is FormatException or OverflowException or InvalidCastException)
                {
                    error = $"Некорректное значение параметра {parameter.Name}.";
                }
            }

            if (error is not null)
            {
                throw new HttpRequestException(error, null, (System.Net.HttpStatusCode)HttpResponseStatus.BadRequest);
            }
        }
        return arguments;
    }   

    private static void WriteError(HttpListenerResponse response, HttpResponseStatus status, string message)
    {
        response.StatusCode = (int)status;
        byte[] content = Encoding.UTF8.GetBytes(message);
        response.ContentLength64 = content.Length;
        response.OutputStream.Write(content);
    }
}

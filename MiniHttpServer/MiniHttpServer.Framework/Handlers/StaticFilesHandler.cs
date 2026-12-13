using System.Text.RegularExpressions;
using MiniHttpServer.Framework.Configuration;
using MiniHttpServer.Framework.Content;

namespace MiniHttpServer.Framework.Handlers;

public class StaticFilesHandler : RequestHandler
{
    public override async Task HandleAsync(HttpListenerContext context)
    {
        FileStream? file;
        try
        {
            Uri url = context.Request.Url!;
            string cleanPath = Regex.Replace(url.AbsolutePath, "/+", "/").TrimEnd('/');
            string? path = FindFile(cleanPath, out bool isDirectory);
            string canonicalPath = isDirectory || cleanPath.Length == 0 ? cleanPath + "/" : cleanPath;
            string rawPath = context.Request.RawUrl?.Split('?', 2)[0] ?? url.AbsolutePath;
            if (canonicalPath != url.AbsolutePath || rawPath.Contains("//"))
            {
                using HttpListenerResponse redirect = context.Response;
                redirect.Headers[HttpResponseHeader.Server] = "MiniHttpServer";
                redirect.StatusCode = (int)HttpResponseStatus.TemporaryRedirect;
                redirect.RedirectLocation = canonicalPath + url.Query;
                redirect.ContentLength64 = 0;
                return;
            }
            file = path is null ? null : File.OpenRead(path);
        }
        catch (FileNotFoundException)
        {
            file = null;
        }
        catch (DirectoryNotFoundException)
        {
            file = null;
        }

        if (file is null)
        {
            await HandleNextAsync(context);
            return;
        }

        using (file)
        {
            using HttpListenerResponse response = context.Response;
            response.Headers[HttpResponseHeader.Server] = "MiniHttpServer";
            response.StatusCode = (int)HttpResponseStatus.OK;
            response.ContentType = MimeTypeProvider.GetMimeType(file.Name);
            response.ContentLength64 = file.Length;
            await file.CopyToAsync(response.OutputStream);
        }
    }

    private static string? FindFile(string urlPath, out bool isDirectory)
    {
        isDirectory = false;
        ServerSettings settings = ConfigurationManager.Instance.Settings;
        string urlPrefix = "/" + settings.Path.Trim('/') + "/";
        if (urlPath.Equals(urlPrefix.TrimEnd('/'), StringComparison.OrdinalIgnoreCase))
            urlPath += "/";
        if (!urlPath.StartsWith(urlPrefix, StringComparison.OrdinalIgnoreCase))
            return null;

        string currentPath = Path.GetFullPath(settings.StaticPath, AppContext.BaseDirectory);
        if (!IsAccessiblePath(currentPath))
            return null;
        
        string relativePath = urlPath[urlPrefix.Length..];
        foreach (string segment in relativePath.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            string name = Uri.UnescapeDataString(segment);
            if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || name.EndsWith('.') || name.EndsWith(' '))
                return null;

            currentPath = Path.Combine(currentPath, name);
            if (!IsAccessiblePath(currentPath))
                return null;
        }

        if (File.Exists(currentPath))
            return currentPath;

        string indexPath = Path.Combine(currentPath, "index.html");
        if (!File.Exists(indexPath) || !IsAccessiblePath(indexPath))
            return null;

        isDirectory = true;
        return indexPath;
    }

    private static bool IsAccessiblePath(string path)
    {
        if (!Path.Exists(path))
            return false;

        return !File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint);
    }
}

using MiniHttpServer.Framework;
using System.Data;
using MiniHttpServer.Framework.Results;
using MiniHttpServer.Framework.Content;

using MiniHttpServer.Services.Data;

namespace MiniHttpServer.Services.Cards;

internal sealed class CardImageResult(string slug, int? version) : IHttpResult
{
    public async Task ExecuteAsync(HttpListenerResponse response, CancellationToken cancellationToken = default)
    {
        await using var db = await BangDatabase.OpenAsync(cancellationToken);
        await using var command = BangDatabase.Command(db, """
            SELECT image_file,octet_length(image_bytes),image_bytes FROM cards
            WHERE slug=@slug AND (@v::int IS NULL OR version=@v) AND image_bytes IS NOT NULL
            """, ("slug",slug),("v",version));
        await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SequentialAccess,cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            response.StatusCode = (int)HttpResponseStatus.NotFound;
            response.ContentLength64 = 0;
            return;
        }
        response.ContentType = MimeTypeProvider.GetMimeType(reader.GetString(0));
        response.Headers["X-Content-Type-Options"] = "nosniff";
        response.ContentLength64 = reader.GetInt32(1);
        await using var content = reader.GetStream(2);
        await content.CopyToAsync(response.OutputStream,cancellationToken);
    }
}

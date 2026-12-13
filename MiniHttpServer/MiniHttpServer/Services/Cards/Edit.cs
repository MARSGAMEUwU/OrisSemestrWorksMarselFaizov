namespace MiniHttpServer.Services.Cards;

internal sealed record Edit(string Name, string Slug, int Copies, int CategoryId, int Version, string? FullDescriptionHtml, string? EffectsHtml, Attributes Details);

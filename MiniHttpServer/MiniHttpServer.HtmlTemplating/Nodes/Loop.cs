namespace MiniHttpServer.HtmlTemplating;

internal sealed record Loop(string Item, string Path, List<Node> Body) : Node;

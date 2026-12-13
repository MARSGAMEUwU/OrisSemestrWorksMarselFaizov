namespace MiniHttpServer.HtmlTemplating;

internal sealed record Condition(string Path, List<Node> Yes, List<Node> No) : Node;

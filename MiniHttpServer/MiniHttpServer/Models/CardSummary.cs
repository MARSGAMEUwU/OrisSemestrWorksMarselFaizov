namespace MiniHttpServer.Models;

public class CardSummary
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Slug { get; set; } = "";
    public int Copies { get; set; }
    public int Version { get; set; }
    public int CategoryId { get; set; }
    public bool HasImage { get; set; }
}

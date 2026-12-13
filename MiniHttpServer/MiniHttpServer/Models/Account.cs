namespace MiniHttpServer.Models;

public sealed class Account
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Nickname { get; set; } = "";
    public string Email { get; set; } = "";
    public bool EditorMod { get; set; }
    public string BirthDate { get; set; } = "";
}

using MiniHttpServer.HtmlTemplating;

namespace MiniHttpServer.Models;

public sealed class BangCard : CardSummary
{
    public string CategoryName { get; set; } = "";
    public string CategoryCode { get; set; } = "";
    public string? Kind { get; set; }
    public int? AttackRange { get; set; }
    public int? BaseHealth { get; set; }
    public string? VictoryCondition { get; set; }
    public bool RevealedAtStart { get; set; }
    public int? StartingHealthBonus { get; set; }
    public string Description { get; set; } = "";
    public string Effects { get; set; } = "";
    public SanitizedHtml FullDescriptionHtml => new(Description);
    public SanitizedHtml EffectsHtml => new(Effects);
    public bool IsWeapon => Kind == "weapon";
    public bool IsEquipment => Kind == "equipment";
    public bool IsRole => CategoryCode == "role";
    public bool IsCharacter => CategoryCode == "character";
    public string ImageUrl => $"/bang/card/image?slug={Uri.EscapeDataString(Slug)}&v={Version}";
    public string ViewUrl => "/bang/card/view?slug=" + Uri.EscapeDataString(Slug);
    public object EditorData() => new { Id, Name, Slug, Copies, Version, CategoryId, CategoryCode, ViewUrl,
        FullDescriptionHtml = FullDescriptionHtml.Value, EffectsHtml = EffectsHtml.Value,
        Image = HasImage ? new { Url = ImageUrl } : null,
        Details = new { Kind, AttackRange, BaseHealth, VictoryCondition, RevealedAtStart, StartingHealthBonus } };
}

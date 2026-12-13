using Ganss.Xss;

namespace MiniHttpServer.HtmlTemplating;

/// <summary>Очищенный фрагмент HTML для вставки в шаблон.</summary>
public sealed class SanitizedHtml
{
    private static readonly HtmlSanitizer Cleaner = CreateCleaner();
    /// <summary>Разметка после фильтрации тегов и атрибутов.</summary>
    public string Value { get; }
    /// <summary>Очищает исходную разметку.</summary>
    public SanitizedHtml(string text) => Value = Cleaner.Sanitize(text);

    private static HtmlSanitizer CreateCleaner()
    {
        var cleaner = new HtmlSanitizer();
        cleaner.AllowedTags.IntersectWith("p br strong b em i u s h2 h3 h4 ul ol li blockquote hr span a".Split());
        cleaner.AllowedAttributes.IntersectWith(["href", "title"]);
        return cleaner;
    }
}

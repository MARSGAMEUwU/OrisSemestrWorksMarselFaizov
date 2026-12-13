using MiniHttpServer.Framework;
using System.Text.Json;
using MiniHttpServer.HtmlTemplating;
using MiniHttpServer.Models;
using Npgsql;

using MiniHttpServer.Services.Data;

namespace MiniHttpServer.Services.Cards;

internal static class CardStore
{
    private const string Fields = "c.id,c.name,c.slug,c.copies,c.version,c.category_id AS CategoryId,c.image_file IS NOT NULL AS HasImage";
    public static Task<IReadOnlyList<CardSummary>> List(string search, int? category) =>
        BangDatabase.Query<CardSummary>($"SELECT {Fields} FROM cards c WHERE strpos(lower(c.name),lower(@search))>0 AND (@category::int IS NULL OR c.category_id=@category) ORDER BY c.id",
            ("search",search), ("category",category));

    public static async Task<BangCard?> Find(int? id = null, string? slug = null)
    {
        const string joins = """
            ,k.name AS CategoryName,k.code AS CategoryCode,b.kind,b.attack_range AS AttackRange,
            h.base_health AS BaseHealth,r.victory_condition AS VictoryCondition,r.revealed_at_start AS RevealedAtStart,
            r.starting_health_bonus AS StartingHealthBonus,coalesce(c.full_description_html,'') AS Description,
            coalesce(c.effects_html,'') AS Effects
            FROM cards c JOIN card_categories k ON k.id=c.category_id
            LEFT JOIN blue_card_details b ON b.card_id=c.id LEFT JOIN character_details h ON h.card_id=c.id
            LEFT JOIN role_details r ON r.card_id=c.id
            """;
        return (await BangDatabase.Query<BangCard>("SELECT " + Fields + joins +
            " WHERE c.id=@id OR c.slug=@slug", ("id",id), ("slug",slug))).SingleOrDefault();
    }

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static async Task<int> Save(int? id, string payload, string? imageBase64)
    {
        var card = JsonSerializer.Deserialize<Edit>(payload,Options);
        if (card == null || string.IsNullOrWhiteSpace(card.Name) || card.Details == null || card.Copies < 0 ||
            string.IsNullOrWhiteSpace(card.Slug))
            throw new FormatException();
        byte[]? image = imageBase64 == null ? null : Convert.FromBase64String(imageBase64);
        string? filename = image == null ? null : ImageName(image);
        await using var db = await BangDatabase.OpenAsync();
        await using var tx = await db.BeginTransactionAsync();
        await using var category = BangDatabase.Command(db,"SELECT code FROM card_categories WHERE id=@category",("category",card.CategoryId));
        string code = await category.ExecuteScalarAsync() as string ?? throw new FormatException();
        const string insert = """
            INSERT INTO cards(name,slug,category_id,copies,full_description_html,effects_html,image_bytes,image_file)
            VALUES(@name,@slug,@category,@copies,@description,@effects,@bytes,@file) RETURNING id
            """;
        const string update = """
            UPDATE cards SET name=@name,category_id=@category,copies=@copies,full_description_html=@description,
            effects_html=@effects,image_bytes=coalesce(@bytes,image_bytes),image_file=coalesce(@file,image_file),
            version=version+1,updated_at=now() WHERE id=@id AND version=@version RETURNING id
            """;
        await using var save = BangDatabase.Command(db,id.HasValue ? update : insert, ("id",id),("version",card.Version),
            ("name",card.Name.Trim()),("slug",card.Slug),("category",card.CategoryId),("copies",card.Copies),
            ("description",new SanitizedHtml(card.FullDescriptionHtml ?? "").Value),("effects",new SanitizedHtml(card.EffectsHtml ?? "").Value),
            ("bytes",image),("file",filename));
        int key = await save.ExecuteScalarAsync() as int? ?? throw new HttpRequestException("Перечитайте карту перед сохранением.",null,(System.Net.HttpStatusCode)HttpResponseStatus.Conflict);
        if (id.HasValue)
        {
            await using var clear = BangDatabase.Command(db,"DELETE FROM blue_card_details WHERE card_id=@id; DELETE FROM character_details WHERE card_id=@id; DELETE FROM role_details WHERE card_id=@id",("id",key));
            await clear.ExecuteNonQueryAsync();
        }
        var detail = card.Details;
        string? sql = code switch {
            "blue" => "INSERT INTO blue_card_details(card_id,kind,attack_range) VALUES(@id,@kind,@range)",
            "character" => "INSERT INTO character_details(card_id,base_health) VALUES(@id,@health)",
            "role" => "INSERT INTO role_details(card_id,victory_condition,revealed_at_start,starting_health_bonus) VALUES(@id,@win,@show,@bonus)",
            _ => null
        };
        if (sql != null)
        {
            await using var write = BangDatabase.Command(db,sql,("id",key),("kind",detail.Kind),("range",detail.AttackRange),("health",detail.BaseHealth),
                ("win",detail.VictoryCondition),("show",detail.RevealedAtStart),("bonus",detail.StartingHealthBonus));
            await write.ExecuteNonQueryAsync();
        }
        await tx.CommitAsync();
        return key;
    }

    private static string ImageName(byte[] bytes)
    {
        if (bytes.Length is < 12 or > 2097152) throw new FormatException();
        if (bytes.AsSpan(0,4).SequenceEqual("RIFF"u8) && bytes.AsSpan(8,4).SequenceEqual("WEBP"u8)) return "image.webp";
        if (bytes.AsSpan(0,8).SequenceEqual(new byte[] {137,80,78,71,13,10,26,10})) return "image.png";
        if (bytes[0]==255 && bytes[1]==216 && bytes[2]==255) return "image.jpg";
        throw new FormatException();
    }

    public static async Task<bool> Delete(int id)
    {
        await using var db = await BangDatabase.OpenAsync();
        await using var command = BangDatabase.Command(db,"DELETE FROM cards WHERE id=@id",("id",id));
        return await command.ExecuteNonQueryAsync() == 1;
    }
}

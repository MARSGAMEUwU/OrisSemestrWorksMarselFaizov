using MiniHttpServer.Framework;
using System.Text.Json;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.Framework.Results;
using MiniHttpServer.Models;
using MiniHttpServer.ORM;
using MiniHttpServer.Services.Cards;
using MiniHttpServer.Services.Data;
using Npgsql;

namespace MiniHttpServer.Controllers;

[Controller]
public sealed class CardController : BaseController
{
    [Get]
    public async Task<IHttpResult> Categories() =>
        Json(await new OrmContext(BangDatabase.ConnectionString).GetAllAsync<CardCategory>("card_categories"));

    [Get]
    public async Task<IHttpResult> List(string search = "", int? categoryId = null) =>
        Json(await CardStore.List(search,categoryId));

    [Get]
    public async Task<IHttpResult> View(string slug) =>
        await CardStore.Find(slug:slug) is BangCard card ? Page("Card/card.html",card) : Missing();

    [Get]
    public IHttpResult Image(string slug, int? v = null) => new CardImageResult(slug,v);

    [Get, Authorize]
    public Task<IHttpResult> Get(int id) => WithEditorAccess(async () => await CardStore.Find(id) is BangCard card
        ? Json(new { Card = card.EditorData() }) : Missing());

    [Post, Authorize]
    public Task<IHttpResult> Create(string payload, string? imageBase64 = null) => Save(null,payload,imageBase64);

    [Post, Authorize]
    public Task<IHttpResult> Update(int id, string payload, string? imageBase64 = null) => Save(id,payload,imageBase64);

    [Post, Authorize]
    public Task<IHttpResult> Delete(int id) => WithEditorAccess(async () => await CardStore.Delete(id)
        ? Json(new { Success = true }) : Missing());

    private Task<IHttpResult> Save(int? id, string payload, string? image) => WithEditorAccess(async () =>
    {
        try
        {
            int key = await CardStore.Save(id,payload,image);
            var card = await CardStore.Find(key);
            return card == null ? Missing() : Json(new { Card = card.EditorData() }, id.HasValue ? HttpResponseStatus.OK : HttpResponseStatus.Created);
        }
        catch (PostgresException ex) when (ex.SqlState == "23505")
        { return Json(new { Message = "Такой адрес карты уже занят." }, HttpResponseStatus.Conflict); }
        catch (HttpRequestException ex) when (ex.StatusCode == (System.Net.HttpStatusCode)HttpResponseStatus.Conflict)
        { return Json(new { Code = "version_conflict", ex.Message }, HttpResponseStatus.Conflict); }
        catch (Exception ex) when (ex is FormatException or JsonException || ex is PostgresException { SqlState: "23514" or "23502" or "22001" })
        { return Json(new { Message = "Проверьте поля и изображение карты." }, HttpResponseStatus.BadRequest); }
    });

    private async Task<IHttpResult> WithEditorAccess(Func<Task<IHttpResult>> action)
    {
        return (await AccountController.Find(CurrentUserId))?.EditorMod == true ? await action()
            : Json(new { Message = "Требуется доступ к редактору карт." }, HttpResponseStatus.Forbidden);
    }

    private IHttpResult Missing() => Json(new { Message = "Карта не найдена." }, HttpResponseStatus.NotFound);
}

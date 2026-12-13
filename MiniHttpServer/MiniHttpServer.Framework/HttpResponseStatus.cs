namespace MiniHttpServer.Framework;

public enum HttpResponseStatus
{
    OK = 200,
    Created = 201,
    NoContent = 204,
    ResetContent = 205,
    NotModified = 304,
    TemporaryRedirect = 307,
    BadRequest = 400,
    Unauthorized = 401,
    Forbidden = 403,
    NotFound = 404,
    Conflict = 409,
    InternalServerError = 500
}
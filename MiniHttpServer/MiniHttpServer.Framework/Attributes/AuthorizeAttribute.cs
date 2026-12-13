namespace MiniHttpServer.Framework.Attributes;

/// <summary>Разрешает доступ к контроллеру или методу только при действующем сеансе.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class AuthorizeAttribute : Attribute
{
}

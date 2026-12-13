using MiniHttpServer.Framework.Attributes;

namespace MiniHttpServer.Authentication.Tests;

[Authorize]
internal class ProtectedController
{
    public void Index() { }
}

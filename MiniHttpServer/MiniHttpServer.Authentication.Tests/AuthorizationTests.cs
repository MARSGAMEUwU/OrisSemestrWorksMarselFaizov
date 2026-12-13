using MiniHttpServer.Controllers;
using MiniHttpServer.Framework.Handlers;
using MiniHttpServer.Services.Authentication;

namespace MiniHttpServer.Authentication.Tests;

[TestClass]
public class AuthorizationTests
{
    [TestMethod]
    [DataRow(typeof(CardController), nameof(CardController.List), false, true)]
    [DataRow(typeof(AccountController), nameof(AccountController.Profile), false, false)]
    [DataRow(typeof(AccountController), nameof(AccountController.Profile), true, true)]
    [DataRow(typeof(ProtectedController), nameof(ProtectedController.Index), false, false)]
    [DataRow(typeof(ProtectedController), nameof(ProtectedController.Index), true, true)]
    public void ChecksAccess(Type controller, string action, bool loggedIn, bool expected)
    {
        // Arrange
        var sessions = new UserSessionService();
        var handler = new ControllersHandler(controller.Assembly, sessions);
        string? id = loggedIn ? sessions.CreateSession(7) : null;
        var method = controller.GetMethod(action)!;

        // Act
        bool allowed = handler.IsAuthorized(id, controller, method);

        // Assert
        Assert.AreEqual(expected, allowed);
    }
}

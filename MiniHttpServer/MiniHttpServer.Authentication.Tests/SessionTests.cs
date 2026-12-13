using MiniHttpServer.Services.Authentication;

[assembly: DoNotParallelize]

namespace MiniHttpServer.Authentication.Tests;

[TestClass]
public class SessionTests
{
    [TestMethod]
    public void SessionsAreIndependent()
    {
        // Arrange
        var service = new UserSessionService();

        // Act
        string first = service.CreateSession(7);
        string second = service.CreateSession(7);
        service.RemoveSession(first);

        // Assert
        Assert.AreNotEqual(first, second);
        Assert.IsNull(service.GetUserId(first));
        Assert.AreEqual(7, service.GetUserId(second));
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(" ")]
    [DataRow("unknown")]
    public void MissingSessionReturnsNull(string? id)
    {
        // Arrange
        var service = new UserSessionService();

        // Act
        service.RemoveSession(id);
        var user = service.GetUserId(id);

        // Assert
        Assert.IsNull(user);
    }

    [TestMethod]
    public void SessionExpiresAfterThirtyMinutes()
    {
        // Arrange
        var clock = new TestClock();
        var service = new UserSessionService(clock);
        string id = service.CreateSession(7);

        // Act
        clock.Now = clock.Now.AddMinutes(30).AddTicks(-1);
        var before = service.GetUserId(id);
        clock.Now = clock.Now.AddTicks(1);
        var after = service.GetUserId(id);

        // Assert
        Assert.AreEqual(7, before);
        Assert.IsNull(after);
    }
}

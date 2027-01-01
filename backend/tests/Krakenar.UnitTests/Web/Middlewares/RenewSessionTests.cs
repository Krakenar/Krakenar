using Krakenar.Contracts;
using Krakenar.Contracts.Sessions;
using Krakenar.Web.Settings;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Krakenar.Web.Middlewares;

[Trait(Traits.Category, Categories.Unit)]
public class RenewSessionTests
{
  [Fact(DisplayName = "RenewSession: it should forward HttpContext.RequestAborted to the session service.")]
  public async Task Given_RequestAborted_When_Invoke_Then_CancellationTokenForwarded()
  {
    const string refreshToken = "refresh-token";
    using CancellationTokenSource cts = new();
    Mock<ISessionService> sessionService = new();
    SessionDto session = new() { Id = Guid.NewGuid(), IsActive = true };
    sessionService
      .Setup(x => x.RenewAsync(It.IsAny<RenewSessionPayload>(), It.Is<IRequestOptions>(options => options.CancellationToken == cts.Token)))
      .ReturnsAsync(session);

    DefaultHttpContext context = CreateRenewalContext(refreshToken);
    context.RequestAborted = cts.Token;
    bool nextCalled = false;
    RenewSession middleware = new(_ =>
    {
      nextCalled = true;
      return Task.CompletedTask;
    });

    await middleware.InvokeAsync(context, sessionService.Object);

    Assert.True(nextCalled);
    sessionService.Verify(
      x => x.RenewAsync(It.Is<RenewSessionPayload>(payload => payload.RefreshToken == refreshToken), It.Is<IRequestOptions>(options => options.CancellationToken == cts.Token)),
      Times.Once);
    sessionService.Verify(
      x => x.RenewAsync(It.IsAny<RenewSessionPayload>(), It.Is<IRequestOptions>(options => options.CancellationToken == CancellationToken.None)),
      Times.Never);
  }

  [Fact(DisplayName = "RenewSession: it should skip renewal when no refresh token cookie is present.")]
  public async Task Given_NoRefreshToken_When_Invoke_Then_SessionServiceNotCalled()
  {
    Mock<ISessionService> sessionService = new();
    DefaultHttpContext context = CreateRenewalContext(refreshToken: null);
    RenewSession middleware = new(_ => Task.CompletedTask);

    await middleware.InvokeAsync(context, sessionService.Object);

    sessionService.Verify(x => x.RenewAsync(It.IsAny<RenewSessionPayload>(), It.IsAny<IRequestOptions?>()), Times.Never);
  }

  private static DefaultHttpContext CreateRenewalContext(string? refreshToken)
  {
    DefaultHttpContext context = new();
    context.Session = new MemorySession();
    if (refreshToken is not null)
    {
      context.Request.Headers.Cookie = $"{Cookies.RefreshToken}={refreshToken}";
    }

    ServiceCollection services = new();
    services.AddSingleton(new CookiesSettings());
    context.RequestServices = services.BuildServiceProvider();
    context.Response.Body = new MemoryStream();
    return context;
  }

  private sealed class MemorySession : ISession
  {
    private readonly Dictionary<string, byte[]> _store = [];

    public bool IsAvailable => true;
    public string Id { get; } = Guid.NewGuid().ToString();
    public IEnumerable<string> Keys => _store.Keys;

    public void Clear() => _store.Clear();
    public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    public void Remove(string key) => _store.Remove(key);
    public void Set(string key, byte[] value) => _store[key] = value;
    public bool TryGetValue(string key, out byte[] value) => _store.TryGetValue(key, out value!);
  }
}

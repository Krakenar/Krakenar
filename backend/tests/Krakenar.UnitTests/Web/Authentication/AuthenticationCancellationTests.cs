using Krakenar.Contracts;
using Krakenar.Contracts.ApiKeys;
using Krakenar.Contracts.Sessions;
using Krakenar.Contracts.Users;
using Krakenar.Web.Authentication;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using System.Text.Encodings.Web;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.Unit)]
public class AuthenticationCancellationTests
{
  [Fact(DisplayName = "Bearer: it should forward HttpContext.RequestAborted to the open authentication service.")]
  public async Task Given_RequestAborted_When_AuthenticateBearer_Then_CancellationTokenForwarded()
  {
    const string accessToken = "access-token";
    using CancellationTokenSource cts = new();
    Mock<IOpenAuthenticationService> openAuthentication = new();
    openAuthentication.Setup(x => x.GetUserAsync(accessToken, cts.Token)).ReturnsAsync(new UserDto { Id = Guid.NewGuid() });

    BearerAuthenticationHandler handler = new(
      openAuthentication.Object,
      CreateOptionsMonitor(new BearerAuthenticationOptions()),
      NullLoggerFactory.Instance,
      UrlEncoder.Default);
    DefaultHttpContext context = CreateContext(cts.Token);
    context.Request.Headers.Authorization = $"{Schemes.Bearer} {accessToken}";

    AuthenticateResult result = await AuthenticateAsync(handler, Schemes.Bearer, context);

    Assert.True(result.Succeeded);
    openAuthentication.Verify(x => x.GetUserAsync(accessToken, cts.Token), Times.Once);
    openAuthentication.Verify(x => x.GetUserAsync(accessToken, CancellationToken.None), Times.Never);
  }

  [Fact(DisplayName = "Session: it should forward HttpContext.RequestAborted to the session service.")]
  public async Task Given_RequestAborted_When_AuthenticateSession_Then_CancellationTokenForwarded()
  {
    Guid sessionId = Guid.NewGuid();
    using CancellationTokenSource cts = new();
    Mock<ISessionService> sessionService = new();
    SessionDto session = new()
    {
      Id = sessionId,
      IsActive = true,
      User = new UserDto { Id = Guid.NewGuid() }
    };
    sessionService
      .Setup(x => x.ReadAsync(sessionId, It.Is<IRequestOptions>(options => options.CancellationToken == cts.Token)))
      .ReturnsAsync(session);

    SessionAuthenticationHandler handler = new(
      sessionService.Object,
      CreateOptionsMonitor(new SessionAuthenticationOptions()),
      NullLoggerFactory.Instance,
      UrlEncoder.Default);
    DefaultHttpContext context = CreateContext(cts.Token);
    context.Session = new MemorySession();
    context.Session.Set("SessionId", sessionId.ToByteArray());

    AuthenticateResult result = await AuthenticateAsync(handler, Schemes.Session, context);

    Assert.True(result.Succeeded);
    sessionService.Verify(
      x => x.ReadAsync(sessionId, It.Is<IRequestOptions>(options => options.CancellationToken == cts.Token)),
      Times.Once);
  }

  [Fact(DisplayName = "Basic: it should forward HttpContext.RequestAborted to the user service.")]
  public async Task Given_RequestAborted_When_AuthenticateBasic_Then_CancellationTokenForwarded()
  {
    using CancellationTokenSource cts = new();
    Mock<IUserService> userService = new();
    userService
      .Setup(x => x.AuthenticateAsync(It.Is<AuthenticateUserPayload>(payload => payload.Username == "admin" && payload.Password == "secret"), It.Is<IRequestOptions>(options => options.CancellationToken == cts.Token)))
      .ReturnsAsync(new UserDto { Id = Guid.NewGuid() });

    BasicAuthenticationHandler handler = new(
      userService.Object,
      CreateOptionsMonitor(new BasicAuthenticationOptions()),
      NullLoggerFactory.Instance,
      UrlEncoder.Default);
    DefaultHttpContext context = CreateContext(cts.Token);
    context.Request.Headers.Authorization = $"{Schemes.Basic} {Convert.ToBase64String(Encoding.UTF8.GetBytes("admin:secret"))}";

    AuthenticateResult result = await AuthenticateAsync(handler, Schemes.Basic, context);

    Assert.True(result.Succeeded);
    userService.Verify(
      x => x.AuthenticateAsync(It.IsAny<AuthenticateUserPayload>(), It.Is<IRequestOptions>(options => options.CancellationToken == cts.Token)),
      Times.Once);
  }

  [Fact(DisplayName = "ApiKey: it should forward HttpContext.RequestAborted to the API key service.")]
  public async Task Given_RequestAborted_When_AuthenticateApiKey_Then_CancellationTokenForwarded()
  {
    const string xApiKey = "KK.abc.def";
    using CancellationTokenSource cts = new();
    Mock<IApiKeyService> apiKeyService = new();
    apiKeyService
      .Setup(x => x.AuthenticateAsync(It.Is<AuthenticateApiKeyPayload>(payload => payload.XApiKey == xApiKey), It.Is<IRequestOptions>(options => options.CancellationToken == cts.Token)))
      .ReturnsAsync(new ApiKeyDto { Id = Guid.NewGuid() });

    ApiKeyAuthenticationHandler handler = new(
      apiKeyService.Object,
      CreateOptionsMonitor(new ApiKeyAuthenticationOptions()),
      NullLoggerFactory.Instance,
      UrlEncoder.Default);
    DefaultHttpContext context = CreateContext(cts.Token);
    context.Request.Headers.Authorization = $"{Schemes.Bearer} {xApiKey}";

    AuthenticateResult result = await AuthenticateAsync(handler, Schemes.ApiKey, context);

    Assert.True(result.Succeeded);
    apiKeyService.Verify(
      x => x.AuthenticateAsync(It.IsAny<AuthenticateApiKeyPayload>(), It.Is<IRequestOptions>(options => options.CancellationToken == cts.Token)),
      Times.Once);
  }

  private static DefaultHttpContext CreateContext(CancellationToken requestAborted)
  {
    return new DefaultHttpContext
    {
      RequestAborted = requestAborted
    };
  }

  private static StaticOptionsMonitor<TOptions> CreateOptionsMonitor<TOptions>(TOptions options)
    where TOptions : class, new()
    => new(options);

  private static async Task<AuthenticateResult> AuthenticateAsync(IAuthenticationHandler handler, string schemeName, HttpContext context)
  {
    AuthenticationScheme scheme = new(schemeName, schemeName, handler.GetType());
    await handler.InitializeAsync(scheme, context);
    return await handler.AuthenticateAsync();
  }

  private sealed class StaticOptionsMonitor<TOptions> : IOptionsMonitor<TOptions>
    where TOptions : class, new()
  {
    public StaticOptionsMonitor(TOptions currentValue)
    {
      CurrentValue = currentValue;
    }

    public TOptions CurrentValue { get; }

    public TOptions Get(string? name) => CurrentValue;

    public IDisposable? OnChange(Action<TOptions, string?> listener) => null;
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

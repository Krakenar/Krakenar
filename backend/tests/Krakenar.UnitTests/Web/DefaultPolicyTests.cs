using Krakenar.Contracts.ApiKeys;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Users;
using Krakenar.Web.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.Unit)]
public class DefaultPolicyTests
{
  [Fact(DisplayName = "DefaultPolicy: it should allow exactly one global user.")]
  public async Task Given_GlobalUser_When_Authorize_Then_Succeeded()
  {
    DefaultHttpContext context = new();
    context.SetUser(new UserDto { Id = Guid.NewGuid() });

    Assert.True(await AuthorizeAsync(context, authenticated: true));
  }

  [Fact(DisplayName = "DefaultPolicy: it should allow exactly one global API key.")]
  public async Task Given_GlobalApiKey_When_Authorize_Then_Succeeded()
  {
    DefaultHttpContext context = new();
    context.SetApiKey(new ApiKeyDto { Id = Guid.NewGuid() });

    Assert.True(await AuthorizeAsync(context, authenticated: true));
  }

  [Fact(DisplayName = "DefaultPolicy: it should deny the system actor.")]
  public async Task Given_NoPrincipal_When_Authorize_Then_Failed()
  {
    Assert.False(await AuthorizeAsync(new DefaultHttpContext(), authenticated: false));
  }

  [Fact(DisplayName = "DefaultPolicy: it should deny an authenticated caller that is neither a user nor an API key.")]
  public async Task Given_AuthenticatedWithoutPrincipal_When_Authorize_Then_Failed()
  {
    Assert.False(await AuthorizeAsync(new DefaultHttpContext(), authenticated: true));
  }

  [Fact(DisplayName = "DefaultPolicy: it should deny a user and an API key together.")]
  public async Task Given_UserAndApiKey_When_Authorize_Then_Failed()
  {
    DefaultHttpContext context = new();
    context.SetUser(new UserDto { Id = Guid.NewGuid() });
    context.SetApiKey(new ApiKeyDto { Id = Guid.NewGuid() });

    Assert.False(await AuthorizeAsync(context, authenticated: true));
  }

  [Fact(DisplayName = "DefaultPolicy: it should deny a realm user.")]
  public async Task Given_RealmUser_When_Authorize_Then_Failed()
  {
    DefaultHttpContext context = new();
    context.SetUser(new UserDto { Id = Guid.NewGuid(), Realm = Realm() });

    Assert.False(await AuthorizeAsync(context, authenticated: true));
  }

  [Fact(DisplayName = "DefaultPolicy: it should deny a realm API key.")]
  public async Task Given_RealmApiKey_When_Authorize_Then_Failed()
  {
    DefaultHttpContext context = new();
    context.SetApiKey(new ApiKeyDto { Id = Guid.NewGuid(), Realm = Realm() });

    Assert.False(await AuthorizeAsync(context, authenticated: true));
  }

  [Fact(DisplayName = "DefaultPolicy: it should deny a global user that is not authenticated.")]
  public async Task Given_GlobalUserWithoutAuthentication_When_Authorize_Then_Failed()
  {
    DefaultHttpContext context = new();
    context.SetUser(new UserDto { Id = Guid.NewGuid() });

    Assert.False(await AuthorizeAsync(context, authenticated: false));
  }

  private static async Task<bool> AuthorizeAsync(HttpContext httpContext, bool authenticated)
  {
    using ServiceProvider provider = CreateProvider();
    AuthorizationPolicy policy = provider.GetRequiredService<IOptions<AuthorizationOptions>>().Value.DefaultPolicy;
    IAuthorizationService authorization = provider.GetRequiredService<IAuthorizationService>();
    ClaimsIdentity identity = authenticated
      ? new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "principal")], authenticationType: "Test")
      : new ClaimsIdentity();
    AuthorizationResult result = await authorization.AuthorizeAsync(new ClaimsPrincipal(identity), httpContext, policy);
    return result.Succeeded;
  }

  private static ServiceProvider CreateProvider()
  {
    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["Tokens:SigningKey"] = "0123456789abcdef0123456789abcdef",
        ["ForwardedHeaders:ForwardLimit"] = "1",
        ["Hsts:IsEnabled"] = "true",
        ["Hsts:MaxAge"] = "30.00:00:00",
        ["RateLimiting:Enabled"] = "true",
        ["RateLimiting:Global:PermitLimit"] = "100",
        ["RateLimiting:Global:Window"] = "1",
        ["RateLimiting:Authentication:PermitLimit"] = "10",
        ["RateLimiting:Authentication:Window"] = "60",
        ["RateLimiting:Messaging:PermitLimit"] = "20",
        ["RateLimiting:Messaging:Window"] = "60",
        ["RateLimiting:Password:PermitLimit"] = "5",
        ["RateLimiting:Password:Window"] = "60",
        ["RequestTimeouts:DefaultSeconds"] = "30"
      })
      .Build();
    ServiceCollection services = new();
    services.AddSingleton(configuration);
    services.AddLogging();
    services.AddKrakenarWeb(configuration);
    return services.BuildServiceProvider();
  }

  private static RealmDto Realm() => new()
  {
    Id = Guid.NewGuid(),
    UniqueSlug = "tenant"
  };
}

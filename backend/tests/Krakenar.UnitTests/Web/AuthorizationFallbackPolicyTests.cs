using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.Unit)]
public class AuthorizationFallbackPolicyTests
{
  [Fact(DisplayName = "AddKrakenarWeb: it should require an authenticated global principal when no authorization metadata is present.")]
  public void Given_Configuration_When_AddKrakenarWeb_Then_FallbackPolicyRequiresAuthenticatedGlobalPrincipal()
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

    using ServiceProvider provider = services.BuildServiceProvider();
    AuthorizationOptions options = provider.GetRequiredService<IOptions<AuthorizationOptions>>().Value;
    Assert.NotNull(options.FallbackPolicy);
    Assert.Contains(options.FallbackPolicy.Requirements, requirement => requirement is DenyAnonymousAuthorizationRequirement);
    Assert.Contains(options.FallbackPolicy.Requirements, requirement => requirement is AssertionRequirement);
    Assert.NotNull(options.DefaultPolicy);
    Assert.Same(options.DefaultPolicy, options.FallbackPolicy);
    Assert.Contains(options.DefaultPolicy.Requirements, requirement => requirement is DenyAnonymousAuthorizationRequirement);
    Assert.Contains(options.DefaultPolicy.Requirements, requirement => requirement is AssertionRequirement);
  }
}

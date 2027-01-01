using Krakenar.Contracts.ApiKeys;
using Krakenar.Contracts.Users;
using Krakenar.Web.Extensions;
using Krakenar.Web.Settings;
using Microsoft.AspNetCore.Http;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.Unit)]
public class RateLimitingPartitionTests
{
  [Fact(DisplayName = "GetActorPartitionKey: it should prefer the subject.")]
  public void Given_SubjectAndPrincipal_When_GetActorPartitionKey_Then_Subject()
  {
    DefaultHttpContext context = new();
    Guid subjectId = Guid.NewGuid();
    context.SetSubject(new UserDto { Id = subjectId });
    context.SetUser(new UserDto { Id = Guid.NewGuid() });
    context.Connection.RemoteIpAddress = IPAddress.Loopback;

    Assert.Equal($"subject:{subjectId}", RateLimitingSettings.GetActorPartitionKey(context));
  }

  [Fact(DisplayName = "GetActorPartitionKey: it should use the authenticated principal when no subject is present.")]
  public void Given_ApiKeyPrincipal_When_GetActorPartitionKey_Then_Principal()
  {
    DefaultHttpContext context = new();
    Guid apiKeyId = Guid.NewGuid();
    context.SetApiKey(new ApiKeyDto { Id = apiKeyId });
    context.Connection.RemoteIpAddress = IPAddress.Loopback;

    Assert.Equal($"principal:{apiKeyId}", RateLimitingSettings.GetActorPartitionKey(context));
  }

  [Fact(DisplayName = "GetActorPartitionKey: it should fall back to the remote IP address.")]
  public void Given_AnonymousCaller_When_GetActorPartitionKey_Then_RemoteIpAddress()
  {
    DefaultHttpContext context = new();
    context.Connection.RemoteIpAddress = IPAddress.Parse("203.0.113.10");

    Assert.Equal("ip:203.0.113.10", RateLimitingSettings.GetActorPartitionKey(context));
  }
}

using Krakenar.Contracts;
using Krakenar.Host.Models.Account;

namespace Krakenar.Host;

[Collection(nameof(TransportSecurityHostCollection))]
[Trait(Traits.Category, Categories.EndToEnd)]
public class TransportSecurityE2ETests : E2ETests
{
  private readonly TransportSecurityHostFixture _transportSecurityHost;

  public TransportSecurityE2ETests(TransportSecurityHostFixture transportSecurityHost) : base()
  {
    _transportSecurityHost = transportSecurityHost;
  }

  [Fact(DisplayName = "HSTS should be omitted when it is disabled.")]
  public async Task Given_HstsDisabled_When_HttpsApi_Then_HstsHeaderAbsent()
  {
    using HttpClient httpClient = AlternateHost.CreateClient(_transportSecurityHost.Host.HttpsBaseAddress);
    using HttpRequestMessage request = new(HttpMethod.Get, new Uri("/api", UriKind.Relative));
    request.Headers.Host = "krakenar.example";

    using HttpResponseMessage response = await httpClient.SendAsync(request);
    response.EnsureSuccessStatusCode();
    Assert.False(response.Headers.Contains("Strict-Transport-Security"));
  }

  [Fact(DisplayName = "Refresh cookies should honour configured HttpOnly and Secure flags.")]
  public async Task Given_RelaxedRefreshCookie_When_SignIn_Then_ConfiguredFlags()
  {
    Assert.NotNull(KrakenarSettings.Basic);

    using HttpClient httpClient = AlternateHost.CreateClient(_transportSecurityHost.Host.HttpsBaseAddress);
    using HttpRequestMessage request = new(HttpMethod.Post, new Uri("/api/sign/in", UriKind.Relative));
    request.Content = JsonContent.Create(
      new SignInAccountPayload(KrakenarSettings.Basic.Username.Trim(), KrakenarSettings.Basic.Password.Trim()),
      mediaType: null,
      SerializerOptions);

    using HttpResponseMessage response = await httpClient.SendAsync(request);
    response.EnsureSuccessStatusCode();
    Assert.True(response.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? cookies));

    string refreshToken = Assert.Single(cookies, value => value.StartsWith("refresh_token=", StringComparison.Ordinal));
    Assert.DoesNotContain("httponly", refreshToken, StringComparison.OrdinalIgnoreCase);
    Assert.DoesNotContain("secure", refreshToken, StringComparison.OrdinalIgnoreCase);

    string session = Assert.Single(cookies, value => value.StartsWith(".AspNetCore.Session=", StringComparison.Ordinal));
    Assert.Contains("httponly", session, StringComparison.OrdinalIgnoreCase);
    Assert.Contains("secure", session, StringComparison.OrdinalIgnoreCase);
  }

  [Fact(DisplayName = "Configured known proxies should keep loopback forwarded headers trusted.")]
  public async Task Given_AdditionalKnownProxy_When_ForwardedProtoHttps_Then_Served()
  {
    using HttpClient httpClient = AlternateHost.CreateClient(_transportSecurityHost.Host.HttpBaseAddress, allowAutoRedirect: false);
    using HttpRequestMessage request = new(HttpMethod.Get, new Uri("/api", UriKind.Relative));
    request.Headers.TryAddWithoutValidation("X-Forwarded-Proto", "https");

    using HttpResponseMessage response = await httpClient.SendAsync(request);
    response.EnsureSuccessStatusCode();
    Assert.Null(response.Headers.Location);
  }
}

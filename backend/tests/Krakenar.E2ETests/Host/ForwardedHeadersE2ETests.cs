using Krakenar.Contracts;
using Krakenar.Contracts.Sessions;
using Krakenar.Host.Models.Account;

namespace Krakenar.Host;

[Collection(nameof(AlternateHostCollection))]
[Trait(Traits.Category, Categories.EndToEnd)]
public class ForwardedHeadersE2ETests : E2ETests
{
  private readonly AlternateHostFixture _alternateHost;

  public ForwardedHeadersE2ETests(AlternateHostFixture alternateHost) : base()
  {
    _alternateHost = alternateHost;
  }

  [Fact(DisplayName = "X-Forwarded-Proto HTTPS should skip the HTTP redirection.")]
  public async Task Given_ForwardedProtoHttps_When_HttpApi_Then_Served()
  {
    using HttpClient httpClient = _alternateHost.Host.CreateClient(_alternateHost.Host.HttpBaseAddress, allowAutoRedirect: false);
    Uri requestUri = new("/api", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
    request.Headers.TryAddWithoutValidation("X-Forwarded-Proto", "https");

    using HttpResponseMessage response = await httpClient.SendAsync(request);
    response.EnsureSuccessStatusCode();
    Assert.Null(response.Headers.Location);
  }

  [Fact(DisplayName = "X-Forwarded-For should set the session IP address.")]
  public async Task Given_ForwardedFor_When_SignIn_Then_SessionIpAddress()
  {
    Assert.NotNull(KrakenarSettings.Basic);

    using HttpClient httpClient = _alternateHost.Host.CreateClient(_alternateHost.Host.HttpsBaseAddress);
    Uri signInUri = new("/api/sign/in", UriKind.Relative);
    using HttpRequestMessage signInRequest = new(HttpMethod.Post, signInUri);
    signInRequest.Headers.TryAddWithoutValidation("X-Forwarded-For", "203.0.113.10");
    signInRequest.Content = JsonContent.Create(
      new SignInAccountPayload(KrakenarSettings.Basic.Username.Trim(), KrakenarSettings.Basic.Password.Trim()),
      mediaType: null,
      SerializerOptions);

    using HttpResponseMessage signInResponse = await httpClient.SendAsync(signInRequest);
    signInResponse.EnsureSuccessStatusCode();
    CurrentUser? currentUser = await signInResponse.Content.ReadFromJsonAsync<CurrentUser>(SerializerOptions);
    Assert.NotNull(currentUser);

    Uri sessionUri = new($"/api/sessions/{currentUser.SessionId}", UriKind.Relative);
    using HttpRequestMessage sessionRequest = new(HttpMethod.Get, sessionUri);
    sessionRequest.Headers.Authorization = new AuthenticationHeaderValue(Schemes.Basic, KrakenarSettings.Basic.Encode());

    using HttpResponseMessage sessionResponse = await httpClient.SendAsync(sessionRequest);
    sessionResponse.EnsureSuccessStatusCode();
    SessionDto? session = await sessionResponse.Content.ReadFromJsonAsync<SessionDto>(SerializerOptions);
    Assert.NotNull(session);
    Assert.Equal("203.0.113.10", session.CustomAttributes["IpAddress"]);
  }
}

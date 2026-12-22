using System.Net;
using Krakenar.Contracts;

namespace Krakenar.Client;

[Trait(Traits.Category, Categories.Unit)]
public class ClientExtensionsTests
{
  [Fact(DisplayName = "Apply: it should set the base address and authentication headers from settings.")]
  public void Given_FullSettings_When_ApplyToClient_Then_BaseAddressAndHeaders()
  {
    using HttpClient client = new();
    KrakenarSettings settings = new()
    {
      BaseUrl = "  https://krakenar.test/  ",
      Basic = new Credentials("  ada  ", "  secret  "),
      Realm = "  acme  ",
      Subject = "  admin  "
    };

    client.Apply(settings);

    Assert.Equal(new Uri("https://krakenar.test/"), client.BaseAddress);
    Assert.Equal(Schemes.Basic, client.DefaultRequestHeaders.Authorization?.Scheme);
    Assert.Equal(new Credentials("  ada  ", "  secret  ").Encode(), client.DefaultRequestHeaders.Authorization?.Parameter);
    Assert.Equal("acme", Assert.Single(client.DefaultRequestHeaders.GetValues(Headers.Realm)));
    Assert.Equal("admin", Assert.Single(client.DefaultRequestHeaders.GetValues(Headers.Subject)));
  }

  [Fact(DisplayName = "Apply: it should prefer bearer authentication when settings also contain basic credentials.")]
  public void Given_BasicAndBearer_When_ApplyToClient_Then_BearerAuthorization()
  {
    using HttpClient client = new();
    KrakenarSettings settings = new()
    {
      Basic = new Credentials("ada", "secret"),
      Bearer = "  token  "
    };

    client.Apply(settings);

    Assert.Equal(Schemes.Bearer, client.DefaultRequestHeaders.Authorization?.Scheme);
    Assert.Equal("token", client.DefaultRequestHeaders.Authorization?.Parameter);
  }

  [Fact(DisplayName = "Apply: it should add the API key header from settings.")]
  public void Given_ApiKey_When_ApplyToClient_Then_ApiKeyHeader()
  {
    using HttpClient client = new();

    client.Apply(new KrakenarSettings { ApiKey = "  key  " });

    Assert.Equal("key", Assert.Single(client.DefaultRequestHeaders.GetValues(Headers.ApiKey)));
    Assert.Null(client.DefaultRequestHeaders.Authorization);
  }

  [Theory(DisplayName = "Apply: it should ignore missing or white-space client settings.")]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_BlankSettings_When_ApplyToClient_Then_Unchanged(string? value)
  {
    using HttpClient client = new();
    KrakenarSettings settings = new()
    {
      BaseUrl = value,
      ApiKey = value,
      Bearer = value,
      Realm = value,
      Subject = value
    };

    client.Apply(settings);

    Assert.Null(client.BaseAddress);
    Assert.Null(client.DefaultRequestHeaders.Authorization);
    Assert.False(client.DefaultRequestHeaders.Contains(Headers.ApiKey));
    Assert.False(client.DefaultRequestHeaders.Contains(Headers.Realm));
    Assert.False(client.DefaultRequestHeaders.Contains(Headers.Subject));
  }

  [Fact(DisplayName = "Apply: it should throw when the base URL is not an absolute URI.")]
  public void Given_RelativeBaseUrl_When_ApplyToClient_Then_UriFormatException()
  {
    using HttpClient client = new();

    Assert.Throws<UriFormatException>(() => client.Apply(new KrakenarSettings { BaseUrl = "/api" }));
  }

  [Fact(DisplayName = "Apply: it should copy request authentication, realm and subject headers.")]
  public void Given_FullOptions_When_ApplyToRequest_Then_Headers()
  {
    using HttpRequestMessage request = new(HttpMethod.Get, "/api/realms");
    RequestOptions options = new()
    {
      ApiKey = "  key  ",
      Realm = "  acme  ",
      Subject = "  admin  "
    };

    request.Apply(options);

    Assert.Equal("key", Assert.Single(request.Headers.GetValues(Headers.ApiKey)));
    Assert.Equal("acme", Assert.Single(request.Headers.GetValues(Headers.Realm)));
    Assert.Equal("admin", Assert.Single(request.Headers.GetValues(Headers.Subject)));
  }

  [Fact(DisplayName = "Apply: it should set basic authorization on the request.")]
  public void Given_BasicOptions_When_ApplyToRequest_Then_BasicAuthorization()
  {
    using HttpRequestMessage request = new(HttpMethod.Get, "/api/realms");
    Credentials credentials = new("ada", "secret");

    request.Apply(new RequestOptions { Basic = credentials });

    Assert.Equal(Schemes.Basic, request.Headers.Authorization?.Scheme);
    Assert.Equal(credentials.Encode(), request.Headers.Authorization?.Parameter);
  }

  [Fact(DisplayName = "Apply: it should overwrite basic authorization with bearer on the request.")]
  public void Given_BasicAndBearerOptions_When_ApplyToRequest_Then_BearerAuthorization()
  {
    using HttpRequestMessage request = new(HttpMethod.Get, "/api/realms");

    request.Apply(new RequestOptions
    {
      Basic = new Credentials("ada", "secret"),
      Bearer = "  token  "
    });

    Assert.Equal(Schemes.Bearer, request.Headers.Authorization?.Scheme);
    Assert.Equal("token", request.Headers.Authorization?.Parameter);
  }

  [Theory(DisplayName = "Apply: it should ignore missing or white-space request options.")]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_BlankOptions_When_ApplyToRequest_Then_Unchanged(string? value)
  {
    using HttpRequestMessage request = new(HttpMethod.Get, "/api/realms");

    request.Apply(new RequestOptions
    {
      ApiKey = value,
      Bearer = value,
      Realm = value,
      Subject = value
    });

    Assert.Null(request.Headers.Authorization);
    Assert.False(request.Headers.Contains(Headers.ApiKey));
    Assert.False(request.Headers.Contains(Headers.Realm));
    Assert.False(request.Headers.Contains(Headers.Subject));
  }
}

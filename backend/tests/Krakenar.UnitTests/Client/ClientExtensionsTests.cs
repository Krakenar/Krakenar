using System.Net;
using FluentValidation;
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

  [Fact(DisplayName = "Apply: it should reject settings that specify more than one authentication method.")]
  public void Given_BasicAndBearer_When_ApplyToClient_Then_ValidationException()
  {
    using HttpClient client = new();
    KrakenarSettings settings = new()
    {
      Basic = new Credentials("ada", "secret"),
      Bearer = "  token  "
    };

    ValidationException exception = Assert.Throws<ValidationException>(() => client.Apply(settings));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "AuthenticationMethodValidator");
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

  [Theory(DisplayName = "Apply: it should ignore a missing or white-space bearer token.")]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_BlankBearer_When_ApplyToClient_Then_Unchanged(string? value)
  {
    using HttpClient client = new();

    client.Apply(new KrakenarSettings { Bearer = value });

    Assert.Null(client.DefaultRequestHeaders.Authorization);
  }

  [Theory(DisplayName = "Apply: it should reject a base URL that is not an absolute HTTP URL.")]
  [InlineData("/api")]
  [InlineData("file:///api")]
  [InlineData("krakenar.test")]
  public void Given_InvalidBaseUrl_When_ApplyToClient_Then_ValidationException(string baseUrl)
  {
    using HttpClient client = new();

    ValidationException exception = Assert.Throws<ValidationException>(() => client.Apply(new KrakenarSettings { BaseUrl = baseUrl }));

    Assert.Contains(exception.Errors, error => error.PropertyName == "BaseUrl" && error.ErrorCode == "UrlValidator");
  }

  [Fact(DisplayName = "Apply: it should reject settings with blank basic credentials.")]
  public void Given_BlankBasicSettings_When_ApplyToClient_Then_ValidationException()
  {
    using HttpClient client = new();

    ValidationException exception = Assert.Throws<ValidationException>(
      () => client.Apply(new KrakenarSettings { Basic = new Credentials(" ", "secret") }));

    Assert.Contains(exception.Errors, error => error.PropertyName.Contains("Username") && error.ErrorCode == "NotEmptyValidator");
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

  [Fact(DisplayName = "Apply: it should reject request options that specify more than one authentication method.")]
  public void Given_BasicAndBearerOptions_When_ApplyToRequest_Then_ValidationException()
  {
    using HttpRequestMessage request = new(HttpMethod.Get, "/api/realms");

    ValidationException exception = Assert.Throws<ValidationException>(() => request.Apply(new RequestOptions
    {
      Basic = new Credentials("ada", "secret"),
      Bearer = "  token  "
    }));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "AuthenticationMethodValidator");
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
      Realm = value,
      Subject = value
    });

    Assert.Null(request.Headers.Authorization);
    Assert.False(request.Headers.Contains(Headers.ApiKey));
    Assert.False(request.Headers.Contains(Headers.Realm));
    Assert.False(request.Headers.Contains(Headers.Subject));
  }

  [Theory(DisplayName = "Apply: it should ignore a missing or white-space bearer token on the request.")]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_BlankBearerOptions_When_ApplyToRequest_Then_Unchanged(string? value)
  {
    using HttpRequestMessage request = new(HttpMethod.Get, "/api/realms");

    request.Apply(new RequestOptions { Bearer = value });

    Assert.Null(request.Headers.Authorization);
  }

  [Fact(DisplayName = "Apply: it should reject request options with blank basic credentials.")]
  public void Given_BlankBasicOptions_When_ApplyToRequest_Then_ValidationException()
  {
    using HttpRequestMessage request = new(HttpMethod.Get, "/api/realms");

    ValidationException exception = Assert.Throws<ValidationException>(
      () => request.Apply(new RequestOptions { Basic = new Credentials(" ", "") }));

    Assert.Contains(exception.Errors, error => error.PropertyName == "Basic.Username" && error.ErrorCode == "NotEmptyValidator");
    Assert.Contains(exception.Errors, error => error.PropertyName == "Basic.Password" && error.ErrorCode == "NotEmptyValidator");
  }
}

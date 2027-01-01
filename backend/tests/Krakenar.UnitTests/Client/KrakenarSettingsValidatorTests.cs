using FluentValidation;
using Krakenar.Contracts;
using Microsoft.Extensions.Configuration;

namespace Krakenar.Client;

[Collection(nameof(KrakenarSettingsCollection))]
[Trait(Traits.Category, Categories.Unit)]
public class KrakenarSettingsValidatorTests : IDisposable
{
  private readonly EnvironmentVariableScope _environment = new();

  [Fact(DisplayName = "Validate: it should accept settings with no base URL or authentication.")]
  public void Given_EmptySettings_When_Validate_Then_Valid()
  {
    KrakenarSettings settings = new();

    settings.Validate();

    Assert.Null(settings.BaseUrl);
    Assert.Null(settings.ApiKey);
    Assert.Null(settings.Basic);
    Assert.Null(settings.Bearer);
  }

  [Fact(DisplayName = "Initialize: it should accept settings with no base URL or authentication.")]
  public void Given_EmptySettings_When_Initialize_Then_Valid()
  {
    KrakenarSettings settings = KrakenarSettings.Initialize(BuildConfiguration([]));

    Assert.Null(settings.BaseUrl);
    Assert.Null(settings.ApiKey);
    Assert.Null(settings.Basic);
    Assert.Null(settings.Bearer);
  }

  [Theory(DisplayName = "Validate: it should skip base URL validation when the value is missing or white-space.")]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_BlankBaseUrl_When_Validate_Then_Valid(string? baseUrl)
  {
    KrakenarSettings settings = new() { BaseUrl = baseUrl };

    settings.Validate();

    Assert.Equal(baseUrl, settings.BaseUrl);
  }

  [Theory(DisplayName = "Initialize: it should skip base URL validation when the value is missing or white-space.")]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_BlankBaseUrl_When_Initialize_Then_Valid(string? baseUrl)
  {
    KrakenarSettings settings = KrakenarSettings.Initialize(BuildConfiguration(new Dictionary<string, string?>
    {
      ["Krakenar:BaseUrl"] = baseUrl
    }));

    Assert.Equal(baseUrl, settings.BaseUrl);
  }

  [Theory(DisplayName = "Initialize: it should accept an absolute HTTP or HTTPS base URL.")]
  [InlineData("http://krakenar.test")]
  [InlineData("https://krakenar.test")]
  [InlineData("HTTPS://krakenar.test/api")]
  [InlineData("https://krakenar.test:8443/v3?realm=acme")]
  [InlineData("  https://krakenar.test")]
  public void Given_HttpBaseUrl_When_Initialize_Then_Valid(string baseUrl)
  {
    KrakenarSettings settings = KrakenarSettings.Initialize(BuildConfiguration(new Dictionary<string, string?>
    {
      ["Krakenar:BaseUrl"] = baseUrl
    }));

    Assert.Equal(baseUrl, settings.BaseUrl);
  }

  [Theory(DisplayName = "Validate: it should reject a base URL that is not an absolute HTTP URL.")]
  [InlineData("/api")]
  [InlineData("ftp://krakenar.test/file")]
  public void Given_InvalidBaseUrl_When_Validate_Then_UrlValidator(string baseUrl)
  {
    KrakenarSettings settings = new() { BaseUrl = baseUrl };

    ValidationException exception = Assert.Throws<ValidationException>(settings.Validate);

    Assert.Contains(exception.Errors, error => error.PropertyName == "BaseUrl" && error.ErrorCode == "UrlValidator");
  }

  [Theory(DisplayName = "Initialize: it should reject a base URL that is not an absolute HTTP URL.")]
  [InlineData("/api")]
  [InlineData("krakenar.test")]
  [InlineData("ftp://krakenar.test/file")]
  [InlineData("file:///api")]
  [InlineData("http://[")]
  public void Given_InvalidBaseUrl_When_Initialize_Then_UrlValidator(string baseUrl)
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => KrakenarSettings.Initialize(BuildConfiguration(new Dictionary<string, string?>
    {
      ["Krakenar:BaseUrl"] = baseUrl
    })));

    Assert.Contains(exception.Errors, error => error.PropertyName == "BaseUrl" && error.ErrorCode == "UrlValidator");
    Assert.Contains(exception.Errors, error => error.ErrorMessage.Contains("http, https"));
  }

  [Fact(DisplayName = "Initialize: it should reject an invalid base URL from the environment.")]
  public void Given_InvalidEnvironmentBaseUrl_When_Initialize_Then_UrlValidator()
  {
    EnvironmentVariableScope.Set("KRAKENAR_BASE_URL", "/api");

    ValidationException exception = Assert.Throws<ValidationException>(() => KrakenarSettings.Initialize());

    Assert.Contains(exception.Errors, error => error.PropertyName == "BaseUrl" && error.ErrorCode == "UrlValidator");
  }

  [Theory(DisplayName = "Initialize: it should accept a single authentication method.")]
  [InlineData("apiKey")]
  [InlineData("basic")]
  [InlineData("bearer")]
  public void Given_SingleAuthenticationMethod_When_Initialize_Then_Valid(string method)
  {
    Dictionary<string, string?> values = method switch
    {
      "apiKey" => new() { ["Krakenar:ApiKey"] = "key" },
      "basic" => new()
      {
        ["Krakenar:Basic:Username"] = "ada",
        ["Krakenar:Basic:Password"] = "secret"
      },
      _ => new() { ["Krakenar:Bearer"] = "token" }
    };

    KrakenarSettings settings = KrakenarSettings.Initialize(BuildConfiguration(values));

    Assert.Equal(method == "apiKey" ? "key" : null, settings.ApiKey);
    Assert.Equal(method == "bearer" ? "token" : null, settings.Bearer);
    if (method == "basic")
    {
      Assert.NotNull(settings.Basic);
      Assert.Equal("ada", settings.Basic.Username);
      Assert.Equal("secret", settings.Basic.Password);
    }
    else
    {
      Assert.Null(settings.Basic);
    }
  }

  [Fact(DisplayName = "Validate: it should reject more than one authentication method.")]
  public void Given_MultipleAuthenticationMethods_When_Validate_Then_AuthenticationMethodValidator()
  {
    KrakenarSettings settings = new()
    {
      ApiKey = "key",
      Bearer = "token"
    };

    ValidationException exception = Assert.Throws<ValidationException>(settings.Validate);

    Assert.Contains(exception.Errors, error => error.ErrorCode == "AuthenticationMethodValidator");
  }

  [Theory(DisplayName = "Initialize: it should reject more than one authentication method.")]
  [InlineData("key", null, "token")]
  [InlineData("key", "basic", null)]
  [InlineData(null, "basic", "token")]
  [InlineData("key", "basic", "token")]
  public void Given_MultipleAuthenticationMethods_When_Initialize_Then_AuthenticationMethodValidator(string? apiKey, string? basic, string? bearer)
  {
    Dictionary<string, string?> values = [];
    if (apiKey is not null)
    {
      values["Krakenar:ApiKey"] = apiKey;
    }
    if (basic is not null)
    {
      values["Krakenar:Basic:Username"] = "ada";
      values["Krakenar:Basic:Password"] = "secret";
    }
    if (bearer is not null)
    {
      values["Krakenar:Bearer"] = bearer;
    }

    ValidationException exception = Assert.Throws<ValidationException>(() => KrakenarSettings.Initialize(BuildConfiguration(values)));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "AuthenticationMethodValidator");
    Assert.Contains(exception.Errors, error => error.ErrorMessage == "Only one authentication method may be specified.");
  }

  [Theory(DisplayName = "Initialize: it should treat an empty or white-space API key or bearer token as a specified authentication method.")]
  [InlineData("", "token")]
  [InlineData("   ", "token")]
  [InlineData("key", "")]
  [InlineData("key", "   ")]
  public void Given_BlankAuthenticationValue_When_Initialize_Then_AuthenticationMethodValidator(string apiKey, string bearer)
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => KrakenarSettings.Initialize(BuildConfiguration(new Dictionary<string, string?>
    {
      ["Krakenar:ApiKey"] = apiKey,
      ["Krakenar:Bearer"] = bearer
    })));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "AuthenticationMethodValidator");
  }

  [Theory(DisplayName = "Initialize: it should reject blank basic credentials.")]
  [InlineData("", "secret", "Username")]
  [InlineData("   ", "secret", "Username")]
  [InlineData("ada", "", "Password")]
  [InlineData("ada", "   ", "Password")]
  public void Given_BlankBasicCredentials_When_Initialize_Then_NotEmptyValidator(string username, string password, string propertyName)
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => KrakenarSettings.Initialize(BuildConfiguration(new Dictionary<string, string?>
    {
      ["Krakenar:Basic:Username"] = username,
      ["Krakenar:Basic:Password"] = password
    })));

    Assert.Contains(exception.Errors, error => error.PropertyName.Contains(propertyName) && error.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "Initialize: it should reject basic credentials when both username and password are blank.")]
  public void Given_BlankBasicUsernameAndPassword_When_Initialize_Then_BothCredentialErrors()
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => KrakenarSettings.Initialize(BuildConfiguration(new Dictionary<string, string?>
    {
      ["Krakenar:Basic:Username"] = " ",
      ["Krakenar:Basic:Password"] = ""
    })));

    Assert.Contains(exception.Errors, error => error.PropertyName.Contains("Username") && error.ErrorCode == "NotEmptyValidator");
    Assert.Contains(exception.Errors, error => error.PropertyName.Contains("Password") && error.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "Initialize: it should report both an invalid base URL and multiple authentication methods.")]
  public void Given_InvalidBaseUrlAndMultipleAuthenticationMethods_When_Initialize_Then_BothErrors()
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => KrakenarSettings.Initialize(BuildConfiguration(new Dictionary<string, string?>
    {
      ["Krakenar:BaseUrl"] = "/api",
      ["Krakenar:ApiKey"] = "key",
      ["Krakenar:Bearer"] = "token"
    })));

    Assert.Contains(exception.Errors, error => error.PropertyName == "BaseUrl" && error.ErrorCode == "UrlValidator");
    Assert.Contains(exception.Errors, error => error.ErrorCode == "AuthenticationMethodValidator");
  }

  public void Dispose()
  {
    _environment.Dispose();
    GC.SuppressFinalize(this);
  }

  private static IConfiguration BuildConfiguration(Dictionary<string, string?> values)
    => new ConfigurationBuilder().AddInMemoryCollection(values).Build();
}

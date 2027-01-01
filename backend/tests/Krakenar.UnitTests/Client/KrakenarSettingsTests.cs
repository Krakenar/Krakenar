using FluentValidation;
using Krakenar.Contracts;
using Microsoft.Extensions.Configuration;

namespace Krakenar.Client;

[Collection(nameof(KrakenarSettingsCollection))]
[Trait(Traits.Category, Categories.Unit)]
public class KrakenarSettingsTests : IDisposable
{
  private readonly EnvironmentVariableScope _environment = new();

  [Fact(DisplayName = "Initialize: it should return empty settings when no configuration or environment is provided.")]
  public void Given_NoConfiguration_When_Initialize_Then_EmptySettings()
  {
    KrakenarSettings settings = KrakenarSettings.Initialize();

    Assert.Null(settings.BaseUrl);
    Assert.Null(settings.ApiKey);
    Assert.Null(settings.Basic);
    Assert.Null(settings.Bearer);
    Assert.Null(settings.Realm);
    Assert.Null(settings.Subject);
  }

  [Fact(DisplayName = "Initialize: it should bind the Krakenar configuration section.")]
  public void Given_Configuration_When_Initialize_Then_Bound()
  {
    IConfiguration configuration = BuildConfiguration(new Dictionary<string, string?>
    {
      ["Krakenar:BaseUrl"] = "https://krakenar.test",
      ["Krakenar:ApiKey"] = "config-key",
      ["Krakenar:Realm"] = "acme",
      ["Krakenar:Subject"] = "admin"
    });

    KrakenarSettings settings = KrakenarSettings.Initialize(configuration);

    Assert.Equal("https://krakenar.test", settings.BaseUrl);
    Assert.Equal("config-key", settings.ApiKey);
    Assert.Equal("acme", settings.Realm);
    Assert.Equal("admin", settings.Subject);
    Assert.Null(settings.Basic);
    Assert.Null(settings.Bearer);
  }

  [Fact(DisplayName = "Initialize: it should bind basic credentials from configuration.")]
  public void Given_BasicConfiguration_When_Initialize_Then_CredentialsBound()
  {
    IConfiguration configuration = BuildConfiguration(new Dictionary<string, string?>
    {
      ["Krakenar:Basic:Username"] = "  ada  ",
      ["Krakenar:Basic:Password"] = "  secret  "
    });

    KrakenarSettings settings = KrakenarSettings.Initialize(configuration);

    Assert.NotNull(settings.Basic);
    Assert.Equal("ada", settings.Basic.Username);
    Assert.Equal("secret", settings.Basic.Password);
  }

  [Fact(DisplayName = "Initialize: it should let environment variables override configuration.")]
  public void Given_EnvironmentOverrides_When_Initialize_Then_EnvironmentWins()
  {
    IConfiguration configuration = BuildConfiguration(new Dictionary<string, string?>
    {
      ["Krakenar:BaseUrl"] = "https://config.test",
      ["Krakenar:ApiKey"] = "config-key",
      ["Krakenar:Realm"] = "config-realm",
      ["Krakenar:Subject"] = "config-subject"
    });
    EnvironmentVariableScope.Set("KRAKENAR_BASE_URL", "https://env.test");
    EnvironmentVariableScope.Set("KRAKENAR_API_KEY", "env-key");
    EnvironmentVariableScope.Set("KRAKENAR_REALM", "env-realm");
    EnvironmentVariableScope.Set("KRAKENAR_SUBJECT", "env-subject");

    KrakenarSettings settings = KrakenarSettings.Initialize(configuration);

    Assert.Equal("https://env.test", settings.BaseUrl);
    Assert.Equal("env-key", settings.ApiKey);
    Assert.Equal("env-realm", settings.Realm);
    Assert.Equal("env-subject", settings.Subject);
  }

  [Fact(DisplayName = "Initialize: it should create basic credentials when both environment username and password are set.")]
  public void Given_BasicEnvironment_When_Initialize_Then_CredentialsCreated()
  {
    EnvironmentVariableScope.Set("KRAKENAR_BASIC_USERNAME", "ada");
    EnvironmentVariableScope.Set("KRAKENAR_BASIC_PASSWORD", "secret");

    KrakenarSettings settings = KrakenarSettings.Initialize();

    Assert.NotNull(settings.Basic);
    Assert.Equal("ada", settings.Basic.Username);
    Assert.Equal("secret", settings.Basic.Password);
  }

  [Fact(DisplayName = "Initialize: it should keep bearer authentication from the environment.")]
  public void Given_BearerEnvironment_When_Initialize_Then_Bearer()
  {
    EnvironmentVariableScope.Set("KRAKENAR_BEARER_TOKEN", "env-token");

    KrakenarSettings settings = KrakenarSettings.Initialize();

    Assert.Equal("env-token", settings.Bearer);
  }

  [Theory(DisplayName = "Initialize: it should ignore incomplete basic environment credentials.")]
  [InlineData("ada", null)]
  [InlineData(null, "secret")]
  public void Given_IncompleteBasicEnvironment_When_Initialize_Then_BasicUnchanged(string? username, string? password)
  {
    EnvironmentVariableScope.Set("KRAKENAR_BASIC_USERNAME", username);
    EnvironmentVariableScope.Set("KRAKENAR_BASIC_PASSWORD", password);

    KrakenarSettings settings = KrakenarSettings.Initialize();

    Assert.Null(settings.Basic);
  }

  [Fact(DisplayName = "Initialize: it should accept a single authentication method.")]
  public void Given_SingleAuthenticationMethod_When_Initialize_Then_Settings()
  {
    IConfiguration configuration = BuildConfiguration(new Dictionary<string, string?>
    {
      ["Krakenar:Bearer"] = "token"
    });

    KrakenarSettings settings = KrakenarSettings.Initialize(configuration);

    Assert.Equal("token", settings.Bearer);
  }

  [Fact(DisplayName = "Initialize: it should reject more than one authentication method.")]
  public void Given_MultipleAuthenticationMethods_When_Initialize_Then_ValidationException()
  {
    IConfiguration configuration = BuildConfiguration(new Dictionary<string, string?>
    {
      ["Krakenar:ApiKey"] = "key",
      ["Krakenar:Bearer"] = "token"
    });

    ValidationException exception = Assert.Throws<ValidationException>(() => KrakenarSettings.Initialize(configuration));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "AuthenticationMethodValidator");
  }

  [Fact(DisplayName = "Initialize: it should reject blank basic credentials.")]
  public void Given_BlankBasicCredentials_When_Initialize_Then_ValidationException()
  {
    IConfiguration configuration = BuildConfiguration(new Dictionary<string, string?>
    {
      ["Krakenar:Basic:Username"] = " ",
      ["Krakenar:Basic:Password"] = "secret"
    });

    ValidationException exception = Assert.Throws<ValidationException>(() => KrakenarSettings.Initialize(configuration));

    Assert.Contains(exception.Errors, error => error.PropertyName.Contains("Username") && error.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "Initialize: it should treat an empty API key as a specified authentication method.")]
  public void Given_EmptyApiKeyAndBearer_When_Initialize_Then_ValidationException()
  {
    IConfiguration configuration = BuildConfiguration(new Dictionary<string, string?>
    {
      ["Krakenar:ApiKey"] = "",
      ["Krakenar:Bearer"] = "token"
    });

    ValidationException exception = Assert.Throws<ValidationException>(() => KrakenarSettings.Initialize(configuration));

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

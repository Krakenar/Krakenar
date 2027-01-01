using FluentValidation;
using Krakenar.Web.Settings;
using Microsoft.Extensions.Configuration;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.Unit)]
public class RateLimitingSettingsTests
{
  [Fact(DisplayName = "Initialize: it should bind the four rate-limiting policies.")]
  public void Given_RateLimitingSection_When_Initialize_Then_PoliciesBound()
  {
    IConfiguration configuration = CreateEnabledConfiguration(
      globalPermitLimit: 8,
      globalWindow: 2,
      authenticationPermitLimit: 4,
      authenticationWindow: 30,
      messagingPermitLimit: 6,
      messagingWindow: 45,
      passwordPermitLimit: 3,
      passwordWindow: 90);

    RateLimitingSettings settings = RateLimitingSettings.Initialize(configuration);

    Assert.True(settings.Enabled);
    Assert.Equal(8, settings.Global.PermitLimit);
    Assert.Equal(2, settings.Global.Window);
    Assert.Equal(4, settings.Authentication.PermitLimit);
    Assert.Equal(30, settings.Authentication.Window);
    Assert.Equal(6, settings.Messaging.PermitLimit);
    Assert.Equal(45, settings.Messaging.Window);
    Assert.Equal(3, settings.Password.PermitLimit);
    Assert.Equal(90, settings.Password.Window);
  }

  [Fact(DisplayName = "Initialize: it should allow disabling rate limiting without policy limits.")]
  public void Given_DisabledRateLimiting_When_Initialize_Then_LimitsAreNotRequired()
  {
    IConfiguration configuration = CreateConfiguration(("RateLimiting:Enabled", "false"));

    RateLimitingSettings settings = RateLimitingSettings.Initialize(configuration);

    Assert.False(settings.Enabled);
  }

  [Theory(DisplayName = "Initialize: it should throw ValidationException when a policy permit limit is invalid.")]
  [InlineData("RateLimiting:Global:PermitLimit", "0")]
  [InlineData("RateLimiting:Authentication:PermitLimit", "-1")]
  [InlineData("RateLimiting:Messaging:PermitLimit", "0")]
  [InlineData("RateLimiting:Password:PermitLimit", "-1")]
  public void Given_InvalidPermitLimit_When_Initialize_Then_ValidationException(string key, string value)
  {
    Dictionary<string, string?> values = CreateEnabledValues();
    values[key] = value;
    IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();

    Assert.Throws<ValidationException>(() => RateLimitingSettings.Initialize(configuration));
  }

  [Theory(DisplayName = "Initialize: it should throw ValidationException when a policy window is invalid.")]
  [InlineData("RateLimiting:Global:Window", "0")]
  [InlineData("RateLimiting:Authentication:Window", "-1")]
  [InlineData("RateLimiting:Messaging:Window", "0")]
  [InlineData("RateLimiting:Password:Window", "-1")]
  public void Given_InvalidWindow_When_Initialize_Then_ValidationException(string key, string value)
  {
    Dictionary<string, string?> values = CreateEnabledValues();
    values[key] = value;
    IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();

    Assert.Throws<ValidationException>(() => RateLimitingSettings.Initialize(configuration));
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException when the RateLimiting section is missing.")]
  public void Given_NoConfiguration_When_Initialize_Then_ValidationException()
  {
    Assert.Throws<ValidationException>(() => RateLimitingSettings.Initialize());
  }

  internal static IConfiguration CreateEnabledConfiguration(
    int globalPermitLimit = 100,
    int globalWindow = 1,
    int authenticationPermitLimit = 10,
    int authenticationWindow = 60,
    int messagingPermitLimit = 20,
    int messagingWindow = 60,
    int passwordPermitLimit = 5,
    int passwordWindow = 60)
    => new ConfigurationBuilder().AddInMemoryCollection(CreateEnabledValues(
      globalPermitLimit,
      globalWindow,
      authenticationPermitLimit,
      authenticationWindow,
      messagingPermitLimit,
      messagingWindow,
      passwordPermitLimit,
      passwordWindow)).Build();

  internal static Dictionary<string, string?> CreateEnabledValues(
    int globalPermitLimit = 100,
    int globalWindow = 1,
    int authenticationPermitLimit = 10,
    int authenticationWindow = 60,
    int messagingPermitLimit = 20,
    int messagingWindow = 60,
    int passwordPermitLimit = 5,
    int passwordWindow = 60)
    => new()
    {
      ["RateLimiting:Enabled"] = "true",
      ["RateLimiting:Global:PermitLimit"] = globalPermitLimit.ToString("D", CultureInfo.InvariantCulture),
      ["RateLimiting:Global:Window"] = globalWindow.ToString("D", CultureInfo.InvariantCulture),
      ["RateLimiting:Authentication:PermitLimit"] = authenticationPermitLimit.ToString("D", CultureInfo.InvariantCulture),
      ["RateLimiting:Authentication:Window"] = authenticationWindow.ToString("D", CultureInfo.InvariantCulture),
      ["RateLimiting:Messaging:PermitLimit"] = messagingPermitLimit.ToString("D", CultureInfo.InvariantCulture),
      ["RateLimiting:Messaging:Window"] = messagingWindow.ToString("D", CultureInfo.InvariantCulture),
      ["RateLimiting:Password:PermitLimit"] = passwordPermitLimit.ToString("D", CultureInfo.InvariantCulture),
      ["RateLimiting:Password:Window"] = passwordWindow.ToString("D", CultureInfo.InvariantCulture)
    };

  private static IConfiguration CreateConfiguration(params (string Key, string? Value)[] values)
    => new ConfigurationBuilder().AddInMemoryCollection(values.ToDictionary(x => x.Key, x => x.Value)).Build();
}

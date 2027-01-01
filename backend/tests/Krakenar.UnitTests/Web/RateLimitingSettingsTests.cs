using FluentValidation;
using Krakenar.Web.Settings;
using Microsoft.Extensions.Configuration;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.Unit)]
public class RateLimitingSettingsTests
{
  [Fact(DisplayName = "Initialize: it should bind the limits from the RateLimiting section.")]
  public void Given_RateLimitingSection_When_Initialize_Then_LimitsBound()
  {
    IConfiguration configuration = CreateConfiguration(
      ("RateLimiting:IsEnabled", "true"),
      ("RateLimiting:PermitLimit", "8"),
      ("RateLimiting:WindowSeconds", "30"));

    RateLimitingSettings settings = RateLimitingSettings.Initialize(configuration);

    Assert.True(settings.IsEnabled);
    Assert.Equal(8, settings.PermitLimit);
    Assert.Equal(30, settings.WindowSeconds);
  }

  [Fact(DisplayName = "Initialize: it should allow disabling rate limiting without limits.")]
  public void Given_DisabledRateLimiting_When_Initialize_Then_LimitsAreNotRequired()
  {
    IConfiguration configuration = CreateConfiguration(("RateLimiting:IsEnabled", "false"));

    RateLimitingSettings settings = RateLimitingSettings.Initialize(configuration);

    Assert.False(settings.IsEnabled);
  }

  [Theory(DisplayName = "Initialize: it should throw ValidationException when the permit limit is invalid.")]
  [InlineData("0")]
  [InlineData("-1")]
  public void Given_InvalidPermitLimit_When_Initialize_Then_ValidationException(string value)
  {
    IConfiguration configuration = CreateConfiguration(
      ("RateLimiting:IsEnabled", "true"),
      ("RateLimiting:PermitLimit", value),
      ("RateLimiting:WindowSeconds", "60"));

    Assert.Throws<ValidationException>(() => RateLimitingSettings.Initialize(configuration));
  }

  [Theory(DisplayName = "Initialize: it should throw ValidationException when the window is invalid.")]
  [InlineData("0")]
  [InlineData("-1")]
  public void Given_InvalidWindow_When_Initialize_Then_ValidationException(string value)
  {
    IConfiguration configuration = CreateConfiguration(
      ("RateLimiting:IsEnabled", "true"),
      ("RateLimiting:PermitLimit", "300"),
      ("RateLimiting:WindowSeconds", value));

    Assert.Throws<ValidationException>(() => RateLimitingSettings.Initialize(configuration));
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException when the RateLimiting section is missing.")]
  public void Given_NoConfiguration_When_Initialize_Then_ValidationException()
  {
    Assert.Throws<ValidationException>(() => RateLimitingSettings.Initialize());
  }

  private static IConfiguration CreateConfiguration(params (string Key, string? Value)[] values)
    => new ConfigurationBuilder().AddInMemoryCollection(values.ToDictionary(x => x.Key, x => x.Value)).Build();
}

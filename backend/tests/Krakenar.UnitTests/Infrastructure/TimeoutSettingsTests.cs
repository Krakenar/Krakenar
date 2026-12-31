using FluentValidation;
using Microsoft.Extensions.Configuration;

namespace Krakenar.Infrastructure;

[Trait(Traits.Category, Categories.Unit)]
public class TimeoutSettingsTests
{
  [Fact(DisplayName = "Initialize: it should use short finite defaults when the Timeouts section is missing.")]
  public void Given_NoConfiguration_When_Initialize_Then_Defaults()
  {
    TimeoutSettings settings = TimeoutSettings.Initialize();

    Assert.Equal(TimeoutSettings.DefaultHttpSeconds, settings.HttpSeconds);
    Assert.Equal(TimeoutSettings.DefaultSmtpSeconds, settings.SmtpSeconds);
    Assert.Equal(TimeoutSettings.DefaultDatabaseCommandSeconds, settings.DatabaseCommandSeconds);
    Assert.Equal(TimeoutSettings.DefaultDatabaseConnectionSeconds, settings.DatabaseConnectionSeconds);
    Assert.Equal(TimeSpan.FromSeconds(TimeoutSettings.DefaultHttpSeconds), settings.Http);
    Assert.Equal(TimeSpan.FromSeconds(TimeoutSettings.DefaultSmtpSeconds), settings.Smtp);
  }

  [Fact(DisplayName = "Initialize: it should bind timeout values from the Timeouts section.")]
  public void Given_TimeoutsSection_When_Initialize_Then_ValuesBound()
  {
    IConfiguration configuration = CreateConfiguration(
      ("Timeouts:HttpSeconds", "5"),
      ("Timeouts:SmtpSeconds", "8"),
      ("Timeouts:DatabaseCommandSeconds", "12"),
      ("Timeouts:DatabaseConnectionSeconds", "4"));

    TimeoutSettings settings = TimeoutSettings.Initialize(configuration);

    Assert.Equal(5, settings.HttpSeconds);
    Assert.Equal(8, settings.SmtpSeconds);
    Assert.Equal(12, settings.DatabaseCommandSeconds);
    Assert.Equal(4, settings.DatabaseConnectionSeconds);
  }

  [Theory(DisplayName = "Initialize: it should throw ValidationException when a timeout is not a short finite duration.")]
  [InlineData("Timeouts:HttpSeconds", "0")]
  [InlineData("Timeouts:SmtpSeconds", "0")]
  [InlineData("Timeouts:DatabaseCommandSeconds", "-1")]
  [InlineData("Timeouts:DatabaseConnectionSeconds", "121")]
  public void Given_InvalidTimeout_When_Initialize_Then_ValidationException(string key, string value)
  {
    IConfiguration configuration = CreateConfiguration((key, value));

    Assert.Throws<ValidationException>(() => TimeoutSettings.Initialize(configuration));
  }

  private static IConfiguration CreateConfiguration(params (string Key, string? Value)[] values)
    => new ConfigurationBuilder().AddInMemoryCollection(values.ToDictionary(x => x.Key, x => x.Value)).Build();
}

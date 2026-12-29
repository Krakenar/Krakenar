using FluentValidation;
using Krakenar.Web.Settings;
using Microsoft.Extensions.Configuration;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.Unit)]
public class HstsSettingsTests
{
  [Fact(DisplayName = "Initialize: it should enable HSTS with a 30-day max age by default.")]
  public void Given_NoConfiguration_When_Initialize_Then_SecureDefaults()
  {
    HstsSettings settings = HstsSettings.Initialize();

    Assert.True(settings.IsEnabled);
    Assert.Equal(TimeSpan.FromDays(30), settings.MaxAge);
    Assert.False(settings.IncludeSubDomains);
    Assert.False(settings.Preload);
    Assert.Empty(settings.ExcludedHosts);
  }

  [Fact(DisplayName = "Initialize: it should bind HSTS values from configuration.")]
  public void Given_Configuration_When_Initialize_Then_ValuesBound()
  {
    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["Hsts:Enabled"] = "false",
        ["Hsts:MaxAge"] = "1.00:00:00",
        ["Hsts:IncludeSubDomains"] = "true",
        ["Hsts:Preload"] = "true",
        ["Hsts:ExcludedHosts:0"] = "api.example.ca"
      })
      .Build();

    HstsSettings settings = HstsSettings.Initialize(configuration);

    Assert.False(settings.IsEnabled);
    Assert.Equal(TimeSpan.FromDays(1), settings.MaxAge);
    Assert.True(settings.IncludeSubDomains);
    Assert.True(settings.Preload);
    Assert.Equal("api.example.ca", Assert.Single(settings.ExcludedHosts));
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException when MaxAge is zero.")]
  public void Given_ZeroMaxAge_When_Initialize_Then_ValidationException()
  {
    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["Hsts:MaxAge"] = "00:00:00"
      })
      .Build();

    Assert.Throws<ValidationException>(() => HstsSettings.Initialize(configuration));
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException when an excluded host is empty.")]
  public void Given_EmptyExcludedHost_When_Initialize_Then_ValidationException()
  {
    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["Hsts:ExcludedHosts:0"] = ""
      })
      .Build();

    Assert.Throws<ValidationException>(() => HstsSettings.Initialize(configuration));
  }
}

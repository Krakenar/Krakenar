using FluentValidation;
using Krakenar.Web.Settings;
using Microsoft.Extensions.Configuration;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.Unit)]
public class HstsSettingsTests
{
  [Fact(DisplayName = "Initialize: it should bind the host HSTS defaults.")]
  public void Given_HostConfiguration_When_Initialize_Then_SecureDefaults()
  {
    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["Hsts:IsEnabled"] = "true",
        ["Hsts:MaxAge"] = "30.00:00:00",
        ["Hsts:IncludeSubDomains"] = "false",
        ["Hsts:Preload"] = "false"
      })
      .Build();

    HstsSettings settings = HstsSettings.Initialize(configuration);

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
        ["Hsts:IsEnabled"] = "false",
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
        ["Hsts:IsEnabled"] = "true",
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
        ["Hsts:IsEnabled"] = "true",
        ["Hsts:MaxAge"] = "30.00:00:00",
        ["Hsts:ExcludedHosts:0"] = ""
      })
      .Build();

    Assert.Throws<ValidationException>(() => HstsSettings.Initialize(configuration));
  }
}

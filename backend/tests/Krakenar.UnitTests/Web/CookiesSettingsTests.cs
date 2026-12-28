using Krakenar.Web.Settings;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.Unit)]
public class CookiesSettingsTests
{
  [Fact(DisplayName = "Initialize: it should keep secure refresh cookie defaults.")]
  public void Given_NoConfiguration_When_Initialize_Then_SecureDefaults()
  {
    CookiesSettings settings = CookiesSettings.Initialize();

    Assert.True(settings.RefreshToken.HttpOnly);
    Assert.True(settings.RefreshToken.Secure);
    Assert.Equal(SameSiteMode.Strict, settings.RefreshToken.SameSite);
    Assert.Equal(SameSiteMode.Strict, settings.Session.SameSite);
  }

  [Fact(DisplayName = "Initialize: it should allow refresh cookie flags to be configured.")]
  public void Given_RelaxedCookieConfiguration_When_Initialize_Then_ValuesBound()
  {
    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["Cookies:RefreshToken:HttpOnly"] = "false",
        ["Cookies:RefreshToken:Secure"] = "false",
        ["Cookies:RefreshToken:SameSite"] = "Lax",
        ["Cookies:Session:SameSite"] = "Lax"
      })
      .Build();

    CookiesSettings settings = CookiesSettings.Initialize(configuration);

    Assert.False(settings.RefreshToken.HttpOnly);
    Assert.False(settings.RefreshToken.Secure);
    Assert.Equal(SameSiteMode.Lax, settings.RefreshToken.SameSite);
    Assert.Equal(SameSiteMode.Lax, settings.Session.SameSite);
  }
}

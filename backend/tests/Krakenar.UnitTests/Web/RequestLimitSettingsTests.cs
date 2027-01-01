using FluentValidation;
using Krakenar.Web.Settings;
using Microsoft.Extensions.Configuration;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.Unit)]
public class RequestLimitSettingsTests
{
  [Fact(DisplayName = "Initialize: it should bind the body size from the RequestLimits section.")]
  public void Given_RequestLimitsSection_When_Initialize_Then_BodySizeBound()
  {
    IConfiguration configuration = CreateConfiguration(("RequestLimits:BodySize", "4096"));

    RequestLimitSettings settings = RequestLimitSettings.Initialize(configuration);

    Assert.Equal(4096, settings.BodySize);
  }

  [Theory(DisplayName = "Initialize: it should throw ValidationException when the body size is outside the allowed range.")]
  [InlineData("0")]
  [InlineData("1023")]
  [InlineData("1073741825")]
  public void Given_InvalidBodySize_When_Initialize_Then_ValidationException(string value)
  {
    IConfiguration configuration = CreateConfiguration(("RequestLimits:BodySize", value));

    Assert.Throws<ValidationException>(() => RequestLimitSettings.Initialize(configuration));
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException when the RequestLimits section is missing.")]
  public void Given_NoConfiguration_When_Initialize_Then_ValidationException()
  {
    Assert.Throws<ValidationException>(() => RequestLimitSettings.Initialize());
  }

  private static IConfiguration CreateConfiguration(params (string Key, string? Value)[] values)
    => new ConfigurationBuilder().AddInMemoryCollection(values.ToDictionary(x => x.Key, x => x.Value)).Build();
}

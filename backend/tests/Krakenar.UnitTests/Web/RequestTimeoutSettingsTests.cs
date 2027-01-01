using FluentValidation;
using Krakenar.Web.Settings;
using Microsoft.Extensions.Configuration;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.Unit)]
public class RequestTimeoutSettingsTests
{
  [Fact(DisplayName = "Initialize: it should bind the timeout from the RequestTimeouts section.")]
  public void Given_RequestTimeoutsSection_When_Initialize_Then_TimeoutBound()
  {
    IConfiguration configuration = CreateConfiguration(("RequestTimeouts:TimeoutSeconds", "8"));

    RequestTimeoutSettings settings = RequestTimeoutSettings.Initialize(configuration);

    Assert.Equal(8, settings.TimeoutSeconds);
  }

  [Theory(DisplayName = "Initialize: it should throw ValidationException when the request timeout is not a short finite duration.")]
  [InlineData("0")]
  [InlineData("-1")]
  [InlineData("121")]
  public void Given_InvalidTimeout_When_Initialize_Then_ValidationException(string value)
  {
    IConfiguration configuration = CreateConfiguration(("RequestTimeouts:TimeoutSeconds", value));

    Assert.Throws<ValidationException>(() => RequestTimeoutSettings.Initialize(configuration));
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException when the RequestTimeouts section is missing.")]
  public void Given_NoConfiguration_When_Initialize_Then_ValidationException()
  {
    Assert.Throws<ValidationException>(() => RequestTimeoutSettings.Initialize());
  }

  private static IConfiguration CreateConfiguration(params (string Key, string? Value)[] values)
    => new ConfigurationBuilder().AddInMemoryCollection(values.ToDictionary(x => x.Key, x => x.Value)).Build();
}

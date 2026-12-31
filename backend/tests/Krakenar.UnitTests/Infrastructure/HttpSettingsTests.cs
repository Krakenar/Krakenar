using FluentValidation;
using Microsoft.Extensions.Configuration;

namespace Krakenar.Infrastructure;

[Trait(Traits.Category, Categories.Unit)]
public class HttpSettingsTests
{
  [Fact(DisplayName = "Initialize: it should bind the timeout from the Http section.")]
  public void Given_HttpSection_When_Initialize_Then_TimeoutBound()
  {
    IConfiguration configuration = CreateConfiguration(("Http:TimeoutSeconds", "5"));

    HttpSettings settings = HttpSettings.Initialize(configuration);

    Assert.Equal(5, settings.TimeoutSeconds);
  }

  [Theory(DisplayName = "Initialize: it should throw ValidationException when the HTTP timeout is not a short finite duration.")]
  [InlineData("0")]
  [InlineData("-1")]
  [InlineData("121")]
  public void Given_InvalidTimeout_When_Initialize_Then_ValidationException(string value)
  {
    IConfiguration configuration = CreateConfiguration(("Http:TimeoutSeconds", value));

    Assert.Throws<ValidationException>(() => HttpSettings.Initialize(configuration));
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException when the Http section is missing.")]
  public void Given_NoConfiguration_When_Initialize_Then_ValidationException()
  {
    Assert.Throws<ValidationException>(() => HttpSettings.Initialize());
  }

  private static IConfiguration CreateConfiguration(params (string Key, string? Value)[] values)
    => new ConfigurationBuilder().AddInMemoryCollection(values.ToDictionary(x => x.Key, x => x.Value)).Build();
}

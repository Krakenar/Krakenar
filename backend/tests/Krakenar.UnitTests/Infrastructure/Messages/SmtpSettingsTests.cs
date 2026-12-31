using FluentValidation;
using Microsoft.Extensions.Configuration;

namespace Krakenar.Infrastructure.Messages;

[Trait(Traits.Category, Categories.Unit)]
public class SmtpSettingsTests
{
  [Fact(DisplayName = "Initialize: it should bind the timeout from the Smtp section.")]
  public void Given_SmtpSection_When_Initialize_Then_TimeoutBound()
  {
    IConfiguration configuration = CreateConfiguration(("Smtp:TimeoutSeconds", "8"));

    SmtpSettings settings = SmtpSettings.Initialize(configuration);

    Assert.Equal(8, settings.TimeoutSeconds);
  }

  [Theory(DisplayName = "Initialize: it should throw ValidationException when the SMTP timeout is not a short finite duration.")]
  [InlineData("0")]
  [InlineData("-1")]
  [InlineData("121")]
  public void Given_InvalidTimeout_When_Initialize_Then_ValidationException(string value)
  {
    IConfiguration configuration = CreateConfiguration(("Smtp:TimeoutSeconds", value));

    Assert.Throws<ValidationException>(() => SmtpSettings.Initialize(configuration));
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException when the Smtp section is missing.")]
  public void Given_NoConfiguration_When_Initialize_Then_ValidationException()
  {
    Assert.Throws<ValidationException>(() => SmtpSettings.Initialize());
  }

  private static IConfiguration CreateConfiguration(params (string Key, string? Value)[] values)
    => new ConfigurationBuilder().AddInMemoryCollection(values.ToDictionary(x => x.Key, x => x.Value)).Build();
}

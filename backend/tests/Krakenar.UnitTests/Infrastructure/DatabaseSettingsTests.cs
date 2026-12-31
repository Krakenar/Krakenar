using FluentValidation;
using Microsoft.Extensions.Configuration;

namespace Krakenar.Infrastructure;

[Trait(Traits.Category, Categories.Unit)]
public class DatabaseSettingsTests
{
  [Fact(DisplayName = "Initialize: it should bind timeout values from the Database section.")]
  public void Given_DatabaseSection_When_Initialize_Then_TimeoutsBound()
  {
    IConfiguration configuration = CreateConfiguration(
      ("Database:CommandTimeoutSeconds", "12"),
      ("Database:ConnectionTimeoutSeconds", "4"));

    DatabaseSettings settings = DatabaseSettings.Initialize(configuration);

    Assert.Equal(12, settings.CommandTimeoutSeconds);
    Assert.Equal(4, settings.ConnectionTimeoutSeconds);
  }

  [Theory(DisplayName = "Initialize: it should throw ValidationException when a database timeout is not a short finite duration.")]
  [InlineData("Database:CommandTimeoutSeconds", "0")]
  [InlineData("Database:ConnectionTimeoutSeconds", "0")]
  [InlineData("Database:CommandTimeoutSeconds", "121")]
  [InlineData("Database:ConnectionTimeoutSeconds", "-1")]
  public void Given_InvalidTimeout_When_Initialize_Then_ValidationException(string key, string value)
  {
    IConfiguration configuration = CreateConfiguration(
      ("Database:CommandTimeoutSeconds", "30"),
      ("Database:ConnectionTimeoutSeconds", "15"),
      (key, value));

    Assert.Throws<ValidationException>(() => DatabaseSettings.Initialize(configuration));
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException when the Database timeouts are missing.")]
  public void Given_NoConfiguration_When_Initialize_Then_ValidationException()
  {
    Assert.Throws<ValidationException>(() => DatabaseSettings.Initialize());
  }

  private static IConfiguration CreateConfiguration(params (string Key, string? Value)[] values)
  {
    Dictionary<string, string?> collection = [];
    foreach ((string key, string? value) in values)
    {
      collection[key] = value;
    }

    return new ConfigurationBuilder().AddInMemoryCollection(collection).Build();
  }
}

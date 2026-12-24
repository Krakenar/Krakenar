using Krakenar.Infrastructure.Events;
using Microsoft.Extensions.Configuration;

namespace Krakenar.Core.Cqrs;

[Trait(Traits.Category, Categories.Unit)]
public class RetrySettingsTests
{
  [Fact(DisplayName = "ctor: it should use the default retry settings.")]
  public void Given_DefaultConstructor_When_Constructed_Then_Defaults()
  {
    RetrySettings settings = new();

    Assert.Equal("Retry", RetrySettings.SectionKey);
    Assert.Equal(RetryAlgorithm.None, settings.Algorithm);
    Assert.Equal(0, settings.Delay);
    Assert.Equal(0, settings.ExponentialBase);
    Assert.Equal(0, settings.RandomVariation);
    Assert.Equal(0, settings.MaximumRetries);
    Assert.Equal(0, settings.MaximumDelay);
  }

  [Fact(DisplayName = "Initialize: it should keep the default settings when configuration has no Retry section.")]
  public void Given_EmptyConfiguration_When_Initialize_Then_DefaultsReturned()
  {
    IConfiguration configuration = CreateConfiguration([]);

    RetrySettings settings = RetrySettings.Initialize(configuration);

    Assert.Equal(RetryAlgorithm.None, settings.Algorithm);
    Assert.Equal(0, settings.Delay);
    Assert.Equal(0, settings.MaximumRetries);
  }

  [Fact(DisplayName = "Initialize: it should bind settings from the Retry section.")]
  public void Given_Configuration_When_Initialize_Then_SectionBound()
  {
    IConfiguration configuration = CreateConfiguration(
      ("Retry:Algorithm", "Fixed"),
      ("Retry:Delay", "250"),
      ("Retry:ExponentialBase", "2"),
      ("Retry:RandomVariation", "25"),
      ("Retry:MaximumRetries", "3"),
      ("Retry:MaximumDelay", "5000"));

    RetrySettings settings = RetrySettings.Initialize(configuration);

    Assert.Equal(RetryAlgorithm.Fixed, settings.Algorithm);
    Assert.Equal(250, settings.Delay);
    Assert.Equal(2, settings.ExponentialBase);
    Assert.Equal(25, settings.RandomVariation);
    Assert.Equal(3, settings.MaximumRetries);
    Assert.Equal(5000, settings.MaximumDelay);
  }

  [Fact(DisplayName = "Validate: it should not throw when the validation succeeded.")]
  public void Given_Succeeded_When_Validate_Then_NothingThrown()
  {
    RetrySettings settings = new()
    {
      RandomVariation = 1000,
      MaximumDelay = 1000
    };

    settings.Validate();
  }

  [Theory(DisplayName = "Validate: it should succeed for each supported retry algorithm.")]
  [InlineData(RetryAlgorithm.None, 0, 0, 0, 0)]
  [InlineData(RetryAlgorithm.Fixed, 100, 0, 0, 0)]
  [InlineData(RetryAlgorithm.Linear, 100, 0, 0, 0)]
  [InlineData(RetryAlgorithm.Exponential, 100, 2, 0, 0)]
  [InlineData(RetryAlgorithm.Random, 100, 0, 20, 0)]
  public void Given_ValidAlgorithm_When_Validate_Then_NothingThrown(
    RetryAlgorithm algorithm,
    int delay,
    int exponentialBase,
    int randomVariation,
    int maximumDelay)
  {
    RetrySettings settings = new()
    {
      Algorithm = algorithm,
      Delay = delay,
      ExponentialBase = exponentialBase,
      RandomVariation = randomVariation,
      MaximumDelay = maximumDelay
    };

    settings.Validate();
  }

  [Fact(DisplayName = "Validate: it should throw InvalidOperationException when the Exponential properties are not valid.")]
  public void Given_InvalidExponentialProperties_When_Validate_Then_InvalidOperationException()
  {
    RetrySettings settings = new()
    {
      Algorithm = RetryAlgorithm.Exponential,
      Delay = 0,
      ExponentialBase = 1
    };

    InvalidOperationException exception = Assert.Throws<InvalidOperationException>(settings.Validate);
    string[] lines = exception.Message.Replace("\r", string.Empty).Split('\n');
    Assert.Equal(3, lines.Length);
    Assert.Equal("Validation failed.", lines[0]);
    Assert.Equal(" - 'Delay' must be greater than 0.", lines[1]);
    Assert.Equal(" - 'ExponentialBase' must be greater than 1.", lines[2]);
  }

  [Fact(DisplayName = "Validate: it should throw InvalidOperationException when the Fixed properties are not valid.")]
  public void Given_InvalidFixedProperties_When_Validate_Then_InvalidOperationException()
  {
    RetrySettings settings = new()
    {
      Algorithm = RetryAlgorithm.Fixed,
      MaximumDelay = 500
    };

    InvalidOperationException exception = Assert.Throws<InvalidOperationException>(settings.Validate);
    string[] lines = exception.Message.Replace("\r", string.Empty).Split('\n');
    Assert.Equal(2, lines.Length);
    Assert.Equal("Validation failed.", lines[0]);
    Assert.Equal(" - 'MaximumDelay' must be 0 when 'Algorithm' is Fixed.", lines[1]);
  }

  [Fact(DisplayName = "Validate: it should throw InvalidOperationException when the Linear properties are not valid.")]
  public void Given_InvalidLinearProperties_When_Validate_Then_InvalidOperationException()
  {
    RetrySettings settings = new()
    {
      Algorithm = RetryAlgorithm.Linear,
      Delay = 0
    };

    InvalidOperationException exception = Assert.Throws<InvalidOperationException>(settings.Validate);
    string[] lines = exception.Message.Replace("\r", string.Empty).Split('\n');
    Assert.Equal(2, lines.Length);
    Assert.Equal("Validation failed.", lines[0]);
    Assert.Equal(" - 'Delay' must be greater than 0.", lines[1]);
  }

  [Theory(DisplayName = "Validate: it should throw InvalidOperationException when the Random properties are not valid.")]
  [InlineData(false)]
  [InlineData(true)]
  public void Given_InvalidRandomProperties_When_Validate_Then_InvalidOperationException(bool greater)
  {
    RetrySettings settings = new()
    {
      Algorithm = RetryAlgorithm.Random,
      Delay = 0,
      RandomVariation = greater ? 1 : -1,
      MaximumDelay = 1000
    };

    InvalidOperationException exception = Assert.Throws<InvalidOperationException>(settings.Validate);
    string[] lines = exception.Message.Replace("\r", string.Empty).Split('\n');
    Assert.Equal(4, lines.Length);
    Assert.Equal("Validation failed.", lines[0]);
    Assert.Equal(" - 'Delay' must be greater than 0.", lines[1]);
    Assert.Equal(greater ? " - 'RandomVariation' must be less than or equal to 'Delay'." : " - 'RandomVariation' must be greater than 0.", lines[2]);
    Assert.Equal(" - 'MaximumDelay' must be 0 when 'Algorithm' is Random.", lines[3]);
  }

  [Fact(DisplayName = "Validate: it should accept RandomVariation equal to Delay.")]
  public void Given_RandomVariationEqualToDelay_When_Validate_Then_NothingThrown()
  {
    RetrySettings settings = new()
    {
      Algorithm = RetryAlgorithm.Random,
      Delay = 100,
      RandomVariation = 100
    };

    settings.Validate();
  }

  [Fact(DisplayName = "Validate: it should throw InvalidOperationException when the shared properties are not valid.")]
  public void Given_InvalidSharedProperties_When_Validate_Then_InvalidOperationException()
  {
    RetrySettings settings = new()
    {
      Algorithm = (RetryAlgorithm)(-1),
      Delay = -1,
      MaximumDelay = -1,
      MaximumRetries = -1
    };

    InvalidOperationException exception = Assert.Throws<InvalidOperationException>(settings.Validate);
    string[] lines = exception.Message.Replace("\r", string.Empty).Split('\n');
    Assert.Equal(5, lines.Length);
    Assert.Equal("Validation failed.", lines[0]);
    Assert.Equal(" - 'Delay' must be greater than or equal to 0.", lines[1]);
    Assert.Equal(" - 'MaximumDelay' must be greater than or equal to 0.", lines[2]);
    Assert.Equal(" - 'Algorithm' is not a valid retry algorithm.", lines[3]);
    Assert.Equal(" - 'MaximumRetries' must be greater than or equal to 0.", lines[4]);
  }

  private static IConfiguration CreateConfiguration(params (string Key, string? Value)[] values)
    => new ConfigurationBuilder().AddInMemoryCollection(values.ToDictionary(x => x.Key, x => x.Value)).Build();
}

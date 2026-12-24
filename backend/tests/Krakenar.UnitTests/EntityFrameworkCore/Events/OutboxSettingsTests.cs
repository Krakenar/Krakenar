using FluentValidation;
using Krakenar.Infrastructure.Events;
using Microsoft.Extensions.Configuration;

namespace Krakenar.EntityFrameworkCore.Events;

[Trait(Traits.Category, Categories.Unit)]
public class OutboxSettingsTests
{
  [Fact(DisplayName = "ctor: it should use the default retry settings.")]
  public void Given_DefaultConstructor_When_Constructed_Then_DefaultRetry()
  {
    OutboxSettings settings = new();

    Assert.Equal(RetryAlgorithm.None, settings.Retry.Algorithm);
    Assert.Equal(0, settings.Retry.Delay);
    Assert.Equal(0, settings.Retry.ExponentialBase);
    Assert.Equal(0, settings.Retry.RandomVariation);
    Assert.Null(settings.Retry.MaximumAttempts);
  }

  [Fact(DisplayName = "Initialize: it should use the default retry settings when no configuration is provided.")]
  public void Given_NoConfiguration_When_Initialize_Then_DefaultRetry()
  {
    OutboxSettings settings = OutboxSettings.Initialize();

    Assert.Equal(RetryAlgorithm.None, settings.Retry.Algorithm);
    Assert.Equal(0, settings.Retry.Delay);
    Assert.Null(settings.Retry.MaximumAttempts);
  }

  [Fact(DisplayName = "Initialize: it should bind retry settings from the Outbox section.")]
  public void Given_OutboxRetrySection_When_Initialize_Then_RetryBound()
  {
    IConfiguration configuration = CreateConfiguration(
      ("Outbox:Retry:Algorithm", "Fixed"),
      ("Outbox:Retry:Delay", "250"),
      ("Outbox:Retry:MaximumAttempts", "3"));

    OutboxSettings settings = OutboxSettings.Initialize(configuration);

    Assert.Equal(RetryAlgorithm.Fixed, settings.Retry.Algorithm);
    Assert.Equal(250, settings.Retry.Delay);
    Assert.Equal(0, settings.Retry.ExponentialBase);
    Assert.Equal(0, settings.Retry.RandomVariation);
    Assert.Equal(3, settings.Retry.MaximumAttempts);
  }

  [Fact(DisplayName = "Initialize: it should bind exponential retry settings from the Outbox section.")]
  public void Given_ExponentialRetry_When_Initialize_Then_RetryBound()
  {
    IConfiguration configuration = CreateConfiguration(
      ("Outbox:Retry:Algorithm", "Exponential"),
      ("Outbox:Retry:Delay", "100"),
      ("Outbox:Retry:ExponentialBase", "2"),
      ("Outbox:Retry:MaximumAttempts", "5"));

    OutboxSettings settings = OutboxSettings.Initialize(configuration);

    Assert.Equal(RetryAlgorithm.Exponential, settings.Retry.Algorithm);
    Assert.Equal(100, settings.Retry.Delay);
    Assert.Equal(2, settings.Retry.ExponentialBase);
    Assert.Equal(5, settings.Retry.MaximumAttempts);
  }

  [Fact(DisplayName = "Initialize: it should bind random retry settings from the Outbox section.")]
  public void Given_RandomRetry_When_Initialize_Then_RetryBound()
  {
    IConfiguration configuration = CreateConfiguration(
      ("Outbox:Retry:Algorithm", "Random"),
      ("Outbox:Retry:Delay", "100"),
      ("Outbox:Retry:RandomVariation", "20"),
      ("Outbox:Retry:MaximumAttempts", "2"));

    OutboxSettings settings = OutboxSettings.Initialize(configuration);

    Assert.Equal(RetryAlgorithm.Random, settings.Retry.Algorithm);
    Assert.Equal(100, settings.Retry.Delay);
    Assert.Equal(20, settings.Retry.RandomVariation);
    Assert.Equal(2, settings.Retry.MaximumAttempts);
  }

  [Fact(DisplayName = "Initialize: it should ignore retry settings outside the Outbox section.")]
  public void Given_TopLevelRetrySection_When_Initialize_Then_DefaultRetry()
  {
    IConfiguration configuration = CreateConfiguration(
      ("Retry:Algorithm", "Fixed"),
      ("Retry:Delay", "250"));

    OutboxSettings settings = OutboxSettings.Initialize(configuration);

    Assert.Equal(RetryAlgorithm.None, settings.Retry.Algorithm);
    Assert.Equal(0, settings.Retry.Delay);
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException when MaximumAttempts is zero.")]
  public void Given_ZeroMaximumAttempts_When_Initialize_Then_ValidationException()
  {
    IConfiguration configuration = CreateConfiguration(("Outbox:Retry:MaximumAttempts", "0"));

    ValidationException exception = Assert.Throws<ValidationException>(() => OutboxSettings.Initialize(configuration));

    Assert.Contains(exception.Errors, e => e.PropertyName == "Retry.MaximumAttempts" && e.ErrorCode == "GreaterThanValidator");
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException when MaximumAttempts is negative.")]
  public void Given_NegativeMaximumAttempts_When_Initialize_Then_ValidationException()
  {
    IConfiguration configuration = CreateConfiguration(("Outbox:Retry:MaximumAttempts", "-1"));

    ValidationException exception = Assert.Throws<ValidationException>(() => OutboxSettings.Initialize(configuration));

    Assert.Contains(exception.Errors, e => e.PropertyName == "Retry.MaximumAttempts" && e.ErrorCode == "GreaterThanValidator");
  }

  [Fact(DisplayName = "Initialize: it should accept a MaximumAttempts of one.")]
  public void Given_MaximumAttemptsOfOne_When_Initialize_Then_RetryBound()
  {
    IConfiguration configuration = CreateConfiguration(("Outbox:Retry:MaximumAttempts", "1"));

    OutboxSettings settings = OutboxSettings.Initialize(configuration);

    Assert.Equal(1, settings.Retry.MaximumAttempts);
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException when the retry algorithm is None and Delay is positive.")]
  public void Given_NoneAlgorithmWithDelay_When_Initialize_Then_ValidationException()
  {
    IConfiguration configuration = CreateConfiguration(
      ("Outbox:Retry:Algorithm", "None"),
      ("Outbox:Retry:Delay", "100"));

    ValidationException exception = Assert.Throws<ValidationException>(() => OutboxSettings.Initialize(configuration));

    Assert.Contains(exception.Errors, e => e.PropertyName == "Retry.Delay" && e.ErrorCode == "EqualValidator");
  }

  [Fact(DisplayName = "Initialize: it should accept a delay of one millisecond for a fixed retry algorithm.")]
  public void Given_FixedDelayOfOne_When_Initialize_Then_RetryBound()
  {
    IConfiguration configuration = CreateConfiguration(
      ("Outbox:Retry:Algorithm", "Fixed"),
      ("Outbox:Retry:Delay", "1"));

    OutboxSettings settings = OutboxSettings.Initialize(configuration);

    Assert.Equal(RetryAlgorithm.Fixed, settings.Retry.Algorithm);
    Assert.Equal(1, settings.Retry.Delay);
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException when a fixed retry delay is zero.")]
  public void Given_FixedDelayOfZero_When_Initialize_Then_ValidationException()
  {
    IConfiguration configuration = CreateConfiguration(
      ("Outbox:Retry:Algorithm", "Fixed"),
      ("Outbox:Retry:Delay", "0"));

    ValidationException exception = Assert.Throws<ValidationException>(() => OutboxSettings.Initialize(configuration));

    Assert.Contains(exception.Errors, e => e.PropertyName == "Retry.Delay" && e.ErrorCode == "GreaterThanValidator");
  }

  private static IConfiguration CreateConfiguration(params (string Key, string? Value)[] values)
    => new ConfigurationBuilder().AddInMemoryCollection(values.ToDictionary(x => x.Key, x => x.Value)).Build();
}

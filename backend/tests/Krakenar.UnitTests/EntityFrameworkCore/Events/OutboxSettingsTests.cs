using FluentValidation;
using Krakenar.Core.Cqrs;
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
    Assert.Equal(0, settings.Retry.MaximumRetries);
    Assert.Equal(0, settings.Retry.MaximumDelay);
  }

  [Fact(DisplayName = "Initialize: it should use the default retry settings when no configuration is provided.")]
  public void Given_NoConfiguration_When_Initialize_Then_DefaultRetry()
  {
    OutboxSettings settings = OutboxSettings.Initialize();

    Assert.Equal(RetryAlgorithm.None, settings.Retry.Algorithm);
    Assert.Equal(0, settings.Retry.Delay);
    Assert.Equal(0, settings.Retry.MaximumRetries);
  }

  [Fact(DisplayName = "Initialize: it should bind retry settings from the Outbox section.")]
  public void Given_OutboxRetrySection_When_Initialize_Then_RetryBound()
  {
    IConfiguration configuration = CreateConfiguration(
      ("Outbox:Retry:Algorithm", "Fixed"),
      ("Outbox:Retry:Delay", "250"),
      ("Outbox:Retry:MaximumRetries", "3"),
      ("Outbox:Retry:MaximumDelay", "5000"));

    OutboxSettings settings = OutboxSettings.Initialize(configuration);

    Assert.Equal(RetryAlgorithm.Fixed, settings.Retry.Algorithm);
    Assert.Equal(250, settings.Retry.Delay);
    Assert.Equal(0, settings.Retry.ExponentialBase);
    Assert.Equal(0, settings.Retry.RandomVariation);
    Assert.Equal(3, settings.Retry.MaximumRetries);
    Assert.Equal(5000, settings.Retry.MaximumDelay);
  }

  [Fact(DisplayName = "Initialize: it should bind exponential retry settings from the Outbox section.")]
  public void Given_ExponentialRetry_When_Initialize_Then_RetryBound()
  {
    IConfiguration configuration = CreateConfiguration(
      ("Outbox:Retry:Algorithm", "Exponential"),
      ("Outbox:Retry:Delay", "100"),
      ("Outbox:Retry:ExponentialBase", "2"),
      ("Outbox:Retry:MaximumRetries", "5"));

    OutboxSettings settings = OutboxSettings.Initialize(configuration);

    Assert.Equal(RetryAlgorithm.Exponential, settings.Retry.Algorithm);
    Assert.Equal(100, settings.Retry.Delay);
    Assert.Equal(2, settings.Retry.ExponentialBase);
    Assert.Equal(5, settings.Retry.MaximumRetries);
  }

  [Fact(DisplayName = "Initialize: it should bind random retry settings from the Outbox section.")]
  public void Given_RandomRetry_When_Initialize_Then_RetryBound()
  {
    IConfiguration configuration = CreateConfiguration(
      ("Outbox:Retry:Algorithm", "Random"),
      ("Outbox:Retry:Delay", "100"),
      ("Outbox:Retry:RandomVariation", "20"));

    OutboxSettings settings = OutboxSettings.Initialize(configuration);

    Assert.Equal(RetryAlgorithm.Random, settings.Retry.Algorithm);
    Assert.Equal(100, settings.Retry.Delay);
    Assert.Equal(20, settings.Retry.RandomVariation);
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

  [Fact(DisplayName = "Initialize: it should throw ValidationException when MaximumRetries is negative.")]
  public void Given_NegativeMaximumRetries_When_Initialize_Then_ValidationException()
  {
    IConfiguration configuration = CreateConfiguration(("Outbox:Retry:MaximumRetries", "-1"));

    ValidationException exception = Assert.Throws<ValidationException>(() => OutboxSettings.Initialize(configuration));

    Assert.Contains(exception.Errors, e => e.PropertyName == "Retry.MaximumRetries" && e.ErrorCode == "GreaterThanOrEqualValidator");
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException when MaximumDelay is negative.")]
  public void Given_NegativeMaximumDelay_When_Initialize_Then_ValidationException()
  {
    IConfiguration configuration = CreateConfiguration(("Outbox:Retry:MaximumDelay", "-1"));

    ValidationException exception = Assert.Throws<ValidationException>(() => OutboxSettings.Initialize(configuration));

    Assert.Contains(exception.Errors, e => e.PropertyName == "Retry.MaximumDelay" && e.ErrorCode == "GreaterThanOrEqualValidator");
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

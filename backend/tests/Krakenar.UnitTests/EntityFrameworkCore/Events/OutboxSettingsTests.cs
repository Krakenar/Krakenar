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

    Assert.Null(settings.TimeToLive);
    Assert.Equal(RetryAlgorithm.None, settings.Retry.Algorithm);
    Assert.Equal(0, settings.Retry.Delay);
    Assert.Equal(0, settings.Retry.ExponentialBase);
    Assert.Equal(0, settings.Retry.Jitter);
    Assert.Null(settings.Retry.MaximumAttempts);
    Assert.Null(settings.Retry.MaximumDelay);
  }

  [Fact(DisplayName = "Initialize: it should use the default retry settings when no configuration is provided.")]
  public void Given_NoConfiguration_When_Initialize_Then_DefaultRetry()
  {
    OutboxSettings settings = OutboxSettings.Initialize();

    Assert.Null(settings.TimeToLive);
    Assert.Equal(RetryAlgorithm.None, settings.Retry.Algorithm);
    Assert.Equal(0, settings.Retry.Delay);
    Assert.Null(settings.Retry.MaximumAttempts);
    Assert.Null(settings.Retry.MaximumDelay);
  }

  [Fact(DisplayName = "Initialize: it should bind the outbox time to live.")]
  public void Given_TimeToLive_When_Initialize_Then_TimeToLiveBound()
  {
    IConfiguration configuration = CreateConfiguration(("Outbox:TimeToLive", "0.00:10:00"));

    OutboxSettings settings = OutboxSettings.Initialize(configuration);

    Assert.Equal(TimeSpan.FromMinutes(10), settings.TimeToLive);
  }

  [Fact(DisplayName = "Initialize: it should bind retry settings from the Outbox section.")]
  public void Given_OutboxRetrySection_When_Initialize_Then_RetryBound()
  {
    IConfiguration configuration = CreateConfiguration(
      ("Outbox:Retry:Algorithm", "Fixed"),
      ("Outbox:Retry:Delay", "250"),
      ("Outbox:Retry:MaximumAttempts", "3"),
      ("Outbox:Retry:MaximumDelay", "500"));

    OutboxSettings settings = OutboxSettings.Initialize(configuration);

    Assert.Equal(RetryAlgorithm.Fixed, settings.Retry.Algorithm);
    Assert.Equal(250, settings.Retry.Delay);
    Assert.Equal(0, settings.Retry.ExponentialBase);
    Assert.Equal(0, settings.Retry.Jitter);
    Assert.Equal(3, settings.Retry.MaximumAttempts);
    Assert.Equal(500, settings.Retry.MaximumDelay);
  }

  [Fact(DisplayName = "Initialize: it should bind exponential retry settings from the Outbox section.")]
  public void Given_ExponentialRetry_When_Initialize_Then_RetryBound()
  {
    IConfiguration configuration = CreateConfiguration(
      ("Outbox:Retry:Algorithm", "Exponential"),
      ("Outbox:Retry:Delay", "100"),
      ("Outbox:Retry:ExponentialBase", "2"),
      ("Outbox:Retry:MaximumAttempts", "5"),
      ("Outbox:Retry:MaximumDelay", "800"));

    OutboxSettings settings = OutboxSettings.Initialize(configuration);

    Assert.Equal(RetryAlgorithm.Exponential, settings.Retry.Algorithm);
    Assert.Equal(100, settings.Retry.Delay);
    Assert.Equal(2, settings.Retry.ExponentialBase);
    Assert.Equal(5, settings.Retry.MaximumAttempts);
    Assert.Equal(800, settings.Retry.MaximumDelay);
  }

  [Fact(DisplayName = "Initialize: it should bind the retry jitter from the Outbox section.")]
  public void Given_RetryJitter_When_Initialize_Then_JitterBound()
  {
    IConfiguration configuration = CreateConfiguration(
      ("Outbox:Retry:Algorithm", "Exponential"),
      ("Outbox:Retry:Delay", "100"),
      ("Outbox:Retry:ExponentialBase", "2"),
      ("Outbox:Retry:Jitter", "0.2"),
      ("Outbox:Retry:MaximumAttempts", "5"),
      ("Outbox:Retry:MaximumDelay", "800"));

    OutboxSettings settings = OutboxSettings.Initialize(configuration);

    Assert.Equal(0.2, settings.Retry.Jitter);
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException when the retry jitter is one.")]
  public void Given_RetryJitterOfOne_When_Initialize_Then_ValidationException()
  {
    IConfiguration configuration = CreateConfiguration(
      ("Outbox:Retry:Algorithm", "Fixed"),
      ("Outbox:Retry:Delay", "100"),
      ("Outbox:Retry:Jitter", "1"),
      ("Outbox:Retry:MaximumDelay", "100"));

    ValidationException exception = Assert.Throws<ValidationException>(() => OutboxSettings.Initialize(configuration));

    Assert.Contains(exception.Errors, e => e.PropertyName == "Retry.Jitter" && e.ErrorCode == "LessThanValidator");
  }

  [Fact(DisplayName = "Initialize: it should throw InvalidOperationException when the retry algorithm is Random.")]
  public void Given_RandomRetryAlgorithm_When_Initialize_Then_InvalidOperationException()
  {
    IConfiguration configuration = CreateConfiguration(
      ("Outbox:Retry:Algorithm", "Random"),
      ("Outbox:Retry:Delay", "100"),
      ("Outbox:Retry:MaximumAttempts", "2"),
      ("Outbox:Retry:MaximumDelay", "100"));

    Assert.Throws<InvalidOperationException>(() => OutboxSettings.Initialize(configuration));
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
    Assert.Null(settings.TimeToLive);
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException when None is combined with a maximum attempt count.")]
  public void Given_NoneWithMaximumAttempts_When_Initialize_Then_ValidationException()
  {
    IConfiguration configuration = CreateConfiguration(("Outbox:Retry:MaximumAttempts", "1"));

    ValidationException exception = Assert.Throws<ValidationException>(() => OutboxSettings.Initialize(configuration));

    Assert.Contains(exception.Errors, e => e.PropertyName == "Retry.MaximumAttempts" && e.ErrorCode == "NullValidator");
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException when None is combined with a maximum delay.")]
  public void Given_NoneWithMaximumDelay_When_Initialize_Then_ValidationException()
  {
    IConfiguration configuration = CreateConfiguration(("Outbox:Retry:MaximumDelay", "100"));

    ValidationException exception = Assert.Throws<ValidationException>(() => OutboxSettings.Initialize(configuration));

    Assert.Contains(exception.Errors, e => e.PropertyName == "Retry.MaximumDelay" && e.ErrorCode == "NullValidator");
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException when MaximumAttempts is zero.")]
  public void Given_ZeroMaximumAttempts_When_Initialize_Then_ValidationException()
  {
    IConfiguration configuration = CreateConfiguration(
      ("Outbox:Retry:Algorithm", "Fixed"),
      ("Outbox:Retry:Delay", "100"),
      ("Outbox:Retry:MaximumAttempts", "0"),
      ("Outbox:Retry:MaximumDelay", "100"));

    ValidationException exception = Assert.Throws<ValidationException>(() => OutboxSettings.Initialize(configuration));

    Assert.Contains(exception.Errors, e => e.PropertyName == "Retry.MaximumAttempts" && e.ErrorCode == "GreaterThanValidator");
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException when MaximumAttempts is negative.")]
  public void Given_NegativeMaximumAttempts_When_Initialize_Then_ValidationException()
  {
    IConfiguration configuration = CreateConfiguration(
      ("Outbox:Retry:Algorithm", "Fixed"),
      ("Outbox:Retry:Delay", "100"),
      ("Outbox:Retry:MaximumAttempts", "-1"),
      ("Outbox:Retry:MaximumDelay", "100"));

    ValidationException exception = Assert.Throws<ValidationException>(() => OutboxSettings.Initialize(configuration));

    Assert.Contains(exception.Errors, e => e.PropertyName == "Retry.MaximumAttempts" && e.ErrorCode == "GreaterThanValidator");
  }

  [Fact(DisplayName = "Initialize: it should accept a MaximumAttempts of one.")]
  public void Given_MaximumAttemptsOfOne_When_Initialize_Then_RetryBound()
  {
    IConfiguration configuration = CreateConfiguration(
      ("Outbox:Retry:Algorithm", "Fixed"),
      ("Outbox:Retry:Delay", "1"),
      ("Outbox:Retry:MaximumAttempts", "1"),
      ("Outbox:Retry:MaximumDelay", "1"));

    OutboxSettings settings = OutboxSettings.Initialize(configuration);

    Assert.Equal(1, settings.Retry.MaximumAttempts);
  }

  [Fact(DisplayName = "Initialize: it should accept a MaximumDelay equal to Delay.")]
  public void Given_MaximumDelayEqualToDelay_When_Initialize_Then_RetryBound()
  {
    IConfiguration configuration = CreateConfiguration(
      ("Outbox:Retry:Algorithm", "Fixed"),
      ("Outbox:Retry:Delay", "100"),
      ("Outbox:Retry:MaximumDelay", "100"));

    OutboxSettings settings = OutboxSettings.Initialize(configuration);

    Assert.Equal(100, settings.Retry.MaximumDelay);
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException when MaximumDelay is below Delay.")]
  public void Given_MaximumDelayBelowDelay_When_Initialize_Then_ValidationException()
  {
    IConfiguration configuration = CreateConfiguration(
      ("Outbox:Retry:Algorithm", "Fixed"),
      ("Outbox:Retry:Delay", "100"),
      ("Outbox:Retry:MaximumDelay", "99"));

    ValidationException exception = Assert.Throws<ValidationException>(() => OutboxSettings.Initialize(configuration));

    Assert.Contains(exception.Errors, e => e.PropertyName == "Retry.MaximumDelay" && e.ErrorCode == "GreaterThanOrEqualValidator");
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException when MaximumDelay is zero.")]
  public void Given_ZeroMaximumDelay_When_Initialize_Then_ValidationException()
  {
    IConfiguration configuration = CreateConfiguration(
      ("Outbox:Retry:Algorithm", "Fixed"),
      ("Outbox:Retry:Delay", "100"),
      ("Outbox:Retry:MaximumDelay", "0"));

    ValidationException exception = Assert.Throws<ValidationException>(() => OutboxSettings.Initialize(configuration));

    Assert.Contains(exception.Errors, e => e.PropertyName == "Retry.MaximumDelay" && e.ErrorCode == "GreaterThanValidator");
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
      ("Outbox:Retry:Delay", "1"),
      ("Outbox:Retry:MaximumAttempts", "1"),
      ("Outbox:Retry:MaximumDelay", "1"));

    OutboxSettings settings = OutboxSettings.Initialize(configuration);

    Assert.Equal(RetryAlgorithm.Fixed, settings.Retry.Algorithm);
    Assert.Equal(1, settings.Retry.Delay);
    Assert.Equal(1, settings.Retry.MaximumDelay);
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

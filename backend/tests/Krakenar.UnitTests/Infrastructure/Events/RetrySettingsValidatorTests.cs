using FluentValidation.Results;

namespace Krakenar.Infrastructure.Events;

[Trait(Traits.Category, Categories.Unit)]
public class RetrySettingsValidatorTests
{
  private readonly RetrySettings.Validator _validator = new();

  [Fact(DisplayName = "Validate: it should succeed for the default retry settings.")]
  public void Given_DefaultSettings_When_Validate_Then_Success()
  {
    ValidationResult result = _validator.Validate(new RetrySettings());

    Assert.True(result.IsValid);
  }

  [Theory(DisplayName = "Validate: it should succeed for each supported retry algorithm.")]
  [InlineData(RetryAlgorithm.None, 0, 0, 0)]
  [InlineData(RetryAlgorithm.Fixed, 100, 0, 0)]
  [InlineData(RetryAlgorithm.Linear, 100, 0, 0)]
  [InlineData(RetryAlgorithm.Exponential, 100, 2, 0)]
  [InlineData(RetryAlgorithm.Random, 100, 0, 20)]
  public void Given_ValidAlgorithm_When_Validate_Then_Success(RetryAlgorithm algorithm, int delay, int exponentialBase, int randomVariation)
  {
    RetrySettings settings = new()
    {
      Algorithm = algorithm,
      Delay = delay,
      ExponentialBase = exponentialBase,
      RandomVariation = randomVariation,
      MaximumAttempts = algorithm == RetryAlgorithm.None ? null : 3,
      MaximumDelay = algorithm == RetryAlgorithm.None ? null : delay
    };

    ValidationResult result = _validator.Validate(settings);

    Assert.True(result.IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when the algorithm is not a defined enum value.")]
  public void Given_UnknownAlgorithm_When_Validate_Then_EnumValidator()
  {
    RetrySettings settings = new() { Algorithm = (RetryAlgorithm)99 };

    ValidationResult result = _validator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(RetrySettings.Algorithm) && e.ErrorCode == "EnumValidator");
  }

  [Fact(DisplayName = "Validate: it should succeed when None has a null maximum attempt count and maximum delay.")]
  public void Given_NoneWithNullLimits_When_Validate_Then_Success()
  {
    RetrySettings settings = new() { MaximumAttempts = null, MaximumDelay = null };

    ValidationResult result = _validator.Validate(settings);

    Assert.True(result.IsValid);
  }

  [Theory(DisplayName = "Validate: it should fail when None is combined with a maximum attempt count.")]
  [InlineData(0)]
  [InlineData(1)]
  [InlineData(-1)]
  public void Given_NoneWithMaximumAttempts_When_Validate_Then_NullValidator(int maximumAttempts)
  {
    RetrySettings settings = new() { MaximumAttempts = maximumAttempts };

    ValidationResult result = _validator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(RetrySettings.MaximumAttempts) && e.ErrorCode == "NullValidator");
  }

  [Theory(DisplayName = "Validate: it should fail when None is combined with a maximum delay.")]
  [InlineData(0)]
  [InlineData(100)]
  [InlineData(-1)]
  public void Given_NoneWithMaximumDelay_When_Validate_Then_NullValidator(int maximumDelay)
  {
    RetrySettings settings = new() { MaximumDelay = maximumDelay };

    ValidationResult result = _validator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(RetrySettings.MaximumDelay) && e.ErrorCode == "NullValidator");
  }

  [Theory(DisplayName = "Validate: it should succeed when a retry algorithm has a null or positive maximum attempt count.")]
  [InlineData(null)]
  [InlineData(1)]
  [InlineData(5)]
  public void Given_ValidMaximumAttempts_When_Validate_Then_Success(int? maximumAttempts)
  {
    RetrySettings settings = CreateFixedSettings();
    settings.MaximumAttempts = maximumAttempts;

    ValidationResult result = _validator.Validate(settings);

    Assert.True(result.IsValid);
  }

  [Theory(DisplayName = "Validate: it should fail when a retry algorithm has a zero or negative maximum attempt count.")]
  [InlineData(0)]
  [InlineData(-1)]
  public void Given_InvalidMaximumAttempts_When_Validate_Then_GreaterThanValidator(int maximumAttempts)
  {
    RetrySettings settings = CreateFixedSettings();
    settings.MaximumAttempts = maximumAttempts;

    ValidationResult result = _validator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(RetrySettings.MaximumAttempts) && e.ErrorCode == "GreaterThanValidator");
  }

  [Theory(DisplayName = "Validate: it should succeed when a retry algorithm has a null maximum delay or a maximum delay at least equal to Delay.")]
  [InlineData(null)]
  [InlineData(100)]
  [InlineData(250)]
  public void Given_ValidMaximumDelay_When_Validate_Then_Success(int? maximumDelay)
  {
    RetrySettings settings = CreateFixedSettings();
    settings.MaximumDelay = maximumDelay;

    ValidationResult result = _validator.Validate(settings);

    Assert.True(result.IsValid);
  }

  [Theory(DisplayName = "Validate: it should fail when a retry algorithm has a zero or negative maximum delay.")]
  [InlineData(0)]
  [InlineData(-1)]
  public void Given_InvalidMaximumDelay_When_Validate_Then_GreaterThanValidator(int maximumDelay)
  {
    RetrySettings settings = CreateFixedSettings();
    settings.MaximumDelay = maximumDelay;

    ValidationResult result = _validator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(RetrySettings.MaximumDelay) && e.ErrorCode == "GreaterThanValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when MaximumDelay is one millisecond below Delay.")]
  public void Given_MaximumDelayBelowDelay_When_Validate_Then_GreaterThanOrEqualValidator()
  {
    RetrySettings settings = CreateFixedSettings();
    settings.MaximumDelay = 99;

    ValidationResult result = _validator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(RetrySettings.MaximumDelay) && e.ErrorCode == "GreaterThanOrEqualValidator");
  }

  [Fact(DisplayName = "Validate: it should succeed when MaximumDelay equals Delay.")]
  public void Given_MaximumDelayEqualToDelay_When_Validate_Then_Success()
  {
    RetrySettings settings = CreateFixedSettings();
    settings.MaximumDelay = settings.Delay;

    ValidationResult result = _validator.Validate(settings);

    Assert.True(result.IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when None is combined with a positive delay.")]
  public void Given_NoneWithDelay_When_Validate_Then_EqualValidator()
  {
    RetrySettings settings = new() { Algorithm = RetryAlgorithm.None, Delay = 1 };

    ValidationResult result = _validator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(RetrySettings.Delay) && e.ErrorCode == "EqualValidator");
  }

  [Fact(DisplayName = "Validate: it should succeed when a fixed retry delay is one millisecond.")]
  public void Given_FixedDelayOfOne_When_Validate_Then_Success()
  {
    RetrySettings settings = new()
    {
      Algorithm = RetryAlgorithm.Fixed,
      Delay = 1,
      MaximumAttempts = 1,
      MaximumDelay = 1
    };

    ValidationResult result = _validator.Validate(settings);

    Assert.True(result.IsValid);
  }

  [Theory(DisplayName = "Validate: it should fail when a retry algorithm other than None has a delay of zero.")]
  [InlineData(RetryAlgorithm.Fixed)]
  [InlineData(RetryAlgorithm.Linear)]
  [InlineData(RetryAlgorithm.Exponential)]
  [InlineData(RetryAlgorithm.Random)]
  public void Given_ZeroDelay_When_Validate_Then_GreaterThanValidator(RetryAlgorithm algorithm)
  {
    RetrySettings settings = new()
    {
      Algorithm = algorithm,
      Delay = 0,
      ExponentialBase = algorithm == RetryAlgorithm.Exponential ? 2 : 0,
      RandomVariation = algorithm == RetryAlgorithm.Random ? 1 : 0
    };

    ValidationResult result = _validator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(RetrySettings.Delay) && e.ErrorCode == "GreaterThanValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when ExponentialBase is not greater than one.")]
  public void Given_ExponentialBaseOfOne_When_Validate_Then_GreaterThanValidator()
  {
    RetrySettings settings = new()
    {
      Algorithm = RetryAlgorithm.Exponential,
      Delay = 100,
      ExponentialBase = 1,
      MaximumAttempts = 3,
      MaximumDelay = 200
    };

    ValidationResult result = _validator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(RetrySettings.ExponentialBase) && e.ErrorCode == "GreaterThanValidator");
  }

  [Fact(DisplayName = "Validate: it should succeed when ExponentialBase is two.")]
  public void Given_ExponentialBaseOfTwo_When_Validate_Then_Success()
  {
    RetrySettings settings = new()
    {
      Algorithm = RetryAlgorithm.Exponential,
      Delay = 100,
      ExponentialBase = 2,
      MaximumAttempts = 3,
      MaximumDelay = 400
    };

    ValidationResult result = _validator.Validate(settings);

    Assert.True(result.IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when a non-exponential algorithm has a non-zero ExponentialBase.")]
  public void Given_FixedWithExponentialBase_When_Validate_Then_EqualValidator()
  {
    RetrySettings settings = CreateFixedSettings();
    settings.ExponentialBase = 2;

    ValidationResult result = _validator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(RetrySettings.ExponentialBase) && e.ErrorCode == "EqualValidator");
  }

  [Fact(DisplayName = "Validate: it should succeed when RandomVariation is one millisecond below Delay.")]
  public void Given_RandomVariationBelowDelay_When_Validate_Then_Success()
  {
    RetrySettings settings = new()
    {
      Algorithm = RetryAlgorithm.Random,
      Delay = 100,
      RandomVariation = 99,
      MaximumAttempts = 2,
      MaximumDelay = 100
    };

    ValidationResult result = _validator.Validate(settings);

    Assert.True(result.IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when RandomVariation equals Delay.")]
  public void Given_RandomVariationEqualToDelay_When_Validate_Then_LessThanValidator()
  {
    RetrySettings settings = new()
    {
      Algorithm = RetryAlgorithm.Random,
      Delay = 100,
      RandomVariation = 100,
      MaximumAttempts = 2,
      MaximumDelay = 100
    };

    ValidationResult result = _validator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(RetrySettings.RandomVariation) && e.ErrorCode == "LessThanValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when RandomVariation is zero.")]
  public void Given_RandomVariationOfZero_When_Validate_Then_GreaterThanValidator()
  {
    RetrySettings settings = new()
    {
      Algorithm = RetryAlgorithm.Random,
      Delay = 100,
      RandomVariation = 0,
      MaximumAttempts = 2,
      MaximumDelay = 100
    };

    ValidationResult result = _validator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(RetrySettings.RandomVariation) && e.ErrorCode == "GreaterThanValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when a non-random algorithm has a non-zero RandomVariation.")]
  public void Given_LinearWithRandomVariation_When_Validate_Then_EqualValidator()
  {
    RetrySettings settings = new()
    {
      Algorithm = RetryAlgorithm.Linear,
      Delay = 100,
      RandomVariation = 10,
      MaximumAttempts = 2,
      MaximumDelay = 200
    };

    ValidationResult result = _validator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(RetrySettings.RandomVariation) && e.ErrorCode == "EqualValidator");
  }

  private static RetrySettings CreateFixedSettings() => new()
  {
    Algorithm = RetryAlgorithm.Fixed,
    Delay = 100,
    MaximumAttempts = 3,
    MaximumDelay = 100
  };
}

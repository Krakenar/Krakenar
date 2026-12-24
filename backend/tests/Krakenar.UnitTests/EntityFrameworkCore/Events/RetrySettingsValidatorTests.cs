using FluentValidation.Results;
using Krakenar.Infrastructure.Events;

namespace Krakenar.EntityFrameworkCore.Events;

[Trait(Traits.Category, Categories.Unit)]
public class RetrySettingsValidatorTests
{
  private readonly RetrySettingsValidator _validator = new();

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
      MaximumRetries = 3,
      MaximumDelay = 1000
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

  [Fact(DisplayName = "Validate: it should fail when MaximumRetries is negative.")]
  public void Given_NegativeMaximumRetries_When_Validate_Then_GreaterThanOrEqualValidator()
  {
    RetrySettings settings = new() { MaximumRetries = -1 };

    ValidationResult result = _validator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(RetrySettings.MaximumRetries) && e.ErrorCode == "GreaterThanOrEqualValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when MaximumDelay is negative.")]
  public void Given_NegativeMaximumDelay_When_Validate_Then_GreaterThanOrEqualValidator()
  {
    RetrySettings settings = new() { MaximumDelay = -1 };

    ValidationResult result = _validator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(RetrySettings.MaximumDelay) && e.ErrorCode == "GreaterThanOrEqualValidator");
  }

  [Fact(DisplayName = "Validate: it should succeed when MaximumRetries and MaximumDelay are zero.")]
  public void Given_ZeroLimits_When_Validate_Then_Success()
  {
    RetrySettings settings = new() { MaximumRetries = 0, MaximumDelay = 0 };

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

  [Fact(DisplayName = "Validate: it should fail when ExponentialBase is not greater than one.")]
  public void Given_ExponentialBaseOfOne_When_Validate_Then_GreaterThanValidator()
  {
    RetrySettings settings = new()
    {
      Algorithm = RetryAlgorithm.Exponential,
      Delay = 100,
      ExponentialBase = 1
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
      ExponentialBase = 2
    };

    ValidationResult result = _validator.Validate(settings);

    Assert.True(result.IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when a non-exponential algorithm has a non-zero ExponentialBase.")]
  public void Given_FixedWithExponentialBase_When_Validate_Then_EqualValidator()
  {
    RetrySettings settings = new()
    {
      Algorithm = RetryAlgorithm.Fixed,
      Delay = 100,
      ExponentialBase = 2
    };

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
      RandomVariation = 99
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
      RandomVariation = 100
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
      RandomVariation = 0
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
      RandomVariation = 10
    };

    ValidationResult result = _validator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(RetrySettings.RandomVariation) && e.ErrorCode == "EqualValidator");
  }
}

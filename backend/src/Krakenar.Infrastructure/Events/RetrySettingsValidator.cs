using FluentValidation;

namespace Krakenar.Infrastructure.Events;

public sealed class RetrySettingsValidator : AbstractValidator<RetrySettings>
{
  public RetrySettingsValidator()
  {
    RuleFor(x => x.Algorithm).IsInEnum();
    When(x => x.Algorithm == RetryAlgorithm.None, () => RuleFor(x => x.Delay).Equal(0))
      .Otherwise(() => RuleFor(x => x.Delay).GreaterThan(0));
    When(x => x.Algorithm == RetryAlgorithm.Exponential, () => RuleFor(x => x.ExponentialBase).GreaterThan(1))
      .Otherwise(() => RuleFor(x => x.ExponentialBase).Equal(0));
    When(x => x.Algorithm == RetryAlgorithm.Random, () => RuleFor(x => x.RandomVariation).GreaterThan(0).LessThan(x => x.Delay))
      .Otherwise(() => RuleFor(x => x.RandomVariation).Equal(0));
    RuleFor(x => x.MaximumAttempts).GreaterThan(0);
  }
}

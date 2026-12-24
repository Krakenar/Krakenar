using FluentValidation;

namespace Krakenar.Infrastructure.Events;

public sealed record RetrySettings
{
  public RetryAlgorithm Algorithm { get; set; }
  public int Delay { get; set; }
  public int ExponentialBase { get; set; }
  public int RandomVariation { get; set; }

  public int? MaximumAttempts { get; set; }
  public int? MaximumDelay { get; set; }

  public sealed class Validator : AbstractValidator<RetrySettings>
  {
    public Validator()
    {
      RuleFor(x => x.Algorithm).IsInEnum();
      When(x => x.Algorithm == RetryAlgorithm.None, () => RuleFor(x => x.Delay).Equal(0))
        .Otherwise(() => RuleFor(x => x.Delay).GreaterThan(0));
      When(x => x.Algorithm == RetryAlgorithm.Exponential, () => RuleFor(x => x.ExponentialBase).GreaterThan(1))
        .Otherwise(() => RuleFor(x => x.ExponentialBase).Equal(0));
      When(x => x.Algorithm == RetryAlgorithm.Random, () => RuleFor(x => x.RandomVariation).GreaterThan(0).LessThan(x => x.Delay))
        .Otherwise(() => RuleFor(x => x.RandomVariation).Equal(0));

      When(x => x.Algorithm == RetryAlgorithm.None, () =>
      {
        RuleFor(x => x.MaximumAttempts).Null();
        RuleFor(x => x.MaximumDelay).Null();
      }).Otherwise(() =>
      {
        RuleFor(x => x.MaximumAttempts).GreaterThan(0);
        RuleFor(x => x.MaximumDelay).GreaterThan(0).GreaterThanOrEqualTo(x => x.Delay);
      });
    }
  }
}

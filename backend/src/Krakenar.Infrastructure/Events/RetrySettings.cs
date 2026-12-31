using FluentValidation;

namespace Krakenar.Infrastructure.Events;

public sealed record RetrySettings
{
  public RetryAlgorithm Algorithm { get; set; }
  public int Delay { get; set; }
  public int ExponentialBase { get; set; }
  public double Jitter { get; set; }

  public int? MaximumAttempts { get; set; }
  public int? MaximumDelay { get; set; }

  public TimeSpan? CalculateDelay(int attempt, Random? random = null)
  {
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(attempt);
    random ??= Random.Shared;

    if (attempt >= MaximumAttempts)
    {
      return null;
    }

    double? delay = Algorithm switch
    {
      RetryAlgorithm.Exponential => Math.Pow(ExponentialBase, attempt - 1) * Delay,
      RetryAlgorithm.Fixed => Delay,
      RetryAlgorithm.Linear => (double)attempt * Delay,
      RetryAlgorithm.None => null,
      _ => throw new NotSupportedException($"The retry algorithm '{Algorithm}' is not supported."),
    };
    if (delay.HasValue && MaximumDelay.HasValue)
    {
      delay = Math.Min(delay.Value, MaximumDelay.Value);
    }
    if (delay.HasValue && Jitter > 0)
    {
      delay *= 1.0 - (Jitter * random.NextDouble());
    }
    return (delay.HasValue && double.IsFinite(delay.Value) && delay.Value < TimeSpan.MaxValue.TotalMilliseconds)
      ? TimeSpan.FromMilliseconds(delay.Value)
      : null;
  }

  public sealed class Validator : AbstractValidator<RetrySettings>
  {
    public Validator()
    {
      RuleFor(x => x.Algorithm).IsInEnum();
      When(x => x.Algorithm == RetryAlgorithm.None, () => RuleFor(x => x.Delay).Equal(0))
        .Otherwise(() => RuleFor(x => x.Delay).GreaterThan(0));
      When(x => x.Algorithm == RetryAlgorithm.Exponential, () => RuleFor(x => x.ExponentialBase).GreaterThan(1))
        .Otherwise(() => RuleFor(x => x.ExponentialBase).Equal(0));

      When(x => x.Algorithm == RetryAlgorithm.None, () =>
      {
        RuleFor(x => x.Jitter).Equal(0);
        RuleFor(x => x.MaximumAttempts).Null();
        RuleFor(x => x.MaximumDelay).Null();
      }).Otherwise(() =>
      {
        RuleFor(x => x.Jitter).GreaterThanOrEqualTo(0).LessThan(1);
        RuleFor(x => x.MaximumAttempts).GreaterThan(0);
        RuleFor(x => x.MaximumDelay).GreaterThan(0).GreaterThanOrEqualTo(x => x.Delay);
      });
    }
  }
}

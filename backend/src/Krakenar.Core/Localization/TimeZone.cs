using FluentValidation;
using Krakenar.Core.Validation;
using NodaTime;

namespace Krakenar.Core.Localization;

public sealed class TimeZone
{
  public const int MaximumLength = 32;

  public DateTimeZone DateTimeZone { get; }
  public string Id { get; }

  public TimeZone(DateTimeZone dateTimeZone)
  {
    DateTimeZone = dateTimeZone;
    Id = dateTimeZone.Id;
    new Validator().ValidateAndThrow(this);
  }

  public TimeZone(string id)
  {
    Id = id.Trim();
    new Validator().ValidateAndThrow(this);

    DateTimeZone = DateTimeZoneProviders.Tzdb.GetZoneOrNull(id) ?? throw new ArgumentOutOfRangeException(nameof(id));
  }

  public static TimeZone? TryCreate(string? value) => string.IsNullOrWhiteSpace(value) ? null : new(value);

  public override bool Equals(object? obj) => obj is TimeZone timeZone && timeZone.Id == Id;
  public override int GetHashCode() => Id.GetHashCode();
  public override string ToString() => Id;

  private sealed class Validator : AbstractValidator<TimeZone>
  {
    public Validator()
    {
      RuleFor(x => x.Id).TimeZone();
    }
  }
}

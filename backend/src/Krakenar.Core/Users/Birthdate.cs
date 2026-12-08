using FluentValidation;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Users;

public sealed class Birthdate
{
  public DateTime Value { get; }

  public Birthdate(DateTime value)
  {
    Value = value;
    new Validator().ValidateAndThrow(this);
  }

  public static Birthdate? TryCreate(DateTime? value) => value.HasValue ? new(value.Value) : null;

  public override bool Equals(object? obj) => obj is Birthdate birthdate && birthdate.Value == Value;
  public override int GetHashCode() => Value.GetHashCode();
  public override string ToString() => Value.ToString();

  private sealed class Validator : AbstractValidator<Birthdate>
  {
    public Validator()
    {
      RuleFor(x => x.Value).Past();
    }
  }
}

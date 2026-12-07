using FluentValidation;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Users;

public sealed class PersonName
{
  public const int MaximumLength = byte.MaxValue;

  public string Value { get; }

  public PersonName(string value)
  {
    Value = value.Trim();
    new Validator().ValidateAndThrow(this);
  }

  public static PersonName? TryCreate(string? value) => string.IsNullOrWhiteSpace(value) ? null : new(value);

  public override bool Equals(object? obj) => obj is PersonName personName && personName.Value == Value;
  public override int GetHashCode() => Value.GetHashCode();
  public override string ToString() => Value;

  private class Validator : AbstractValidator<PersonName>
  {
    public Validator()
    {
      RuleFor(x => x.Value).PersonName();
    }
  }
}

using FluentValidation;
using Krakenar.Core.Validation;

namespace Krakenar.Core;

public sealed class Identifier
{
  public const int MaximumLength = byte.MaxValue;

  public string Value { get; }

  public Identifier(string value)
  {
    Value = value.Trim();
    new Validator().ValidateAndThrow(this);
  }

  public static Identifier? TryCreate(string? value) => string.IsNullOrWhiteSpace(value) ? null : new(value);

  public override bool Equals(object? obj) => obj is Identifier identifier && identifier.Value == Value;
  public override int GetHashCode() => Value.GetHashCode();
  public override string ToString() => Value;

  private sealed class Validator : AbstractValidator<Identifier>
  {
    public Validator()
    {
      RuleFor(x => x.Value).Identifier();
    }
  }
}

using FluentValidation;
using Krakenar.Core.Validation;

namespace Krakenar.Core;

public sealed class CustomIdentifierValue
{
  public const int MaximumLength = byte.MaxValue;

  public string Value { get; }

  public CustomIdentifierValue(string value)
  {
    Value = value.Trim();
    new Validator().ValidateAndThrow(this);
  }

  public static CustomIdentifierValue? TryCreate(string? value) => string.IsNullOrWhiteSpace(value) ? null : new(value);

  public override bool Equals(object? obj) => obj is CustomIdentifierValue value && value.Value == Value;
  public override int GetHashCode() => Value.GetHashCode();
  public override string ToString() => Value;

  private sealed class Validator : AbstractValidator<CustomIdentifierValue>
  {
    public Validator()
    {
      RuleFor(x => x.Value).NotEmpty().CustomIdentifierValue();
    }
  }
}

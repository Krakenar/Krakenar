using FluentValidation;
using Krakenar.Core.Validation;

namespace Krakenar.Core;

public sealed class CustomAttributeValue
{
  public string Value { get; }

  public CustomAttributeValue(string value)
  {
    Value = value.Trim();
    new Validator().ValidateAndThrow(this);
  }

  public static CustomAttributeValue? TryCreate(string? value) => string.IsNullOrWhiteSpace(value) ? null : new(value);

  public override bool Equals(object? obj) => obj is CustomAttributeValue value && value.Value == Value;
  public override int GetHashCode() => Value.GetHashCode();
  public override string ToString() => Value;

  private sealed class Validator : AbstractValidator<CustomAttributeValue>
  {
    public Validator()
    {
      RuleFor(x => x.Value).CustomAttributeValue();
    }
  }
}

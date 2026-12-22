using FluentValidation;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Fields;

public sealed class FieldValue
{
  public string Value { get; }

  public FieldValue(string value)
  {
    Value = value.Trim();
    new Validator().ValidateAndThrow(this);
  }

  public override bool Equals(object? obj) => obj is FieldValue field && field.Value == Value;
  public override int GetHashCode() => Value.GetHashCode();
  public override string ToString() => Value;

  private sealed class Validator : AbstractValidator<FieldValue>
  {
    public Validator()
    {
      RuleFor(x => x.Value).FieldValue();
    }
  }
}

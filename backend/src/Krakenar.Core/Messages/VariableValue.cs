using FluentValidation;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Messages;

public sealed class VariableValue
{
  public string Value { get; }

  public VariableValue(string value)
  {
    Value = value.Trim();
    new Validator().ValidateAndThrow(this);
  }

  public static VariableValue? TryCreate(string? value) => string.IsNullOrWhiteSpace(value) ? null : new(value);

  public override bool Equals(object? obj) => obj is VariableValue value && value.Value == Value;
  public override int GetHashCode() => Value.GetHashCode();
  public override string ToString() => Value;

  private sealed class Validator : AbstractValidator<VariableValue>
  {
    public Validator()
    {
      RuleFor(x => x.Value).VariableValue();
    }
  }
}

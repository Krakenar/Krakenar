using FluentValidation;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Fields;

public sealed class Placeholder
{
  public const int MaximumLength = byte.MaxValue;

  public string Value { get; }

  public Placeholder(string value)
  {
    Value = value.Trim();
    new Validator().ValidateAndThrow(this);
  }

  public static Placeholder? TryCreate(string? value) => string.IsNullOrWhiteSpace(value) ? null : new(value);

  public override bool Equals(object? obj) => obj is Placeholder placeholder && placeholder.Value == Value;
  public override int GetHashCode() => Value.GetHashCode();
  public override string ToString() => Value;

  private sealed class Validator : AbstractValidator<Placeholder>
  {
    public Validator()
    {
      RuleFor(x => x.Value).Placeholder();
    }
  }
}

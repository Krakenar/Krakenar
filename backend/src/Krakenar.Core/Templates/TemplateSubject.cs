using FluentValidation;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Templates;

public sealed class TemplateSubject
{
  public const int MaximumLength = byte.MaxValue;

  public string Value { get; }

  public TemplateSubject(string value)
  {
    Value = value.Trim();
    new Validator().ValidateAndThrow(this);
  }

  public static TemplateSubject? TryCreate(string? value) => string.IsNullOrWhiteSpace(value) ? null : new(value);

  public override bool Equals(object? obj) => obj is TemplateSubject subject && subject.Value == Value;
  public override int GetHashCode() => Value.GetHashCode();
  public override string ToString() => Value;

  private sealed class Validator : AbstractValidator<TemplateSubject>
  {
    public Validator()
    {
      RuleFor(x => x.Value).TemplateSubject();
    }
  }
}

using FluentValidation;

namespace Krakenar.Core.Localization;

public sealed class TranslationValue
{
  public string Value { get; }

  public TranslationValue(string value)
  {
    Value = value.Trim();
    new Validator().ValidateAndThrow(this);
  }

  public static TranslationValue? TryCreate(string? value) => string.IsNullOrWhiteSpace(value) ? null : new(value);

  public override bool Equals(object? obj) => obj is TranslationValue translation && translation.Value == Value;
  public override int GetHashCode() => Value.GetHashCode();
  public override string ToString() => Value;

  private sealed class Validator : AbstractValidator<TranslationValue>
  {
    public Validator()
    {
      RuleFor(x => x.Value).NotEmpty();
    }
  }
}

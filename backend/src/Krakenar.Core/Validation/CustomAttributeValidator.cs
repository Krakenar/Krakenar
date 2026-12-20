using FluentValidation;

namespace Krakenar.Core.Validation;

public sealed class CustomAttributeValidator : AbstractValidator<KeyValuePair<string, string>>
{
  public CustomAttributeValidator()
  {
    RuleFor(x => x.Key).Identifier();
    RuleFor(x => x.Value).CustomAttributeValue();
  }
}

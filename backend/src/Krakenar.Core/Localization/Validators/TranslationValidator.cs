using FluentValidation;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Localization.Validators;

public sealed class TranslationValidator : AbstractValidator<KeyValuePair<string, string?>>
{
  public TranslationValidator()
  {
    RuleFor(x => x.Key).Identifier();
  }
}

using FluentValidation;
using Krakenar.Contracts.Localization;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Localization.Validators;

public sealed class TranslationValidator : AbstractValidator<TranslationUpdate>
{
  public TranslationValidator()
  {
    RuleFor(x => x.Key).Identifier();
  }
}

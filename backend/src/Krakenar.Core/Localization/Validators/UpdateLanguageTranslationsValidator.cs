using FluentValidation;
using Krakenar.Contracts.Localization;

namespace Krakenar.Core.Localization.Validators;

public sealed class UpdateLanguageTranslationsValidator : AbstractValidator<UpdateLanguageTranslationsPayload>
{
  public UpdateLanguageTranslationsValidator()
  {
    RuleForEach(x => x.Translations).SetValidator(new TranslationValidator());
  }
}

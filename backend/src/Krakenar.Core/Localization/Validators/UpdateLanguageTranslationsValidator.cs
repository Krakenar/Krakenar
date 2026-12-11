using FluentValidation;
using Krakenar.Contracts.Localization;

namespace Krakenar.Core.Localization.Validators;

public sealed class UpdateLanguageTranslationsValidator : AbstractValidator<UpdateLanguageTranslationsPayload>
{
  public UpdateLanguageTranslationsValidator()
  {
    RuleFor(x => x.Translations).Must(HaveUniqueKeys)
      .WithErrorCode("TranslationsValidator")
      .WithMessage("'{PropertyName}' may only contain unique translation keys.");
    RuleForEach(x => x.Translations).SetValidator(new TranslationValidator());
  }

  private static bool HaveUniqueKeys(IEnumerable<TranslationUpdate> translations)
  {
    HashSet<string> keys = new(capacity: translations.Count());
    foreach (TranslationUpdate translation in translations)
    {
      if (!keys.Add(translation.Key))
      {
        return false;
      }
    }
    return true;
  }
}

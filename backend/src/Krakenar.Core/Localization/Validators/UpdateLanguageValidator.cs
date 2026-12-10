using FluentValidation;
using Krakenar.Contracts.Localization;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Localization.Validators;

public sealed class UpdateLanguageValidator : AbstractValidator<UpdateLanguagePayload>
{
  public UpdateLanguageValidator()
  {
    When(x => !string.IsNullOrWhiteSpace(x.Locale), () => RuleFor(x => x.Locale!).Locale());
  }
}

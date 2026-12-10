using FluentValidation;
using Krakenar.Contracts.Localization;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Localization.Validators;

public sealed class CreateOrReplaceLanguageValidator : AbstractValidator<CreateOrReplaceLanguagePayload>
{
  public CreateOrReplaceLanguageValidator()
  {
    RuleFor(x => x.Locale).Locale();
  }
}

using FluentValidation;
using Krakenar.Contracts.ApiKeys;
using Krakenar.Core.Validation;

namespace Krakenar.Core.ApiKeys.Validators;

public sealed class CreateOrReplaceApiKeyValidator : AbstractValidator<CreateOrReplaceApiKeyPayload>
{
  public CreateOrReplaceApiKeyValidator()
  {
    RuleFor(x => x.DisplayName).DisplayName();
    When(x => !string.IsNullOrWhiteSpace(x.Description), () => RuleFor(x => x.Description!).Description());

    RuleFor(x => x.CustomAttributes).CustomAttributes();
    RuleForEach(x => x.CustomAttributes).SetValidator(new CustomAttributeValidator());
  }
}

using FluentValidation;
using FluentValidation.Results;
using Krakenar.Contracts.Realms;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Realms.Validators;

public sealed class CreateOrReplaceRealmValidator : AbstractValidator<CreateOrReplaceRealmPayload>
{
  public CreateOrReplaceRealmValidator()
  {
    RuleFor(x => x.UniqueSlug).Slug();
    When(x => !string.IsNullOrWhiteSpace(x.DisplayName), () => RuleFor(x => x.DisplayName!).DisplayName());
    When(x => !string.IsNullOrWhiteSpace(x.Description), () => RuleFor(x => x.Description!).Description());

    RuleFor(x => x.CustomAttributes); // TODO(fpion): implement
    RuleForEach(x => x.CustomAttributes).SetValidator(new CustomAttributeValidator());
  }

  public void ValidateAndThrow(CreateOrReplaceRealmPayload payload)
  {
    ValidationResult result = Validate(payload);
    if (!result.IsValid)
    {
      // TODO(fpion): implement
    }
  }
}

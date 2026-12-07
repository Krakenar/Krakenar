using FluentValidation;
using Krakenar.Contracts.Settings;
using Krakenar.Contracts.Users;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Users.Validators;

public class CreateOrReplaceUserValidator : AbstractValidator<CreateOrReplaceUserPayload>
{
  public CreateOrReplaceUserValidator(IUniqueNameSettings uniqueNameSettings)
  {
    RuleFor(x => x.UniqueName).UniqueName(uniqueNameSettings);

    // TODO(fpion): complete me!

    RuleFor(x => x.CustomAttributes).CustomAttributes();
    RuleForEach(x => x.CustomAttributes).SetValidator(new CustomAttributeValidator());
  }
}

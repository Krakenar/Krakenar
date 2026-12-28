using FluentValidation;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Settings;
using Krakenar.Core.Fields.Validators;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Contents.Validators;

public sealed class CreateOrReplaceContentValidator : AbstractValidator<CreateOrReplaceContentPayload>
{
  public CreateOrReplaceContentValidator(IUniqueNameSettings uniqueNameSettings)
  {
    RuleFor(x => x.ContentType).NotEmpty().MaximumLength(UniqueName.MaximumLength);

    RuleFor(x => x.UniqueName).UniqueName(uniqueNameSettings);
    When(x => !string.IsNullOrWhiteSpace(x.DisplayName), () => RuleFor(x => x.DisplayName!).DisplayName());
    When(x => !string.IsNullOrWhiteSpace(x.Description), () => RuleFor(x => x.Description!).Description());

    RuleForEach(x => x.FieldValues).SetValidator(new FieldValueValidator());
  }
}

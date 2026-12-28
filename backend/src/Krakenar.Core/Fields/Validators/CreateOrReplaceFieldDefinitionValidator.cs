using FluentValidation;
using Krakenar.Contracts.Fields;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Fields.Validators;

public sealed class CreateOrReplaceFieldDefinitionValidator : AbstractValidator<CreateOrReplaceFieldDefinitionPayload>
{
  public CreateOrReplaceFieldDefinitionValidator()
  {
    RuleFor(x => x.FieldType).NotEmpty().MaximumLength(UniqueName.MaximumLength);

    RuleFor(x => x.UniqueName).Identifier();
    When(x => !string.IsNullOrWhiteSpace(x.DisplayName), () => RuleFor(x => x.DisplayName!).DisplayName());
    When(x => !string.IsNullOrWhiteSpace(x.Description), () => RuleFor(x => x.Description!).Description());
    When(x => !string.IsNullOrWhiteSpace(x.Placeholder), () => RuleFor(x => x.Placeholder!).Placeholder());
  }
}

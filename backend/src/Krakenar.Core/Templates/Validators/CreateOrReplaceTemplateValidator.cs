using FluentValidation;
using Krakenar.Contracts.Settings;
using Krakenar.Contracts.Templates;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Templates.Validators;

public sealed class CreateOrReplaceTemplateValidator : AbstractValidator<CreateOrReplaceTemplatePayload>
{
  public CreateOrReplaceTemplateValidator(IUniqueNameSettings uniqueNameSettings)
  {
    RuleFor(x => x.UniqueName).UniqueName(uniqueNameSettings);
    When(x => !string.IsNullOrWhiteSpace(x.DisplayName), () => RuleFor(x => x.DisplayName!).DisplayName());
    When(x => !string.IsNullOrWhiteSpace(x.Description), () => RuleFor(x => x.Description!).Description());

    When(x => !string.IsNullOrWhiteSpace(x.Subject), () => RuleFor(x => x.Subject!).TemplateSubject());
    RuleFor(x => x.Content).SetValidator(new TemplateContentValidator());
  }
}

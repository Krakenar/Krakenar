using FluentValidation;
using Krakenar.Contracts.Settings;
using Krakenar.Contracts.Templates;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Templates.Validators;

public sealed class UpdateTemplateValidator : AbstractValidator<UpdateTemplatePayload>
{
  public UpdateTemplateValidator(IUniqueNameSettings uniqueNameSettings)
  {
    When(x => !string.IsNullOrWhiteSpace(x.UniqueName), () => RuleFor(x => x.UniqueName!).UniqueName(uniqueNameSettings));
    When(x => !string.IsNullOrWhiteSpace(x.DisplayName?.Value), () => RuleFor(x => x.DisplayName!.Value!).DisplayName());
    When(x => !string.IsNullOrWhiteSpace(x.Description?.Value), () => RuleFor(x => x.Description!.Value!).Description());

    When(x => !string.IsNullOrWhiteSpace(x.Subject?.Value), () => RuleFor(x => x.Subject!.Value!).TemplateSubject());
    When(x => x.Content is not null, () => RuleFor(x => x.Content!).SetValidator(new TemplateContentValidator()));
  }
}

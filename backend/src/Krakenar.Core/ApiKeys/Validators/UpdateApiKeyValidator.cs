using FluentValidation;
using Krakenar.Contracts.ApiKeys;
using Krakenar.Core.Validation;

namespace Krakenar.Core.ApiKeys.Validators;

internal sealed class UpdateApiKeyValidator : AbstractValidator<UpdateApiKeyPayload>
{
  public UpdateApiKeyValidator()
  {
    When(x => !string.IsNullOrWhiteSpace(x.DisplayName), () => RuleFor(x => x.DisplayName!).DisplayName());
    When(x => !string.IsNullOrWhiteSpace(x.Description?.Value), () => RuleFor(x => x.Description!.Value!).Description());

    When(x => x.CustomAttributes is not null, () => RuleFor(x => x.CustomAttributes!).CustomAttributes());
  }
}

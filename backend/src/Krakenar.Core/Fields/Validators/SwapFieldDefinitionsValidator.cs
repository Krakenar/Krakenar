using FluentValidation;
using Krakenar.Contracts.Fields;

namespace Krakenar.Core.Fields.Validators;

public sealed class SwapFieldDefinitionsValidator : AbstractValidator<SwapFieldDefinitionsPayload>
{
  public SwapFieldDefinitionsValidator()
  {
    RuleFor(x => x.First).NotEmpty();
    RuleFor(x => x.Second).NotEmpty().NotEqual(x => x.First);
  }
}

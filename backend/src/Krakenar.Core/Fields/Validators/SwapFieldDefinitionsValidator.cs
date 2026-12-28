using FluentValidation;
using Krakenar.Contracts.Fields;

namespace Krakenar.Core.Fields.Validators;

public sealed class SwapFieldDefinitionsValidator : AbstractValidator<SwapFieldDefinitionsPayload>
{
  public SwapFieldDefinitionsValidator()
  {
    RuleFor(x => x.First).NotEmpty().MaximumLength(Identifier.MaximumLength);
    RuleFor(x => x.Second).NotEmpty().MaximumLength(Identifier.MaximumLength).NotEqual(x => x.First);
  }
}

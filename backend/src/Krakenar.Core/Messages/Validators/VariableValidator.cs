using FluentValidation;
using Krakenar.Contracts.Messages;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Messages.Validators;

public sealed class VariableValidator : AbstractValidator<VariableDto>
{
  public VariableValidator()
  {
    RuleFor(x => x.Key).Identifier();
    RuleFor(x => x.Value).VariableValue();
  }
}

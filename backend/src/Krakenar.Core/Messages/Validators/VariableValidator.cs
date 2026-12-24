using FluentValidation;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Messages.Validators;

public sealed class VariableValidator : AbstractValidator<KeyValuePair<string, string>>
{
  public VariableValidator()
  {
    RuleFor(x => x.Key).Identifier();
    RuleFor(x => x.Value).VariableValue();
  }
}

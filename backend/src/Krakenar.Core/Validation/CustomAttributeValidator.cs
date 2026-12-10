using FluentValidation;
using Krakenar.Contracts;

namespace Krakenar.Core.Validation;

public sealed class CustomAttributeValidator : AbstractValidator<CustomAttributeDto>
{
  public CustomAttributeValidator()
  {
    RuleFor(x => x.Key).Identifier();
    RuleFor(x => x.Value).CustomAttributeValue();
  }
}

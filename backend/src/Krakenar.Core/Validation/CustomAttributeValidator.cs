using FluentValidation;
using Krakenar.Contracts;

namespace Krakenar.Core.Validation;

public class CustomAttributeValidator : AbstractValidator<CustomAttributeDto>
{
  public CustomAttributeValidator()
  {
    RuleFor(x => x.Key).Identifier();
    RuleFor(x => x.Value).NotEmpty();
  }
}

using FluentValidation;
using Krakenar.Contracts;

namespace Krakenar.Core.Validation;

public sealed class CustomIdentifierValidator : AbstractValidator<CustomIdentifierDto>
{
  public CustomIdentifierValidator()
  {
    RuleFor(x => x.Key).Identifier();
    RuleFor(x => x.Value).NotEmpty().MaximumLength(byte.MaxValue);
  }
}

using FluentValidation;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Fields.Validators;

public sealed class FieldValueValidator : AbstractValidator<KeyValuePair<string, string>>
{
  public FieldValueValidator()
  {
    RuleFor(x => x.Key).NotEmpty().MaximumLength(Identifier.MaximumLength);
    RuleFor(x => x.Value).FieldValue();
  }
}

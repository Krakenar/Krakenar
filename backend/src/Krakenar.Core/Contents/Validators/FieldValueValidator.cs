using FluentValidation;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Contents.Validators;

public sealed class FieldValueValidator : AbstractValidator<KeyValuePair<string, string>>
{
  public FieldValueValidator()
  {
    RuleFor(x => x.Key).NotEmpty();
    RuleFor(x => x.Value).FieldValue();
  }
}

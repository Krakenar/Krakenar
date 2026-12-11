using FluentValidation;
using Krakenar.Contracts.Templates;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Templates.Validators;

public sealed class TemplateContentValidator : AbstractValidator<ITemplateContent>
{
  public TemplateContentValidator()
  {
    RuleFor(x => x.Type).TemplateContentType();
    RuleFor(x => x.Text).NotEmpty();
  }
}

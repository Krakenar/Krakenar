using FluentValidation;
using Krakenar.Contracts.Templates;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Templates.Validators;

public sealed class SearchTemplatesValidator : AbstractValidator<SearchTemplatesPayload>
{
  public SearchTemplatesValidator()
  {
    Include(new BaseValidator());

    When(x => !string.IsNullOrWhiteSpace(x.ContentType), () => RuleFor(x => x.ContentType!).TemplateContentType());
  }

  private sealed class BaseValidator : SearchValidator<TemplateSort>;
}

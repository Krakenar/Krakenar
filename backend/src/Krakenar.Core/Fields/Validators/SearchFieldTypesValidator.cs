using FluentValidation;
using Krakenar.Contracts.Fields;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Fields.Validators;

public sealed class SearchFieldTypesValidator : AbstractValidator<SearchFieldTypesPayload>
{
  public SearchFieldTypesValidator()
  {
    Include(new SearchValidator<FieldTypeSort>());

    When(x => x.DataType.HasValue, () => RuleFor(x => x.DataType!.Value).IsInEnum());
  }
}

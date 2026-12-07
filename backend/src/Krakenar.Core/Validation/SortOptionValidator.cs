using FluentValidation;
using Krakenar.Contracts.Search;

namespace Krakenar.Core.Validation;

public class SortOptionValidator<T> : AbstractValidator<SortOption<T>> where T : struct, Enum
{
  public SortOptionValidator()
  {
    RuleFor(x => x.Field).IsInEnum();
    RuleFor(x => x.Direction).IsInEnum();
  }
}

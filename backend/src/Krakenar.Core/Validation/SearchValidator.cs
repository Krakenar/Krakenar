using FluentValidation;
using Krakenar.Contracts.Search;

namespace Krakenar.Core.Validation;

public abstract class SearchValidator<T> : AbstractValidator<SearchPayload<T>> where T : struct, Enum
{
  public const int MaximumIdCount = 100;
  public const int MaximumSortCount = 3;
  public const int MaximumLimit = 100;

  protected SearchValidator()
  {
    RuleFor(x => x.Ids).Must(ids => ids.Count <= MaximumIdCount)
        .WithErrorCode("IdsValidator")
        .WithMessage($"'{{PropertyName}}' may only include up to {MaximumIdCount} identifiers.");
    RuleFor(x => x.Search).SetValidator(new TextSearchValidator());

    RuleFor(x => x.Sort).Must(options => options.Count <= MaximumSortCount)
      .WithErrorCode("MaximumSortValidator")
      .WithMessage($"'{{PropertyName}}' may only include up to {MaximumSortCount} options.");
    RuleFor(x => x.Sort).Must(HaveUniqueFields)
      .WithErrorCode("UniqueSortValidator")
      .WithMessage($"'{{PropertyName}}' may not contain duplicate fields.");
    RuleForEach(x => x.Sort).SetValidator(new SortOptionValidator<T>());

    RuleFor(x => x.Offset).GreaterThanOrEqualTo(0);
    RuleFor(x => x.Limit).InclusiveBetween(0, MaximumLimit);
  }

  protected virtual bool HaveUniqueFields(IReadOnlyCollection<SortOption<T>> options)
  {
    HashSet<T> fields = new(options.Count);
    foreach (SortOption<T> option in options)
    {
      if (!fields.Add(option.Field))
      {
        return false;
      }
    }
    return true;
  }
}

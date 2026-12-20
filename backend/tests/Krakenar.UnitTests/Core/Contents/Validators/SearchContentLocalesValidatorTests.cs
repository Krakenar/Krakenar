using FluentValidation.Results;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Search;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Contents.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class SearchContentLocalesValidatorTests
{
  private readonly SearchContentLocalesValidator _validator = new();

  [Fact(DisplayName = "It should accept a valid search payload.")]
  public void Given_ValidPayload_When_Validate_Then_Valid()
  {
    SearchContentLocalesPayload payload = new()
    {
      ContentTypeId = Guid.NewGuid(),
      LanguageId = Guid.NewGuid(),
      Offset = 0,
      Limit = SearchValidator<ContentSort>.MaximumLimit
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should accept a zero limit.")]
  public void Given_ZeroLimit_When_Validate_Then_Valid()
  {
    SearchContentLocalesPayload payload = new() { Limit = 0 };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should reject a negative offset.")]
  public void Given_NegativeOffset_When_Validate_Then_Error()
  {
    SearchContentLocalesPayload payload = new() { Offset = -1 };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.Offset) && error.ErrorCode == "GreaterThanOrEqualValidator");
  }

  [Fact(DisplayName = "It should reject a limit above the maximum.")]
  public void Given_OverMaxLimit_When_Validate_Then_Error()
  {
    SearchContentLocalesPayload payload = new() { Limit = SearchValidator<ContentSort>.MaximumLimit + 1 };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.Limit) && error.ErrorCode == "InclusiveBetweenValidator");
  }

  [Fact(DisplayName = "It should accept the maximum identifier count.")]
  public void Given_MaxIds_When_Validate_Then_Valid()
  {
    SearchContentLocalesPayload payload = new()
    {
      Ids = Enumerable.Range(0, SearchValidator<ContentSort>.MaximumIdCount).Select(_ => Guid.NewGuid()).ToList()
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should reject too many identifiers.")]
  public void Given_OverMaxIds_When_Validate_Then_Error()
  {
    SearchContentLocalesPayload payload = new()
    {
      Ids = Enumerable.Range(0, SearchValidator<ContentSort>.MaximumIdCount + 1).Select(_ => Guid.NewGuid()).ToList()
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.Ids) && error.ErrorCode == "IdsValidator");
  }

  [Fact(DisplayName = "It should reject too many sort options.")]
  public void Given_OverMaxSort_When_Validate_Then_Error()
  {
    SearchContentLocalesPayload payload = new()
    {
      Sort =
      [
        new SortOption<ContentSort>(ContentSort.CreatedOn),
        new SortOption<ContentSort>(ContentSort.DisplayName),
        new SortOption<ContentSort>(ContentSort.UniqueName),
        new SortOption<ContentSort>(ContentSort.UpdatedOn)
      ]
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.Sort) && error.ErrorCode == "MaximumSortValidator");
  }

  [Fact(DisplayName = "It should reject duplicate sort fields.")]
  public void Given_DuplicateSort_When_Validate_Then_Error()
  {
    SearchContentLocalesPayload payload = new()
    {
      Sort =
      [
        new SortOption<ContentSort>(ContentSort.UniqueName),
        new SortOption<ContentSort>(ContentSort.UniqueName, SortDirection.Descending)
      ]
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.Sort) && error.ErrorCode == "UniqueSortValidator");
  }
}

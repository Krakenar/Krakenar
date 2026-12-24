using FluentValidation.Results;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Search;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Contents.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class SearchPublishedContentsValidatorTests
{
  private readonly SearchPublishedContentsValidator _validator = new();

  [Fact(DisplayName = "It should accept a valid search payload.")]
  public void Given_ValidPayload_When_Validate_Then_Valid()
  {
    SearchPublishedContentsPayload payload = new()
    {
      ContentTypeId = Guid.NewGuid(),
      LanguageId = Guid.NewGuid(),
      Offset = 0,
      Limit = SearchValidator<PublishedContentSort>.MaximumLimit
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should accept a zero limit.")]
  public void Given_ZeroLimit_When_Validate_Then_Valid()
  {
    SearchPublishedContentsPayload payload = new() { Limit = 0 };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should reject a negative offset.")]
  public void Given_NegativeOffset_When_Validate_Then_Error()
  {
    SearchPublishedContentsPayload payload = new() { Offset = -1 };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.Offset) && error.ErrorCode == "GreaterThanOrEqualValidator");
  }

  [Fact(DisplayName = "It should reject a limit above the maximum.")]
  public void Given_OverMaxLimit_When_Validate_Then_Error()
  {
    SearchPublishedContentsPayload payload = new() { Limit = SearchValidator<PublishedContentSort>.MaximumLimit + 1 };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.Limit) && error.ErrorCode == "InclusiveBetweenValidator");
  }

  [Fact(DisplayName = "It should accept the maximum identifier count.")]
  public void Given_MaxIds_When_Validate_Then_Valid()
  {
    SearchPublishedContentsPayload payload = new()
    {
      Ids = Enumerable.Range(0, SearchValidator<PublishedContentSort>.MaximumIdCount).Select(_ => Guid.NewGuid()).ToList()
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should reject too many identifiers.")]
  public void Given_OverMaxIds_When_Validate_Then_Error()
  {
    SearchPublishedContentsPayload payload = new()
    {
      Ids = Enumerable.Range(0, SearchValidator<PublishedContentSort>.MaximumIdCount + 1).Select(_ => Guid.NewGuid()).ToList()
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.Ids) && error.ErrorCode == "IdsValidator");
  }

  [Fact(DisplayName = "It should reject too many sort options.")]
  public void Given_OverMaxSort_When_Validate_Then_Error()
  {
    SearchPublishedContentsPayload payload = new()
    {
      Sort =
      [
        new SortOption<PublishedContentSort>(PublishedContentSort.DisplayName),
        new SortOption<PublishedContentSort>(PublishedContentSort.PublishedOn),
        new SortOption<PublishedContentSort>(PublishedContentSort.UniqueName),
        new SortOption<PublishedContentSort>(PublishedContentSort.DisplayName)
      ]
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.Sort) && error.ErrorCode == "MaximumSortValidator");
  }

  [Fact(DisplayName = "It should reject duplicate sort fields.")]
  public void Given_DuplicateSort_When_Validate_Then_Error()
  {
    SearchPublishedContentsPayload payload = new()
    {
      Sort =
      [
        new SortOption<PublishedContentSort>(PublishedContentSort.UniqueName),
        new SortOption<PublishedContentSort>(PublishedContentSort.UniqueName, SortDirection.Descending)
      ]
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.Sort) && error.ErrorCode == "UniqueSortValidator");
  }

  [Fact(DisplayName = "It should reject a search term that is too short.")]
  public void Given_ShortSearchTerm_When_Validate_Then_Error()
  {
    SearchPublishedContentsPayload payload = new()
    {
      Search = new TextSearch(["a"], SearchMode.All)
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, error => error.ErrorCode == "MinimumTermLengthValidator");
  }
}

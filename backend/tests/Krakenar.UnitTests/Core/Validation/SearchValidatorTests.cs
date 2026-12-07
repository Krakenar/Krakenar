using Bogus;
using Krakenar.Contracts.Search;
using ValidationResult = FluentValidation.Results.ValidationResult;

namespace Krakenar.Core.Validation;

[Trait(Traits.Category, Categories.Unit)]
public class SearchValidatorTests
{
  private readonly Faker _faker = new();
  private readonly SampleSearchValidator _validator = new();

  [Fact(DisplayName = "It should accept an empty search.")]
  public void Given_Empty_When_Validate_Then_Valid()
  {
    Assert.True(_validator.Validate(new SearchPayload<SampleSort>()).IsValid);
  }

  [Fact(DisplayName = "It should accept a search at the maximum size.")]
  public void Given_MaximumSize_When_Validate_Then_Valid()
  {
    SearchPayload<SampleSort> payload = new()
    {
      Ids = Enumerable.Range(0, SearchValidator<SampleSort>.MaximumIdCount).Select(_ => _faker.Random.Guid()).ToList(),
      Search = new TextSearch([_faker.Random.String2(TextSearchValidator.MinimumLength)], SearchMode.All),
      Sort =
      [
        new SortOption<SampleSort>(SampleSort.Alpha),
        new SortOption<SampleSort>(SampleSort.Beta, SortDirection.Descending),
        new SortOption<SampleSort>(SampleSort.Gamma)
      ],
      Offset = _faker.Random.Int(0, 25),
      Limit = SearchValidator<SampleSort>.MaximumLimit
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should reject too many identifiers.")]
  public void Given_TooManyIds_When_Validate_Then_IdsValidator()
  {
    SearchPayload<SampleSort> payload = new()
    {
      Ids = Enumerable.Range(0, SearchValidator<SampleSort>.MaximumIdCount + 1).Select(_ => _faker.Random.Guid()).ToList()
    };

    AssertError(payload, "IdsValidator", "Ids");
  }

  [Fact(DisplayName = "It should reject too many sort options and duplicate fields.")]
  public void Given_InvalidSort_When_Validate_Then_SortValidators()
  {
    SearchPayload<SampleSort> payload = new()
    {
      Sort =
      [
        new SortOption<SampleSort>(SampleSort.Alpha),
        new SortOption<SampleSort>(SampleSort.Alpha, SortDirection.Descending),
        new SortOption<SampleSort>(SampleSort.Beta),
        new SortOption<SampleSort>(SampleSort.Gamma)
      ]
    };

    ValidationResult result = _validator.Validate(payload);
    Assert.Contains(result.Errors, error => error.ErrorCode == "MaximumSortValidator" && error.PropertyName == "Sort");
    Assert.Contains(result.Errors, error => error.ErrorCode == "UniqueSortValidator" && error.PropertyName == "Sort");
  }

  [Fact(DisplayName = "It should reject a sort option that is not defined.")]
  public void Given_UndefinedSort_When_Validate_Then_EnumValidator()
  {
    SearchPayload<SampleSort> payload = new()
    {
      Sort = [new SortOption<SampleSort>((SampleSort)99, (SortDirection)99)]
    };

    ValidationResult result = _validator.Validate(payload);
    Assert.Contains(result.Errors, error => error.ErrorCode == "EnumValidator" && error.PropertyName == "Sort[0].Field");
    Assert.Contains(result.Errors, error => error.ErrorCode == "EnumValidator" && error.PropertyName == "Sort[0].Direction");
  }

  [Theory(DisplayName = "It should reject an offset or a limit outside the allowed range.")]
  [InlineData(-1, 0, "GreaterThanOrEqualValidator", "Offset")]
  [InlineData(0, -1, "InclusiveBetweenValidator", "Limit")]
  [InlineData(0, 101, "InclusiveBetweenValidator", "Limit")]
  public void Given_InvalidPaging_When_Validate_Then_Invalid(int offset, int limit, string errorCode, string propertyName)
  {
    SearchPayload<SampleSort> payload = new()
    {
      Offset = offset,
      Limit = limit
    };

    AssertError(payload, errorCode, propertyName);
  }

  [Fact(DisplayName = "It should reject a text search that is not valid.")]
  public void Given_InvalidTextSearch_When_Validate_Then_TermValidator()
  {
    SearchPayload<SampleSort> payload = new()
    {
      Search = new TextSearch(["a"])
    };

    AssertError(payload, "MinimumTermLengthValidator", "Search.Terms[0]");
  }

  [Fact(DisplayName = "It should allow duplicate identifiers and an offset without an upper bound.")]
  public void Given_DuplicateIdsAndLargeOffset_When_Validate_Then_Valid()
  {
    Guid id = _faker.Random.Guid();
    SearchPayload<SampleSort> payload = new()
    {
      Ids = Enumerable.Repeat(id, SearchValidator<SampleSort>.MaximumIdCount).ToList(),
      Offset = int.MaxValue,
      Limit = 1
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should reject duplicate sort fields without calling them too many.")]
  public void Given_TwoDuplicateSorts_When_Validate_Then_UniqueSortOnly()
  {
    SearchPayload<SampleSort> payload = new()
    {
      Sort =
      [
        new SortOption<SampleSort>(SampleSort.Alpha),
        new SortOption<SampleSort>(SampleSort.Alpha, SortDirection.Descending)
      ]
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, error => error.ErrorCode == "UniqueSortValidator" && error.PropertyName == "Sort");
    Assert.DoesNotContain(result.Errors, error => error.ErrorCode == "MaximumSortValidator");
  }

  [Fact(DisplayName = "It should reject a null payload.")]
  public void Given_Null_When_Validate_Then_InvalidOperationException()
  {
    SearchPayload<SampleSort> payload = null!;

    var exception = Assert.Throws<InvalidOperationException>(() => _validator.Validate(payload));
    Assert.Equal("Cannot pass a null model to Validate/ValidateAsync. The root model must be non-null.", exception.Message);
  }

  private void AssertError(SearchPayload<SampleSort> payload, string errorCode, string propertyName)
  {
    ValidationResult result = _validator.Validate(payload);
    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, error => error.ErrorCode == errorCode && error.PropertyName == propertyName);
  }

  private sealed class SampleSearchValidator : SearchValidator<SampleSort>
  {
  }

  private enum SampleSort
  {
    Alpha,
    Beta,
    Gamma,
    Delta
  }
}

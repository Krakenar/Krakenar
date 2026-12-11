using FluentValidation.Results;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Senders;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Senders.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class SearchSendersValidatorTests
{
  private readonly SearchSendersValidator _validator = new();

  [Fact(DisplayName = "Validate: it should succeed for empty payload, valid Kind/Provider, and boundary Limit values.")]
  public void Given_ValidPayloads_When_Validate_Then_Valid()
  {
    SearchSendersPayload empty = new();
    SearchSendersPayload filtered = new()
    {
      Kind = SenderKind.Email,
      Provider = SenderProvider.SendGrid,
      Sort = [new SortOption<SenderSort>(SenderSort.EmailAddress)],
      Offset = 0,
      Limit = SearchValidator<SenderSort>.MaximumLimit
    };

    Assert.True(_validator.Validate(empty).IsValid);
    Assert.True(_validator.Validate(filtered).IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail for invalid Kind, invalid Provider, duplicate Sort, and Limit over maximum.")]
  public void Given_InvalidPayload_When_Validate_Then_Invalid()
  {
    SearchSendersPayload payload = new()
    {
      Kind = (SenderKind)(-1),
      Provider = (SenderProvider)999,
      Sort =
      [
        new SortOption<SenderSort>(SenderSort.DisplayName),
        new SortOption<SenderSort>(SenderSort.DisplayName, SortDirection.Descending)
      ],
      Limit = SearchValidator<SenderSort>.MaximumLimit + 1
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(SearchSendersPayload.Kind) && e.ErrorCode == "EnumValidator");
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(SearchSendersPayload.Provider) && e.ErrorCode == "EnumValidator");
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(SearchSendersPayload.Sort) && e.ErrorCode == "UniqueSortValidator");
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(SearchSendersPayload.Limit) && e.ErrorCode == "InclusiveBetweenValidator");
  }
}

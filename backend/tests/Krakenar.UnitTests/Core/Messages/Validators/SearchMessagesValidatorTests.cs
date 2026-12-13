using FluentValidation.Results;
using Krakenar.Contracts.Messages;
using Krakenar.Contracts.Search;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Messages.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class SearchMessagesValidatorTests
{
  private readonly SearchMessagesValidator _validator = new();

  [Fact(DisplayName = "Validate: it should succeed for empty payload, valid Status, and boundary Limit values.")]
  public void Given_ValidPayloads_When_Validate_Then_Valid()
  {
    SearchMessagesPayload empty = new();
    SearchMessagesPayload filtered = new()
    {
      SenderId = Guid.NewGuid(),
      TemplateId = Guid.NewGuid(),
      UserId = Guid.NewGuid(),
      IsDemo = true,
      Status = MessageStatus.Failed,
      Sort = [new SortOption<MessageSort>(MessageSort.CreatedOn)],
      Offset = 0,
      Limit = SearchValidator<MessageSort>.MaximumLimit
    };

    Assert.True(_validator.Validate(empty).IsValid);
    Assert.True(_validator.Validate(filtered).IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail for invalid Status, duplicate Sort, and Limit over maximum.")]
  public void Given_InvalidPayload_When_Validate_Then_Invalid()
  {
    SearchMessagesPayload payload = new()
    {
      Status = (MessageStatus)(-1),
      Sort =
      [
        new SortOption<MessageSort>(MessageSort.UpdatedOn),
        new SortOption<MessageSort>(MessageSort.UpdatedOn, SortDirection.Descending)
      ],
      Limit = SearchValidator<MessageSort>.MaximumLimit + 1
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(SearchMessagesPayload.Status) && e.ErrorCode == "EnumValidator");
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(SearchMessagesPayload.Sort) && e.ErrorCode == "UniqueSortValidator");
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(SearchMessagesPayload.Limit) && e.ErrorCode == "InclusiveBetweenValidator");
  }

  [Fact(DisplayName = "Validate: it should accept Limit at zero and reject a negative Offset.")]
  public void Given_LimitAndOffsetBoundaries_When_Validate_Then_BoundaryEnforced()
  {
    SearchMessagesPayload zeroLimit = new() { Limit = 0 };
    SearchMessagesPayload negativeOffset = new() { Offset = -1 };

    Assert.True(_validator.Validate(zeroLimit).IsValid);

    ValidationResult offsetResult = _validator.Validate(negativeOffset);
    Assert.False(offsetResult.IsValid);
    Assert.Contains(offsetResult.Errors, e => e.PropertyName == nameof(SearchMessagesPayload.Offset) && e.ErrorCode == "GreaterThanOrEqualValidator");
  }
}

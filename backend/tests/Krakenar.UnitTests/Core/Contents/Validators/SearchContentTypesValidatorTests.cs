using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Search;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Contents.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class SearchContentTypesValidatorTests
{
  private readonly SearchContentTypesValidator _validator = new();

  [Fact(DisplayName = "Validate: it should succeed for a valid payload.")]
  public void Given_ValidPayload_When_Validate_Then_Valid()
  {
    SearchContentTypesPayload payload = new()
    {
      IsInvariant = true,
      Sort = [new SortOption<ContentTypeSort>(ContentTypeSort.UniqueName)]
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when the limit exceeds the maximum.")]
  public void Given_LimitTooHigh_When_Validate_Then_Invalid()
  {
    SearchContentTypesPayload payload = new() { Limit = SearchValidator<ContentTypeSort>.MaximumLimit + 1 };

    FluentValidation.Results.ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, e => e.PropertyName == "Limit" && e.ErrorCode == "InclusiveBetweenValidator");
  }
}

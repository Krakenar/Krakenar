using FluentValidation.Results;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Search;

namespace Krakenar.Core.Fields.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class SearchFieldTypesValidatorTests
{
  private readonly SearchFieldTypesValidator _validator = new();

  [Fact(DisplayName = "Validate: it should succeed for a valid payload.")]
  public void Given_ValidPayload_When_Validate_Then_Valid()
  {
    SearchFieldTypesPayload payload = new()
    {
      DataType = DataType.Select,
      Sort = [new SortOption<FieldTypeSort>(FieldTypeSort.UniqueName)]
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.True(result.IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when DataType is undefined.")]
  public void Given_UndefinedDataType_When_Validate_Then_Invalid()
  {
    SearchFieldTypesPayload payload = new() { DataType = (DataType)(-1) };

    ValidationResult result = _validator.Validate(payload);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == "DataType.Value" || e.PropertyName == nameof(SearchFieldTypesPayload.DataType));
  }
}

using FluentValidation.Results;
using Krakenar.Contracts.Search;

namespace Krakenar.Core.Validation;

[Trait(Traits.Category, Categories.Unit)]
public class SortOptionValidatorTests
{
  private readonly SortOptionValidator<SampleSort> _validator = new();

  [Fact(DisplayName = "It should accept a defined field and direction.")]
  public void Given_SortOption_When_Validate_Then_Valid()
  {
    SortOption<SampleSort> option = new(SampleSort.Beta, SortDirection.Descending);

    Assert.True(_validator.Validate(option).IsValid);
  }

  [Fact(DisplayName = "It should reject a field or a direction that is not defined.")]
  public void Given_Undefined_When_Validate_Then_EnumValidator()
  {
    SortOption<SampleSort> option = new()
    {
      Field = (SampleSort)42,
      Direction = (SortDirection)42
    };

    ValidationResult result = _validator.Validate(option);

    Assert.Contains(result.Errors, error => error.ErrorCode == "EnumValidator" && error.PropertyName == "Field");
    Assert.Contains(result.Errors, error => error.ErrorCode == "EnumValidator" && error.PropertyName == "Direction");
  }

  [Fact(DisplayName = "It should accept the default field and direction.")]
  public void Given_Default_When_Validate_Then_Valid()
  {
    Assert.True(_validator.Validate(new SortOption<SampleSort>()).IsValid);
  }

  [Fact(DisplayName = "It should reject a null sort option.")]
  public void Given_Null_When_Validate_Then_InvalidOperationException()
  {
    SortOption<SampleSort> option = null!;

    var exception = Assert.Throws<InvalidOperationException>(() => _validator.Validate(option));
    Assert.Equal("Cannot pass a null model to Validate/ValidateAsync. The root model must be non-null.", exception.Message);
  }

  private enum SampleSort
  {
    Alpha,
    Beta
  }
}

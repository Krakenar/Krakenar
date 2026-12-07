using FluentValidation;

namespace Krakenar.Core;

[Trait(Traits.Category, Categories.Unit)]
public class DescriptionTests
{
  [Fact(DisplayName = "It should trim the value and compare it.")]
  public void Given_PaddedValue_When_ctor_Then_Trimmed()
  {
    Description description = new("  A role.  ");
    Description same = Description.TryCreate("A role.")!;

    Assert.Equal("A role.", description.Value);
    Assert.Equal("A role.", description.ToString());
    Assert.Equal(description, same);
    Assert.Equal(description.GetHashCode(), same.GetHashCode());
    Assert.False(description.Equals(null));
  }

  [Fact(DisplayName = "It should accept a long value.")]
  public void Given_LongValue_When_ctor_Then_Created()
  {
    string value = new('a', 1000);

    Description description = new(value);

    Assert.Equal(value, description.Value);
  }

  [Theory(DisplayName = "TryCreate: it should return null when the value is missing.")]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_Empty_When_TryCreate_Then_Null(string? value)
  {
    Assert.Null(Description.TryCreate(value));
  }

  [Fact(DisplayName = "It should reject an empty value.")]
  public void Given_Empty_When_ctor_Then_ValidationException()
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => new Description("   "));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "NotEmptyValidator");
  }
}

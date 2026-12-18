using FluentValidation;

namespace Krakenar.Core.Fields;

[Trait(Traits.Category, Categories.Unit)]
public class PlaceholderTests
{
  [Fact(DisplayName = "It should trim the value and compare it.")]
  public void Given_PaddedValue_When_ctor_Then_Trimmed()
  {
    Placeholder placeholder = new("  Enter a title  ");
    Placeholder same = Placeholder.TryCreate("Enter a title")!;
    Placeholder other = new("Enter a body");

    Assert.Equal("Enter a title", placeholder.Value);
    Assert.Equal("Enter a title", placeholder.ToString());
    Assert.Equal(placeholder, same);
    Assert.Equal(placeholder.GetHashCode(), same.GetHashCode());
    Assert.NotEqual(placeholder, other);
    Assert.False(placeholder.Equals(placeholder.Value));
  }

  [Theory(DisplayName = "TryCreate: it should return null when the value is missing.")]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_Empty_When_TryCreate_Then_Null(string? value)
  {
    Assert.Null(Placeholder.TryCreate(value));
  }

  [Fact(DisplayName = "It should accept a value at the maximum length.")]
  public void Given_MaximumLength_When_ctor_Then_Created()
  {
    string value = new('a', Placeholder.MaximumLength);

    Placeholder placeholder = new(value);

    Assert.Equal(value, placeholder.Value);
  }

  [Fact(DisplayName = "It should reject a value longer than the maximum.")]
  public void Given_TooLong_When_ctor_Then_ValidationException()
  {
    string value = new('a', Placeholder.MaximumLength + 1);

    ValidationException exception = Assert.Throws<ValidationException>(() => new Placeholder(value));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "MaximumLengthValidator");
  }
}

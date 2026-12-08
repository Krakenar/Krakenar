using FluentValidation;

namespace Krakenar.Core;

[Trait(Traits.Category, Categories.Unit)]
public class DisplayNameTests
{
  [Fact(DisplayName = "It should trim the value and compare it.")]
  public void Given_PaddedValue_When_ctor_Then_Trimmed()
  {
    DisplayName name = new("  Editors  ");
    DisplayName same = DisplayName.TryCreate("Editors")!;
    DisplayName other = new("Guests");

    Assert.Equal("Editors", name.Value);
    Assert.Equal("Editors", name.ToString());
    Assert.Equal(name, same);
    Assert.Equal(name.GetHashCode(), same.GetHashCode());
    Assert.NotEqual(name, other);
    Assert.False(name.Equals(name.Value));
  }

  [Theory(DisplayName = "TryCreate: it should return null when the value is missing.")]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_Empty_When_TryCreate_Then_Null(string? value)
  {
    Assert.Null(DisplayName.TryCreate(value));
  }

  [Fact(DisplayName = "It should reject a value longer than the maximum.")]
  public void Given_TooLong_When_ctor_Then_ValidationException()
  {
    string value = new('a', DisplayName.MaximumLength + 1);

    ValidationException exception = Assert.Throws<ValidationException>(() => new DisplayName(value));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "MaximumLengthValidator");
  }
}

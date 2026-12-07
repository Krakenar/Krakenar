using FluentValidation;

namespace Krakenar.Core.Users;

[Trait(Traits.Category, Categories.Unit)]
public class PersonNameTests
{
  [Fact(DisplayName = "It should trim the value and compare it.")]
  public void Given_PaddedValue_When_ctor_Then_Trimmed()
  {
    PersonName name = new("  Ada  ");
    PersonName same = PersonName.TryCreate("Ada")!;

    Assert.Equal("Ada", name.Value);
    Assert.Equal("Ada", name.ToString());
    Assert.Equal(name, same);
    Assert.Equal(name.GetHashCode(), same.GetHashCode());
    Assert.False(name.Equals(null));
  }

  [Theory(DisplayName = "TryCreate: it should return null when the value is missing.")]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_Empty_When_TryCreate_Then_Null(string? value)
  {
    Assert.Null(PersonName.TryCreate(value));
  }

  [Fact(DisplayName = "It should reject a value longer than the maximum.")]
  public void Given_TooLong_When_ctor_Then_ValidationException()
  {
    string value = new('a', PersonName.MaximumLength + 1);

    ValidationException exception = Assert.Throws<ValidationException>(() => new PersonName(value));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "MaximumLengthValidator");
  }
}

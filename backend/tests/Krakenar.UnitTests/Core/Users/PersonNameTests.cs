using Bogus;

namespace Krakenar.Core.Users;

[Trait(Traits.Category, Categories.Unit)]
public class PersonNameTests
{
  private readonly Faker _faker = new();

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

    FluentValidation.ValidationException exception = Assert.Throws<FluentValidation.ValidationException>(() => new PersonName(value));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "MaximumLengthValidator");
  }

  [Fact(DisplayName = "BuildFullName: it should return null when the list is empty.")]
  public void Given_EmptyList_When_BuildFullName_Then_Null()
  {
    Assert.Null(PersonName.BuildFullName());
    Assert.Null(PersonName.BuildFullName(Array.Empty<string?>()));
  }

  [Fact(DisplayName = "BuildFullName: it should return null when the list only contains empty names.")]
  public void Given_EmptyNames_When_BuildFullName_Then_Null()
  {
    Assert.Null(PersonName.BuildFullName(null, "", "   "));
  }

  [Fact(DisplayName = "BuildFullName: it should join the non-empty name parts.")]
  public void Given_Names_When_BuildFullName_Then_Joined()
  {
    string firstName = _faker.Name.FirstName();
    string middleName = $"  {_faker.Name.FirstName()}  ";
    string lastName = _faker.Name.LastName();

    Assert.Equal($"{firstName} {middleName.Trim()} {lastName}", PersonName.BuildFullName(firstName, middleName, lastName));
  }

  [Fact(DisplayName = "BuildFullName: it should split multi-word parts and skip blanks.")]
  public void Given_MultiWordParts_When_BuildFullName_Then_Flattened()
  {
    Assert.Equal("Jean Du Pays Montreal", PersonName.BuildFullName(" Jean Du Pays ", null, "  Montreal  "));
  }
}

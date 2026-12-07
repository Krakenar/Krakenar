using FluentValidation;

namespace Krakenar.Core;

[Trait(Traits.Category, Categories.Unit)]
public class UniqueNameTests
{
  [Fact(DisplayName = "It should trim the value and expose its invariant upper form.")]
  public void Given_PaddedValue_When_ctor_Then_TrimmedAndNormalized()
  {
    UniqueName uniqueName = new(new FakeUniqueNameSettings(), "  Admin  ");

    Assert.Equal("Admin", uniqueName.Value);
    Assert.Equal("ADMIN", uniqueName.Normalized);
    Assert.Equal("ADMIN", UniqueName.Normalize("  admin  "));
    Assert.Equal("Admin", uniqueName.ToString());
  }

  [Fact(DisplayName = "It should compare the original casing.")]
  public void Given_DifferentCasing_When_Equals_Then_NotEqual()
  {
    UniqueName left = new(new FakeUniqueNameSettings(), "Admin");
    UniqueName right = new(new FakeUniqueNameSettings(), "admin");
    UniqueName same = new(new FakeUniqueNameSettings(), "  Admin  ");

    Assert.Equal(left, same);
    Assert.Equal(left.GetHashCode(), same.GetHashCode());
    Assert.NotEqual(left, right);
    Assert.False(left.Equals(left.Value));
    Assert.False(left.Equals(null));
  }

  [Fact(DisplayName = "It should accept a value that uses every allowed character, up to the maximum length.")]
  public void Given_AllowedCharacters_When_ctor_Then_Created()
  {
    string value = FakeUniqueNameSettings.DefaultAllowedCharacters;
    Assert.True(value.Length <= UniqueName.MaximumLength);

    UniqueName uniqueName = new(new FakeUniqueNameSettings(), value);

    Assert.Equal(value, uniqueName.Value);
  }

  [Fact(DisplayName = "It should reject a character outside the allow-list.")]
  public void Given_DisallowedCharacter_When_ctor_Then_ValidationException()
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => new UniqueName(new FakeUniqueNameSettings(), "admin user"));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "AllowedCharactersValidator");
  }

  [Theory(DisplayName = "It should reject an empty value.")]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_Empty_When_ctor_Then_ValidationException(string value)
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => new UniqueName(new FakeUniqueNameSettings(), value));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "It should reject a value longer than the maximum.")]
  public void Given_TooLong_When_ctor_Then_ValidationException()
  {
    string value = new('a', UniqueName.MaximumLength + 1);

    ValidationException exception = Assert.Throws<ValidationException>(() => new UniqueName(new FakeUniqueNameSettings(), value));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "MaximumLengthValidator");
  }

  [Fact(DisplayName = "It should upper-case with the invariant culture.")]
  public void Given_TurkishI_When_Normalize_Then_InvariantUpper()
  {
    Assert.Equal("I", UniqueName.Normalize("i"));
    Assert.Equal("\u0130", UniqueName.Normalize("\u0130"));
  }
}

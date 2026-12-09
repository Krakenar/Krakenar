using FluentValidation;

namespace Krakenar.Core.Realms;

[Trait(Traits.Category, Categories.Unit)]
public class SlugTests
{
  [Theory(DisplayName = "It should normalize a slug by trimming and lowercasing.")]
  [InlineData("  Acme-Corp  ", "acme-corp")]
  [InlineData("REALM", "realm")]
  [InlineData("a", "a")]
  public void Given_Value_When_ctor_Then_Normalized(string value, string expected)
  {
    Slug slug = new(value);

    Assert.Equal(expected, slug.Value);
    Assert.Equal(expected, slug.ToString());
  }

  [Fact(DisplayName = "It should accept a slug at the maximum length.")]
  public void Given_MaximumLength_When_ctor_Then_Slug()
  {
    string value = new string('a', Slug.MaximumLength);

    Slug slug = new(value);

    Assert.Equal(value, slug.Value);
  }

  [Fact(DisplayName = "It should reject a slug that is one character over the maximum length.")]
  public void Given_TooLong_When_ctor_Then_ValidationException()
  {
    string value = new string('a', Slug.MaximumLength + 1);

    var exception = Assert.Throws<ValidationException>(() => new Slug(value));

    Assert.Contains(exception.Errors, e => e.ErrorCode == "MaximumLengthValidator" && e.PropertyName == "Value");
  }

  [Theory(DisplayName = "It should reject an empty, blank or invalid slug.")]
  [InlineData("")]
  [InlineData("   ")]
  [InlineData("-acme")]
  [InlineData("acme-")]
  [InlineData("acme--corp")]
  [InlineData("acme_corp")]
  [InlineData("acme.corp")]
  public void Given_Invalid_When_ctor_Then_ValidationException(string value)
  {
    Assert.Throws<ValidationException>(() => new Slug(value));
  }

  [Fact(DisplayName = "Equals/GetHashCode: it should compare by normalized value.")]
  public void Given_SameNormalizedValue_When_Equals_Then_True()
  {
    Slug left = new("Acme");
    Slug right = new("  acme  ");

    Assert.True(left.Equals(right));
    Assert.Equal(left.GetHashCode(), right.GetHashCode());
    Assert.False(left.Equals(new Slug("other")));
    Assert.False(left.Equals(null));
  }

  [Fact(DisplayName = "Normalize: it should trim and lowercase without validating.")]
  public void Given_RawValue_When_Normalize_Then_TrimmedLowercase()
  {
    Assert.Equal("bad slug!", Slug.Normalize("  Bad Slug!  "));
  }
}

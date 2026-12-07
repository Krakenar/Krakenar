using Bogus;

namespace Krakenar.Core;

[Trait(Traits.Category, Categories.Unit)]
public class SlugHelperTests
{
  private readonly Faker _faker = new();

  [Fact(DisplayName = "Format: it should trim the value and make it lower-case.")]
  public void Given_Value_When_Format_Then_TrimmedAndLower()
  {
    string value = _faker.Commerce.ProductName().Trim();

    Assert.Equal(value.ToLowerInvariant(), SlugHelper.Format($"  {value.ToUpperInvariant()}  "));
    Assert.Equal(string.Empty, SlugHelper.Format("   "));
    Assert.Equal("already-lower", SlugHelper.Format("already-lower"));
  }

  [Fact(DisplayName = "Format: it should format an empty value and invariant casing.")]
  public void Given_EmptyOrUnicode_When_Format_Then_Formatted()
  {
    Assert.Equal(string.Empty, SlugHelper.Format(string.Empty));
    Assert.Equal("hello", SlugHelper.Format("\u00A0Hello\u00A0"));
    Assert.Equal("é", SlugHelper.Format("É"));
  }
}

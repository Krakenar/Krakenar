using Krakenar.Core.Realms;

namespace Krakenar.Core;

[Trait(Traits.Category, Categories.Unit)]
public class SlugHelperTests
{
  [Theory(DisplayName = "Normalize: it should trim and lowercase the slug.")]
  [InlineData("  Acme-Corp  ", "acme-corp")]
  [InlineData("HELLO", "hello")]
  [InlineData("   ", "")]
  public void Given_Value_When_Normalize_Then_Normalized(string value, string expected)
  {
    Assert.Equal(expected, Slug.Normalize(value));
  }
}

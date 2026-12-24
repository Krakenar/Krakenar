namespace Krakenar.Core.Contents;

[Trait(Traits.Category, Categories.Unit)]
public class ContentHelperTests
{
  [Theory(DisplayName = "IsInvariant: it should accept invariant regardless of case or surrounding whitespace.")]
  [InlineData("invariant")]
  [InlineData("Invariant")]
  [InlineData("INVARIANT")]
  [InlineData("  invariant  ")]
  public void Given_InvariantLanguage_When_IsInvariant_Then_True(string language)
  {
    Assert.True(ContentHelper.IsInvariant(language));
  }

  [Theory(DisplayName = "IsInvariant: it should reject a language that is not invariant.")]
  [InlineData("")]
  [InlineData("   ")]
  [InlineData("en")]
  [InlineData("invariants")]
  [InlineData("invariant-en")]
  public void Given_OtherLanguage_When_IsInvariant_Then_False(string language)
  {
    Assert.False(ContentHelper.IsInvariant(language));
  }
}

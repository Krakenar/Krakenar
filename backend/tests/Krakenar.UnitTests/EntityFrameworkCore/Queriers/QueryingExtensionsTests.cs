namespace Krakenar.EntityFrameworkCore.Queriers;

[Trait(Traits.Category, Categories.Unit)]
public class QueryingExtensionsTests
{
  [Theory(DisplayName = "ToLikePattern: it should wrap a term with wildcards by default.")]
  [InlineData("admin", "%admin%")]
  [InlineData("^admin", "admin%")]
  [InlineData("admin$", "%admin")]
  [InlineData("^admin$", "admin")]
  public void Given_Term_When_ToLikePattern_Then_AnchorsApplied(string term, string expected)
  {
    Assert.Equal(expected, QueryingExtensions.ToLikePattern(term));
  }

  [Theory(DisplayName = "ToLikePattern: it should convert search wildcards to SQL LIKE wildcards.")]
  [InlineData("a*b", "%a%b%")]
  [InlineData("a?b", "%a_b%")]
  [InlineData("^a*b$", "a%b")]
  public void Given_SearchWildcards_When_ToLikePattern_Then_SqlWildcardsReturned(string term, string expected)
  {
    Assert.Equal(expected, QueryingExtensions.ToLikePattern(term));
  }

  [Theory(DisplayName = "ToLikePattern: it should escape SQL LIKE metacharacters.")]
  [InlineData("100%", @"%100\%%")]
  [InlineData("like_under", @"%like\_under%")]
  [InlineData(@"a\b", @"%a\\b%")]
  [InlineData(@"\%_", @"%\\\%\_%")]
  public void Given_LikeMetacharacters_When_ToLikePattern_Then_Escaped(string term, string expected)
  {
    Assert.Equal(expected, QueryingExtensions.ToLikePattern(term));
  }

  [Fact(DisplayName = "ToLikePattern: it should keep an injection payload as a literal LIKE pattern.")]
  public void Given_InjectionPayload_When_ToLikePattern_Then_LiteralPatternReturned()
  {
    Assert.Equal("%' OR 1=1 --%", QueryingExtensions.ToLikePattern("' OR 1=1 --"));
  }
}

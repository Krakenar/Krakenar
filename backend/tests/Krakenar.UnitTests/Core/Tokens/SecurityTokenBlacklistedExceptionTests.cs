namespace Krakenar.Core.Tokens;

[Trait(Traits.Category, Categories.Unit)]
public class SecurityTokenBlacklistedExceptionTests
{
  [Fact(DisplayName = "ctor: it should set the message and normalize blacklisted IDs in Data.")]
  public void Given_BlacklistedIds_When_ctor_Then_NormalizedInData()
  {
    string[] ids = [" token-2 ", "", "   ", "token-1", "token-2"];

    SecurityTokenBlacklistedException exception = new(ids);

    Assert.Equal("The security token is blacklisted.", exception.Message);
    IEnumerable<string> blacklistedIds = Assert.IsAssignableFrom<IEnumerable<string>>(exception.Data["BlacklistedIds"]);
    Assert.Equal(["token-1", "token-2"], blacklistedIds);
  }
}

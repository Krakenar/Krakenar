namespace Krakenar.Core.Tokens;

[Trait(Traits.Category, Categories.Unit)]
public class SecurityTokenBlacklistedExceptionTests
{
  [Fact(DisplayName = "ctor: it should store blacklisted IDs and include them in the message.")]
  public void Given_BlacklistedIds_When_ctor_Then_StoredInDataAndMessage()
  {
    string[] ids = ["token-1", "token-2"];

    SecurityTokenBlacklistedException exception = new(ids);

    Assert.Equal(ids, exception.BlacklistedIds);
    Assert.Contains("The security token is blacklisted.", exception.Message);
    Assert.Contains(" - token-1", exception.Message);
    Assert.Contains(" - token-2", exception.Message);
  }
}

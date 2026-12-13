namespace Krakenar;

[Trait(Traits.Category, Categories.Unit)]
public class FakePasswordTests
{
  [Fact(DisplayName = "Encode/IsMatch: it should return the encoded value and match configured plaintexts.")]
  public void Given_EncodedAndMatches_When_Used_Then_Behavior()
  {
    FakePassword password = new("encoded-value", "plain", "other");

    Assert.Equal("encoded-value", password.Encode());
    Assert.True(password.IsMatch("plain"));
    Assert.True(password.IsMatch("other"));
    Assert.False(password.IsMatch("missing"));
  }
}
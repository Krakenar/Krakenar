namespace Krakenar.Core.ApiKeys;

[Trait(Traits.Category, Categories.Unit)]
public class XApiKeyTests
{
  [Fact(DisplayName = "Encode/Decode: it should round-trip an XApiKey.")]
  public void Given_ValidXApiKey_When_ToStringAndDecode_Then_RoundTrips()
  {
    Guid id = Guid.NewGuid();
    string secret = Convert.ToBase64String(Enumerable.Repeat((byte)7, XApiKey.SecretLength).ToArray());
    XApiKey xApiKey = new(id, secret);

    string encoded = xApiKey.ToString();
    XApiKey decoded = XApiKey.Decode(encoded);

    Assert.StartsWith("KK.", encoded);
    Assert.Equal(xApiKey, decoded);
    Assert.Equal(xApiKey.GetHashCode(), decoded.GetHashCode());
    Assert.Equal(id, decoded.ApiKeyId);
    Assert.Equal(secret, decoded.Secret);
  }

  [Theory(DisplayName = "Constructor: it should reject secrets whose byte length is not SecretLength.")]
  [InlineData(XApiKey.SecretLength - 1)]
  [InlineData(XApiKey.SecretLength + 1)]
  [InlineData(0)]
  public void Given_InvalidSecretLength_When_Constructed_Then_ArgumentException(int length)
  {
    string secret = Convert.ToBase64String(new byte[length]);

    var exception = Assert.Throws<ArgumentException>(() => new XApiKey(Guid.NewGuid(), secret));
    Assert.Equal("secret", exception.ParamName);
  }

  [Theory(DisplayName = "Decode: it should reject invalid formats or prefixes.")]
  [InlineData("")]
  [InlineData("invalid")]
  [InlineData("RT.abc.def")]
  [InlineData("KK.onlytwo")]
  [InlineData("KK.a.b.c")]
  public void Given_InvalidValue_When_Decode_Then_ArgumentException(string value)
  {
    Assert.Throws<ArgumentException>(() => XApiKey.Decode(value));
  }

  [Fact(DisplayName = "HasPrefix: it should accept a three-part value that starts with KK.")]
  public void Given_ApiKeyShape_When_HasPrefix_Then_True()
  {
    string secret = Convert.ToBase64String(Enumerable.Repeat((byte)7, XApiKey.SecretLength).ToArray());
    string encoded = new XApiKey(Guid.NewGuid(), secret).ToString();

    Assert.True(XApiKey.HasPrefix(encoded));
    Assert.True(XApiKey.HasPrefix("KK.not-a-guid.not-a-secret"));
  }

  [Theory(DisplayName = "HasPrefix: it should reject values that are not a three-part KK key.")]
  [InlineData("")]
  [InlineData("KK")]
  [InlineData("KK.onlytwo")]
  [InlineData("KK.a.b.c")]
  [InlineData("kk.abc.def")]
  [InlineData("RT.abc.def")]
  [InlineData("Bearer KK.abc.def")]
  public void Given_OtherValue_When_HasPrefix_Then_False(string value)
  {
    Assert.False(XApiKey.HasPrefix(value));
  }
}

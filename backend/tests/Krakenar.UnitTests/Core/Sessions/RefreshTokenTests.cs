using Bogus;
using Logitar;

namespace Krakenar.Core.Sessions;

[Trait(Traits.Category, Categories.Unit)]
public class RefreshTokenTests
{
  private readonly Faker _faker = new();

  [Fact(DisplayName = "It should construct a refresh token from a session id and a Base64 secret.")]
  public void Given_ValidSecret_When_ctor_Then_Created()
  {
    Guid sessionId = _faker.Random.Guid();
    string secret = Secret();

    RefreshToken token = new(sessionId, secret);

    Assert.Equal(sessionId, token.SessionId);
    Assert.Equal(secret, token.Secret);
  }

  [Fact(DisplayName = "It should reject a secret whose decoded length is not 32 bytes.")]
  public void Given_WrongSecretLength_When_ctor_Then_ArgumentException()
  {
    string secret = Convert.ToBase64String(new byte[RefreshToken.SecretLength - 1]);

    ArgumentException exception = Assert.Throws<ArgumentException>(() => new RefreshToken(_faker.Random.Guid(), secret));

    Assert.Equal("secret", exception.ParamName);
    Assert.Contains(RefreshToken.SecretLength.ToString("D", CultureInfo.InvariantCulture), exception.Message);
  }

  [Fact(DisplayName = "It should reject an empty Base64 secret.")]
  public void Given_EmptySecret_When_ctor_Then_ArgumentException()
  {
    Assert.ThrowsAny<Exception>(() => new RefreshToken(_faker.Random.Guid(), string.Empty));
  }

  [Fact(DisplayName = "ToString/Decode: it should round-trip a refresh token.")]
  public void Given_Token_When_ToStringAndDecode_Then_Equal()
  {
    RefreshToken token = new(_faker.Random.Guid(), Secret());

    RefreshToken decoded = RefreshToken.Decode(token.ToString());

    Assert.Equal(token, decoded);
    Assert.Equal(token.GetHashCode(), decoded.GetHashCode());
    Assert.Equal(token.SessionId, decoded.SessionId);
    Assert.Equal(token.Secret, decoded.Secret);
  }

  [Theory(DisplayName = "Decode: it should reject values that are not refresh tokens.")]
  [InlineData("")]
  [InlineData("Bearer abc")]
  [InlineData("XT.abc.def")]
  [InlineData("RT.one.two.three.four")]
  public void Given_InvalidValue_When_Decode_Then_ArgumentException(string value)
  {
    ArgumentException exception = Assert.Throws<ArgumentException>(() => RefreshToken.Decode(value));

    Assert.Equal("value", exception.ParamName);
    Assert.Contains("refresh token", exception.Message, StringComparison.OrdinalIgnoreCase);
  }

  [Fact(DisplayName = "Decode: it should reject a structurally valid token with an invalid session id payload.")]
  public void Given_InvalidSessionIdPayload_When_Decode_Then_ArgumentException()
  {
    Assert.ThrowsAny<ArgumentException>(() => RefreshToken.Decode("RT.only.two"));
  }

  [Fact(DisplayName = "Decode: it should reject a refresh token whose secret length is wrong.")]
  public void Given_WrongSecretInValue_When_Decode_Then_ArgumentException()
  {
    Guid sessionId = _faker.Random.Guid();
    string secret = Convert.ToBase64String(new byte[8]);
    string value = string.Join(
      '.',
      "RT",
      Convert.ToBase64String(sessionId.ToByteArray()).ToUriSafeBase64(),
      secret.ToUriSafeBase64());

    Assert.Throws<ArgumentException>(() => RefreshToken.Decode(value));
  }

  [Fact(DisplayName = "Equals: it should compare the session id and the secret.")]
  public void Given_Tokens_When_Equals_Then_ComparedBySessionAndSecret()
  {
    Guid sessionId = _faker.Random.Guid();
    string secret = Secret();
    RefreshToken left = new(sessionId, secret);
    RefreshToken right = new(sessionId, secret);
    RefreshToken other = new(_faker.Random.Guid(), secret);

    Assert.Equal(left, right);
    Assert.NotEqual(left, other);
    Assert.False(left.Equals(null));
    Assert.False(left.Equals(secret));
  }

  private static string Secret() => Convert.ToBase64String(Enumerable.Repeat((byte)7, RefreshToken.SecretLength).ToArray());
}

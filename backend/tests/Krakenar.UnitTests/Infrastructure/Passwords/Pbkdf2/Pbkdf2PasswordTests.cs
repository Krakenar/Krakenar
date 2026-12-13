using System.Security.Cryptography;
using Krakenar.Core.Passwords;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;

namespace Krakenar.Infrastructure.Passwords.Pbkdf2;

[Trait(Traits.Category, Categories.Unit)]
public class Pbkdf2PasswordTests
{
  private const KeyDerivationPrf Algorithm = KeyDerivationPrf.HMACSHA256;
  private const int Iterations = 10_000;
  private const int SaltLength = 16;
  private const int HashLength = 32;

  [Fact(DisplayName = "Encode: it should produce PBKDF2:algorithm:iterations:salt:hash with Base64 payloads.")]
  public void Given_Password_When_Encode_Then_FiveColonSeparatedParts()
  {
    Pbkdf2Password password = new("correct horse battery staple", Algorithm, Iterations, SaltLength, HashLength);

    string encoded = password.Encode();
    string[] parts = encoded.Split(Password.Separator);

    Assert.Equal(5, parts.Length);
    Assert.Equal("PBKDF2", parts[0]);
    Assert.Equal(nameof(KeyDerivationPrf.HMACSHA256), parts[1]);
    Assert.Equal(Iterations.ToString(), parts[2]);
    Assert.Equal(SaltLength, Convert.FromBase64String(parts[3]).Length);
    Assert.Equal(HashLength, Convert.FromBase64String(parts[4]).Length);
  }

  [Fact(DisplayName = "Hash: it should match KeyDerivation.Pbkdf2 for the stored salt, algorithm, iterations, and length.")]
  public void Given_Password_When_Hashed_Then_IndependentPbkdf2Matches()
  {
    const string plaintext = "S3cret!";
    Pbkdf2Password password = new(plaintext, Algorithm, Iterations, SaltLength, HashLength);

    string[] parts = password.Encode().Split(Password.Separator);
    byte[] salt = Convert.FromBase64String(parts[3]);
    byte[] storedHash = Convert.FromBase64String(parts[4]);
    byte[] expected = DerivePbkdf2Sha256(plaintext, salt, Iterations, HashLength);

    Assert.Equal(expected, storedHash);
    Assert.True(password.IsMatch(plaintext));
  }

  [Fact(DisplayName = "IsMatch: it should reject a different password.")]
  public void Given_WrongPassword_When_IsMatch_Then_False()
  {
    Pbkdf2Password password = new("correct", Algorithm, Iterations, SaltLength, HashLength);

    Assert.False(password.IsMatch("Correct"));
    Assert.False(password.IsMatch("correct "));
    Assert.False(password.IsMatch(string.Empty));
  }

  [Fact(DisplayName = "Hash: two hashes of the same password should use different salts.")]
  public void Given_SamePassword_When_HashedTwice_Then_DifferentSaltsAndHashes()
  {
    const string plaintext = "same-password";
    Pbkdf2Password first = new(plaintext, Algorithm, Iterations, SaltLength, HashLength);
    Pbkdf2Password second = new(plaintext, Algorithm, Iterations, SaltLength, HashLength);

    Assert.NotEqual(first.Encode(), second.Encode());
    Assert.True(first.IsMatch(plaintext));
    Assert.True(second.IsMatch(plaintext));
    Assert.False(first.Equals(second));
  }

  [Fact(DisplayName = "Decode: it should round-trip Encode and still verify the original password.")]
  public void Given_EncodedPassword_When_Decode_Then_IsMatch()
  {
    const string plaintext = "round-trip";
    Pbkdf2Password original = new(plaintext, Algorithm, Iterations, SaltLength, HashLength);

    Pbkdf2Password decoded = Pbkdf2Password.Decode(original.Encode());

    Assert.True(decoded.IsMatch(plaintext));
    Assert.False(decoded.IsMatch("other"));
    Assert.Equal(original.Encode(), decoded.Encode());
    Assert.True(original.Equals(decoded));
    Assert.Equal(original.GetHashCode(), decoded.GetHashCode());
  }

  [Fact(DisplayName = "Hash: it should default hash length to salt length when hashLength is omitted.")]
  public void Given_NullHashLength_When_Hashed_Then_HashLengthEqualsSaltLength()
  {
    Pbkdf2Password password = new("pwd", Algorithm, Iterations, saltLength: 24);

    string[] parts = password.Encode().Split(Password.Separator);
    Assert.Equal(24, Convert.FromBase64String(parts[3]).Length);
    Assert.Equal(24, Convert.FromBase64String(parts[4]).Length);
    Assert.True(password.IsMatch("pwd"));
  }

  [Fact(DisplayName = "Hash: it should hash unicode passwords with the same KeyDerivation result.")]
  public void Given_UnicodePassword_When_Hashed_Then_IndependentPbkdf2Matches()
  {
    const string plaintext = "pässwörd — 密码 🔐";
    Pbkdf2Password password = new(plaintext, Algorithm, Iterations, SaltLength, HashLength);

    string[] parts = password.Encode().Split(Password.Separator);
    byte[] salt = Convert.FromBase64String(parts[3]);
    byte[] expected = DerivePbkdf2Sha256(plaintext, salt, Iterations, HashLength);

    Assert.Equal(expected, Convert.FromBase64String(parts[4]));
    Assert.True(password.IsMatch(plaintext));
  }

  [Theory(DisplayName = "Decode: it should throw ArgumentException when the encoded value is not a 5-part PBKDF2 string.")]
  [InlineData("")]
  [InlineData("PBKDF2")]
  [InlineData("PBKDF2:HMACSHA256:1000:c2FsdA==")]
  [InlineData("PBKDF2:HMACSHA256:1000:c2FsdA==:aGFzaA==:extra")]
  [InlineData("BCRYPT:HMACSHA256:1000:c2FsdA==:aGFzaA==")]
  public void Given_InvalidEncodedValue_When_Decode_Then_ArgumentException(string encoded)
  {
    ArgumentException exception = Assert.Throws<ArgumentException>(() => Pbkdf2Password.Decode(encoded));

    Assert.Equal("password", exception.ParamName);
    Assert.Contains("PBKDF2", exception.Message);
  }

  [Fact(DisplayName = "Decode: it should throw FormatException when salt or hash is not Base64.")]
  public void Given_InvalidBase64_When_Decode_Then_FormatException()
  {
    Assert.Throws<FormatException>(() => Pbkdf2Password.Decode("PBKDF2:HMACSHA256:1000:not-base64!:YQ=="));
  }

  [Fact(DisplayName = "Decode: it should throw when the algorithm name is not a KeyDerivationPrf.")]
  public void Given_UnknownAlgorithm_When_Decode_Then_ArgumentException()
  {
    Assert.Throws<ArgumentException>(() => Pbkdf2Password.Decode("PBKDF2:MD5:1000:YQ==:YQ=="));
  }

  [Fact(DisplayName = "Strategy: Hash then Decode through Pbkdf2Strategy should verify the plaintext.")]
  public void Given_Strategy_When_HashAndDecode_Then_IsMatch()
  {
    Pbkdf2Settings settings = new()
    {
      Algorithm = Algorithm,
      Iterations = Iterations,
      SaltLength = SaltLength,
      HashLength = HashLength
    };
    Pbkdf2Strategy strategy = new(Microsoft.Extensions.Options.Options.Create(settings));

    Assert.Equal("PBKDF2", strategy.Key);

    Password hashed = strategy.Hash("strategy-secret");
    Password decoded = strategy.Decode(hashed.Encode());

    Assert.True(hashed.IsMatch("strategy-secret"));
    Assert.True(decoded.IsMatch("strategy-secret"));
    Assert.False(decoded.IsMatch("wrong"));
  }

  private static byte[] DerivePbkdf2Sha256(string password, byte[] salt, int iterations, int length)
    => Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, length);
}

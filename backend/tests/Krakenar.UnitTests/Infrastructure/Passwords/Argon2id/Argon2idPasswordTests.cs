using Krakenar.Core.Passwords;
using Microsoft.Extensions.Options;

namespace Krakenar.Infrastructure.Passwords.Argon2id;

[Trait(Traits.Category, Categories.Unit)]
public class Argon2idPasswordTests
{
  private const int MemorySize = 32;
  private const int Iterations = 1;
  private const int DegreeOfParallelism = 1;
  private const int SaltLength = 16;
  private const int HashLength = 16;

  [Fact(DisplayName = "Encode: it should produce Argon2id:19:m:t:p:salt:hash with Base64 payloads.")]
  public void Given_Password_When_Encode_Then_SevenColonSeparatedParts()
  {
    Argon2idPassword password = Create("correct horse battery staple");

    string encoded = password.Encode();
    string[] parts = encoded.Split(Password.Separator);

    Assert.Equal(7, parts.Length);
    Assert.Equal("Argon2id", parts[0]);
    Assert.Equal("19", parts[1]);
    Assert.Equal(MemorySize.ToString(CultureInfo.InvariantCulture), parts[2]);
    Assert.Equal(Iterations.ToString(CultureInfo.InvariantCulture), parts[3]);
    Assert.Equal(DegreeOfParallelism.ToString(CultureInfo.InvariantCulture), parts[4]);
    Assert.Equal(SaltLength, Convert.FromBase64String(parts[5]).Length);
    Assert.Equal(HashLength, Convert.FromBase64String(parts[6]).Length);
  }

  [Fact(DisplayName = "Hash: it should match an independent Argon2id derivation for the stored parameters.")]
  public void Given_Password_When_Hashed_Then_IndependentArgon2idMatches()
  {
    const string plaintext = "S3cret!";
    Argon2idPassword password = Create(plaintext);

    string[] parts = password.Encode().Split(Password.Separator);
    byte[] salt = Convert.FromBase64String(parts[5]);
    byte[] storedHash = Convert.FromBase64String(parts[6]);
    byte[] expected = DeriveArgon2id(plaintext, salt, MemorySize, Iterations, DegreeOfParallelism, HashLength);

    Assert.Equal(expected, storedHash);
    Assert.True(password.IsMatch(plaintext));
  }

  [Fact(DisplayName = "IsMatch: it should reject a different password.")]
  public void Given_WrongPassword_When_IsMatch_Then_False()
  {
    Argon2idPassword password = Create("correct");

    Assert.False(password.IsMatch("Correct"));
    Assert.False(password.IsMatch("correct "));
    Assert.Throws<ArgumentException>(() => password.IsMatch(string.Empty));
  }

  [Fact(DisplayName = "Hash: two hashes of the same password should use different salts.")]
  public void Given_SamePassword_When_HashedTwice_Then_DifferentSaltsAndHashes()
  {
    const string plaintext = "same-password";
    Argon2idPassword first = Create(plaintext);
    Argon2idPassword second = Create(plaintext);

    Assert.NotEqual(first.Encode(), second.Encode());
    Assert.True(first.IsMatch(plaintext));
    Assert.True(second.IsMatch(plaintext));
    Assert.False(first.Equals(second));
  }

  [Fact(DisplayName = "Decode: it should round-trip Encode and still verify the original password.")]
  public void Given_EncodedPassword_When_Decode_Then_IsMatch()
  {
    const string plaintext = "round-trip";
    Argon2idPassword original = Create(plaintext);

    Argon2idPassword decoded = Argon2idPassword.Decode(original.Encode());

    Assert.True(decoded.IsMatch(plaintext));
    Assert.False(decoded.IsMatch("other"));
    Assert.Equal(original.Encode(), decoded.Encode());
    Assert.True(original.Equals(decoded));
    Assert.Equal(original.GetHashCode(), decoded.GetHashCode());
  }

  [Fact(DisplayName = "Hash: it should default hash length to salt length when hashLength is omitted.")]
  public void Given_NullHashLength_When_Hashed_Then_HashLengthEqualsSaltLength()
  {
    Argon2idPassword password = new("pwd", MemorySize, Iterations, DegreeOfParallelism, saltLength: 24);

    string[] parts = password.Encode().Split(Password.Separator);
    Assert.Equal(24, Convert.FromBase64String(parts[5]).Length);
    Assert.Equal(24, Convert.FromBase64String(parts[6]).Length);
    Assert.True(password.IsMatch("pwd"));
  }

  [Fact(DisplayName = "Hash: it should hash unicode passwords as UTF-8 Argon2id.")]
  public void Given_UnicodePassword_When_Hashed_Then_IndependentArgon2idMatches()
  {
    const string plaintext = "pässwörd — 密码 🔐";
    Argon2idPassword password = Create(plaintext);

    string[] parts = password.Encode().Split(Password.Separator);
    byte[] salt = Convert.FromBase64String(parts[5]);
    byte[] expected = DeriveArgon2id(plaintext, salt, MemorySize, Iterations, DegreeOfParallelism, HashLength);

    Assert.Equal(expected, Convert.FromBase64String(parts[6]));
    Assert.True(password.IsMatch(plaintext));
  }

  [Theory(DisplayName = "Decode: it should throw ArgumentException when the encoded value is not a 7-part Argon2id v19 string.")]
  [InlineData("")]
  [InlineData("Argon2id")]
  [InlineData("Argon2id:19:32:1:1:c2FsdHNhbHRzYWx0c2FsdA==")]
  [InlineData("Argon2id:19:32:1:1:c2FsdHNhbHRzYWx0c2FsdA==:aGFzaGhhc2hoYXNoaGFzaA==:extra")]
  [InlineData("Argon2i:19:32:1:1:c2FsdHNhbHRzYWx0c2FsdA==:aGFzaGhhc2hoYXNoaGFzaA==")]
  [InlineData("Argon2id:16:32:1:1:c2FsdHNhbHRzYWx0c2FsdA==:aGFzaGhhc2hoYXNoaGFzaA==")]
  public void Given_InvalidEncodedValue_When_Decode_Then_ArgumentException(string encoded)
  {
    ArgumentException exception = Assert.Throws<ArgumentException>(() => Argon2idPassword.Decode(encoded));

    Assert.Equal("password", exception.ParamName);
    Assert.Contains("Argon2id", exception.Message);
  }

  [Fact(DisplayName = "Decode: it should throw FormatException when salt or hash is not Base64.")]
  public void Given_InvalidBase64_When_Decode_Then_FormatException()
  {
    Assert.Throws<FormatException>(() => Argon2idPassword.Decode("Argon2id:19:32:1:1:not-base64!:YQ=="));
  }

  [Fact(DisplayName = "ctor: it should throw ArgumentOutOfRangeException when memory is below 8 KiB per lane.")]
  public void Given_MemoryTooSmall_When_Constructed_Then_ArgumentOutOfRangeException()
  {
    Assert.Throws<ArgumentOutOfRangeException>(
      () => new Argon2idPassword("pwd", memorySize: 7, iterations: 1, degreeOfParallelism: 1, saltLength: 16, hashLength: 16));
  }

  [Fact(DisplayName = "ctor: it should throw ArgumentOutOfRangeException when parallelism is zero.")]
  public void Given_ZeroParallelism_When_Constructed_Then_ArgumentOutOfRangeException()
  {
    Assert.Throws<ArgumentOutOfRangeException>(
      () => new Argon2idPassword("pwd", MemorySize, Iterations, degreeOfParallelism: 0, SaltLength, HashLength));
  }

  [Fact(DisplayName = "Strategy: Hash then Decode through Argon2idStrategy should verify the plaintext.")]
  public void Given_Strategy_When_HashAndDecode_Then_IsMatch()
  {
    Argon2idSettings settings = new()
    {
      MemorySize = MemorySize,
      Iterations = Iterations,
      DegreeOfParallelism = DegreeOfParallelism,
      SaltLength = SaltLength,
      HashLength = HashLength
    };
    Argon2idStrategy strategy = new(Options.Create(settings));

    Assert.Equal("Argon2id", strategy.Key);

    Password hashed = strategy.Hash("strategy-secret");
    Password decoded = strategy.Decode(hashed.Encode());

    Assert.True(hashed.IsMatch("strategy-secret"));
    Assert.True(decoded.IsMatch("strategy-secret"));
    Assert.False(decoded.IsMatch("wrong"));
  }

  private static Argon2idPassword Create(string password)
    => new(password, MemorySize, Iterations, DegreeOfParallelism, SaltLength, HashLength);

  private static byte[] DeriveArgon2id(string password, byte[] salt, int memorySize, int iterations, int parallelism, int length)
  {
    using Konscious.Security.Cryptography.Argon2id argon2 = new(System.Text.Encoding.UTF8.GetBytes(password))
    {
      Salt = salt,
      MemorySize = memorySize,
      Iterations = iterations,
      DegreeOfParallelism = parallelism
    };
    return argon2.GetBytes(length);
  }
}

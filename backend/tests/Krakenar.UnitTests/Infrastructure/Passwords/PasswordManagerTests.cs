using FluentValidation;
using Krakenar.Core;
using Krakenar.Core.Passwords;
using Krakenar.Core.Settings;
using Krakenar.Infrastructure.Passwords;
using Moq;

namespace Krakenar.Infrastructure.Passwords;

[Trait(Traits.Category, Categories.Unit)]
public class PasswordManagerTests
{
  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly StubPasswordStrategy _strategy = new();
  private readonly PasswordManager _manager;

  public PasswordManagerTests()
  {
    _applicationContext.SetupGet(x => x.PasswordSettings).Returns(RelaxedSettings());
    _manager = new PasswordManager(_applicationContext.Object, [_strategy]);
  }

  [Fact(DisplayName = "Hash: it should use the configured hashing strategy.")]
  public void Given_Plaintext_When_Hash_Then_StrategyUsed()
  {
    Password password = _manager.Hash("secret");

    Assert.Equal($"PBKDF2{Password.Separator}secret", password.Encode());
    Assert.True(password.IsMatch("secret"));
    Assert.False(password.IsMatch("other"));
  }

  [Fact(DisplayName = "Verify: it should decode the hash and compare the plaintext.")]
  public void Given_PasswordHash_When_Verify_Then_MatchEvaluated()
  {
    Password hashed = _manager.Hash("token");

    Assert.True(_manager.Verify("token", hashed.Encode()));
    Assert.False(_manager.Verify("wrong", hashed.Encode()));
  }

  [Fact(DisplayName = "Decode: it should resolve the strategy from the key prefix.")]
  public void Given_EncodedPassword_When_Decode_Then_StrategyDecodeUsed()
  {
    Password decoded = _manager.Decode("PBKDF2:my-secret");

    Assert.Equal("PBKDF2:my-secret", decoded.Encode());
    Assert.True(decoded.IsMatch("my-secret"));
  }

  [Fact(DisplayName = "Validate: it should throw ValidationException when policy is not met.")]
  public void Given_WeakPassword_When_Validate_Then_ValidationException()
  {
    _applicationContext.SetupGet(x => x.PasswordSettings).Returns(new PasswordSettings());

    ValidationException exception = Assert.Throws<ValidationException>(() => _manager.Validate("short"));

    Assert.Contains(exception.Errors, e => e.ErrorCode == "PasswordTooShort");
  }

  [Fact(DisplayName = "ValidateAndHash: it should validate then hash.")]
  public void Given_ValidPassword_When_ValidateAndHash_Then_Hashed()
  {
    _applicationContext.SetupGet(x => x.PasswordSettings).Returns(RelaxedSettings());
    const string plaintext = "valid1";

    Password password = _manager.ValidateAndHash(plaintext);

    Assert.True(password.IsMatch(plaintext));
  }

  [Fact(DisplayName = "Generate: it should return a random password and its hash.")]
  public void Given_Length_When_Generate_Then_PasswordAndHash()
  {
    Password password = _manager.Generate(12, out string generated);

    Assert.Equal(12, generated.Length);
    Assert.True(password.IsMatch(generated));
  }

  [Fact(DisplayName = "Generate: it should restrict characters when a character set is provided.")]
  public void Given_CharacterSet_When_Generate_Then_OnlyAllowedCharacters()
  {
    const string characters = "01";

    Password password = _manager.Generate(characters, 16, out string generated);

    Assert.Equal(16, generated.Length);
    Assert.All(generated, c => Assert.Contains(c, characters));
    Assert.True(password.IsMatch(generated));
  }

  [Fact(DisplayName = "GetStrategy: it should throw PasswordStrategyNotSupportedException for an unknown key.")]
  public void Given_UnknownStrategy_When_Hash_Then_PasswordStrategyNotSupportedException()
  {
    _applicationContext.SetupGet(x => x.PasswordSettings).Returns(new PasswordSettings(8, 8, true, true, true, true, "Unknown"));

    PasswordStrategyNotSupportedException exception = Assert.Throws<PasswordStrategyNotSupportedException>(() => _manager.Hash("secret"));

    Assert.Equal("Unknown", exception.Data["AttemptedStrategy"]);
  }

  private static PasswordSettings RelaxedSettings()
    => new(requiredLength: 4, requiredUniqueChars: 2, requireNonAlphanumeric: false, requireLowercase: false, requireUppercase: false, requireDigit: false, hashingStrategy: "PBKDF2");
}
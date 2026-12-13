using FluentValidation.Results;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;

namespace Krakenar.Infrastructure.Passwords.Pbkdf2;

[Trait(Traits.Category, Categories.Unit)]
public class Pbkdf2SettingsTests
{
  private readonly Pbkdf2Settings.Validator _validator = new();

  [Fact(DisplayName = "Validate: it should succeed for the default settings.")]
  public void Given_Defaults_When_Validate_Then_Valid()
  {
    ValidationResult result = _validator.Validate(new Pbkdf2Settings());

    Assert.True(result.IsValid);
    Assert.Equal("Passwords:Pbkdf2", Pbkdf2Settings.SectionKey);
    Assert.Equal(KeyDerivationPrf.HMACSHA256, new Pbkdf2Settings().Algorithm);
    Assert.Equal(600000, new Pbkdf2Settings().Iterations);
    Assert.Equal(32, new Pbkdf2Settings().SaltLength);
  }

  [Fact(DisplayName = "Validate: it should fail when Algorithm is not a defined KeyDerivationPrf.")]
  public void Given_UndefinedAlgorithm_When_Validate_Then_Invalid()
  {
    Pbkdf2Settings settings = new() { Algorithm = (KeyDerivationPrf)999 };

    ValidationResult result = _validator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(Pbkdf2Settings.Algorithm) && e.ErrorCode == "EnumValidator");
  }

  [Theory(DisplayName = "Validate: it should fail when Iterations is outside 1..10000000.")]
  [InlineData(0)]
  [InlineData(10000001)]
  public void Given_IterationsOutOfRange_When_Validate_Then_Invalid(int iterations)
  {
    Pbkdf2Settings settings = new() { Iterations = iterations };

    ValidationResult result = _validator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(Pbkdf2Settings.Iterations) && e.ErrorCode == "InclusiveBetweenValidator");
  }

  [Theory(DisplayName = "Validate: it should fail when SaltLength is outside 16..128.")]
  [InlineData(15)]
  [InlineData(129)]
  public void Given_SaltLengthOutOfRange_When_Validate_Then_Invalid(int saltLength)
  {
    Pbkdf2Settings settings = new() { SaltLength = saltLength };

    ValidationResult result = _validator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(Pbkdf2Settings.SaltLength) && e.ErrorCode == "InclusiveBetweenValidator");
  }

  [Theory(DisplayName = "Validate: it should fail when HashLength is outside 16..128.")]
  [InlineData(15)]
  [InlineData(129)]
  public void Given_HashLengthOutOfRange_When_Validate_Then_Invalid(int hashLength)
  {
    Pbkdf2Settings settings = new() { HashLength = hashLength };

    ValidationResult result = _validator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(Pbkdf2Settings.HashLength) && e.ErrorCode == "InclusiveBetweenValidator");
  }

  [Fact(DisplayName = "Validate: it should succeed when HashLength is null.")]
  public void Given_NullHashLength_When_Validate_Then_Valid()
  {
    Pbkdf2Settings settings = new() { HashLength = null };

    Assert.True(_validator.Validate(settings).IsValid);
  }
}

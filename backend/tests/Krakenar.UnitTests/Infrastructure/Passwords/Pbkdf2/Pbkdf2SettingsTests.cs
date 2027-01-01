using FluentValidation;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using Microsoft.Extensions.Configuration;

namespace Krakenar.Infrastructure.Passwords.Pbkdf2;

[Trait(Traits.Category, Categories.Unit)]
public class Pbkdf2SettingsTests
{
  [Fact(DisplayName = "Initialize: it should succeed for the default settings.")]
  public void Given_Defaults_When_Initialize_Then_Valid()
  {
    Pbkdf2Settings settings = Pbkdf2Settings.Initialize();

    Assert.Equal(KeyDerivationPrf.HMACSHA256, settings.Algorithm);
    Assert.Equal(600000, settings.Iterations);
    Assert.Equal(32, settings.SaltLength);
  }

  [Fact(DisplayName = "Initialize: it should bind settings from the Passwords:Pbkdf2 section.")]
  public void Given_Configuration_When_Initialize_Then_SectionBound()
  {
    IConfiguration configuration = CreateConfiguration(
      ("Passwords:Pbkdf2:Algorithm", nameof(KeyDerivationPrf.HMACSHA512)),
      ("Passwords:Pbkdf2:Iterations", "1000"),
      ("Passwords:Pbkdf2:SaltLength", "16"),
      ("Passwords:Pbkdf2:HashLength", "16"));

    Pbkdf2Settings settings = Pbkdf2Settings.Initialize(configuration);

    Assert.Equal(KeyDerivationPrf.HMACSHA512, settings.Algorithm);
    Assert.Equal(1000, settings.Iterations);
    Assert.Equal(16, settings.SaltLength);
    Assert.Equal(16, settings.HashLength);
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException when Algorithm is not a defined KeyDerivationPrf.")]
  public void Given_UndefinedAlgorithm_When_Initialize_Then_Invalid()
  {
    IConfiguration configuration = CreateConfiguration(("Passwords:Pbkdf2:Algorithm", "999"));

    ValidationException exception = Assert.Throws<ValidationException>(() => Pbkdf2Settings.Initialize(configuration));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(Pbkdf2Settings.Algorithm) && e.ErrorCode == "EnumValidator");
  }

  [Theory(DisplayName = "Initialize: it should throw ValidationException when Iterations is outside 1..10000000.")]
  [InlineData(0)]
  [InlineData(10000001)]
  public void Given_IterationsOutOfRange_When_Initialize_Then_Invalid(int iterations)
  {
    IConfiguration configuration = CreateConfiguration(("Passwords:Pbkdf2:Iterations", iterations.ToString("D", CultureInfo.InvariantCulture)));

    ValidationException exception = Assert.Throws<ValidationException>(() => Pbkdf2Settings.Initialize(configuration));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(Pbkdf2Settings.Iterations) && e.ErrorCode == "InclusiveBetweenValidator");
  }

  [Theory(DisplayName = "Initialize: it should throw ValidationException when SaltLength is outside 16..128.")]
  [InlineData(15)]
  [InlineData(129)]
  public void Given_SaltLengthOutOfRange_When_Initialize_Then_Invalid(int saltLength)
  {
    IConfiguration configuration = CreateConfiguration(("Passwords:Pbkdf2:SaltLength", saltLength.ToString("D", CultureInfo.InvariantCulture)));

    ValidationException exception = Assert.Throws<ValidationException>(() => Pbkdf2Settings.Initialize(configuration));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(Pbkdf2Settings.SaltLength) && e.ErrorCode == "InclusiveBetweenValidator");
  }

  [Theory(DisplayName = "Initialize: it should throw ValidationException when HashLength is outside 16..128.")]
  [InlineData(15)]
  [InlineData(129)]
  public void Given_HashLengthOutOfRange_When_Initialize_Then_Invalid(int hashLength)
  {
    IConfiguration configuration = CreateConfiguration(("Passwords:Pbkdf2:HashLength", hashLength.ToString("D", CultureInfo.InvariantCulture)));

    ValidationException exception = Assert.Throws<ValidationException>(() => Pbkdf2Settings.Initialize(configuration));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(Pbkdf2Settings.HashLength) && e.ErrorCode == "InclusiveBetweenValidator");
  }

  [Fact(DisplayName = "Initialize: it should succeed when HashLength is null.")]
  public void Given_NullHashLength_When_Initialize_Then_Valid()
  {
    Pbkdf2Settings settings = Pbkdf2Settings.Initialize();

    Assert.Null(settings.HashLength);
  }

  private static IConfiguration CreateConfiguration(params (string Key, string? Value)[] values)
    => new ConfigurationBuilder().AddInMemoryCollection(values.ToDictionary(x => x.Key, x => x.Value)).Build();
}

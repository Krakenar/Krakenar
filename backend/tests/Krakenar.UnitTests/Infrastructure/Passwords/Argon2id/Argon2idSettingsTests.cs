using FluentValidation;
using Microsoft.Extensions.Configuration;

namespace Krakenar.Infrastructure.Passwords.Argon2id;

[Trait(Traits.Category, Categories.Unit)]
public class Argon2idSettingsTests
{
  [Fact(DisplayName = "Initialize: it should succeed for the default settings.")]
  public void Given_Defaults_When_Initialize_Then_Valid()
  {
    Argon2idSettings settings = Argon2idSettings.Initialize();

    Assert.Equal(65536, settings.MemorySize);
    Assert.Equal(3, settings.Iterations);
    Assert.Equal(4, settings.DegreeOfParallelism);
    Assert.Equal(32, settings.SaltLength);
  }

  [Fact(DisplayName = "Initialize: it should bind settings from the Passwords:Argon2id section.")]
  public void Given_Configuration_When_Initialize_Then_SectionBound()
  {
    IConfiguration configuration = CreateConfiguration(
      ("Passwords:Argon2id:MemorySize", "32"),
      ("Passwords:Argon2id:Iterations", "5"),
      ("Passwords:Argon2id:DegreeOfParallelism", "1"),
      ("Passwords:Argon2id:SaltLength", "16"),
      ("Passwords:Argon2id:HashLength", "16"));

    Argon2idSettings settings = Argon2idSettings.Initialize(configuration);

    Assert.Equal(32, settings.MemorySize);
    Assert.Equal(5, settings.Iterations);
    Assert.Equal(1, settings.DegreeOfParallelism);
    Assert.Equal(16, settings.SaltLength);
    Assert.Equal(16, settings.HashLength);
  }

  [Theory(DisplayName = "Initialize: it should throw ValidationException when DegreeOfParallelism is outside 1..16.")]
  [InlineData(0)]
  [InlineData(17)]
  public void Given_ParallelismOutOfRange_When_Initialize_Then_Invalid(int parallelism)
  {
    IConfiguration configuration = CreateConfiguration(("Passwords:Argon2id:DegreeOfParallelism", parallelism.ToString("D", CultureInfo.InvariantCulture)));

    ValidationException exception = Assert.Throws<ValidationException>(() => Argon2idSettings.Initialize(configuration));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(Argon2idSettings.DegreeOfParallelism) && e.ErrorCode == "InclusiveBetweenValidator");
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException when MemorySize is below 8 KiB per degree of parallelism.")]
  public void Given_MemoryBelowEightTimesParallelism_When_Initialize_Then_MemorySizeValidator()
  {
    IConfiguration configuration = CreateConfiguration(
      ("Passwords:Argon2id:DegreeOfParallelism", "4"),
      ("Passwords:Argon2id:MemorySize", "24"));

    ValidationException exception = Assert.Throws<ValidationException>(() => Argon2idSettings.Initialize(configuration));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(Argon2idSettings.MemorySize) && e.ErrorCode == "MemorySizeValidator");
  }

  [Theory(DisplayName = "Initialize: it should throw ValidationException when Iterations is outside 1..20.")]
  [InlineData(0)]
  [InlineData(21)]
  public void Given_IterationsOutOfRange_When_Initialize_Then_Invalid(int iterations)
  {
    IConfiguration configuration = CreateConfiguration(("Passwords:Argon2id:Iterations", iterations.ToString("D", CultureInfo.InvariantCulture)));

    ValidationException exception = Assert.Throws<ValidationException>(() => Argon2idSettings.Initialize(configuration));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(Argon2idSettings.Iterations) && e.ErrorCode == "InclusiveBetweenValidator");
  }

  [Theory(DisplayName = "Initialize: it should throw ValidationException when SaltLength is outside 16..128.")]
  [InlineData(15)]
  [InlineData(129)]
  public void Given_SaltLengthOutOfRange_When_Initialize_Then_Invalid(int saltLength)
  {
    IConfiguration configuration = CreateConfiguration(("Passwords:Argon2id:SaltLength", saltLength.ToString("D", CultureInfo.InvariantCulture)));

    ValidationException exception = Assert.Throws<ValidationException>(() => Argon2idSettings.Initialize(configuration));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(Argon2idSettings.SaltLength) && e.ErrorCode == "InclusiveBetweenValidator");
  }

  [Theory(DisplayName = "Initialize: it should throw ValidationException when HashLength is outside 16..128.")]
  [InlineData(15)]
  [InlineData(129)]
  public void Given_HashLengthOutOfRange_When_Initialize_Then_Invalid(int hashLength)
  {
    IConfiguration configuration = CreateConfiguration(("Passwords:Argon2id:HashLength", hashLength.ToString("D", CultureInfo.InvariantCulture)));

    ValidationException exception = Assert.Throws<ValidationException>(() => Argon2idSettings.Initialize(configuration));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(Argon2idSettings.HashLength) && e.ErrorCode == "InclusiveBetweenValidator");
  }

  [Fact(DisplayName = "Initialize: it should succeed when HashLength is null.")]
  public void Given_NullHashLength_When_Initialize_Then_Valid()
  {
    Argon2idSettings settings = Argon2idSettings.Initialize();

    Assert.Null(settings.HashLength);
  }

  private static IConfiguration CreateConfiguration(params (string Key, string? Value)[] values)
    => new ConfigurationBuilder().AddInMemoryCollection(values.ToDictionary(x => x.Key, x => x.Value)).Build();
}

using FluentValidation.Results;

namespace Krakenar.Infrastructure.Passwords.Argon2id;

[Trait(Traits.Category, Categories.Unit)]
public class Argon2idSettingsTests
{
  private readonly Argon2idSettings.Validator _validator = new();

  [Fact(DisplayName = "Validate: it should succeed for the default settings.")]
  public void Given_Defaults_When_Validate_Then_Valid()
  {
    Argon2idSettings settings = new();

    ValidationResult result = _validator.Validate(settings);

    Assert.True(result.IsValid);
    Assert.Equal("Passwords:Argon2id", Argon2idSettings.SectionKey);
    Assert.Equal(65536, settings.MemorySize);
    Assert.Equal(3, settings.Iterations);
    Assert.Equal(4, settings.DegreeOfParallelism);
    Assert.Equal(32, settings.SaltLength);
  }

  [Theory(DisplayName = "Validate: it should fail when DegreeOfParallelism is outside 1..16.")]
  [InlineData(0)]
  [InlineData(17)]
  public void Given_ParallelismOutOfRange_When_Validate_Then_Invalid(int parallelism)
  {
    Argon2idSettings settings = new() { DegreeOfParallelism = parallelism };

    ValidationResult result = _validator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(Argon2idSettings.DegreeOfParallelism) && e.ErrorCode == "InclusiveBetweenValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when MemorySize is below 8 KiB per degree of parallelism.")]
  public void Given_MemoryBelowEightTimesParallelism_When_Validate_Then_MemorySizeValidator()
  {
    Argon2idSettings settings = new()
    {
      DegreeOfParallelism = 4,
      MemorySize = 24
    };

    ValidationResult result = _validator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(Argon2idSettings.MemorySize) && e.ErrorCode == "MemorySizeValidator");
  }

  [Theory(DisplayName = "Validate: it should fail when Iterations is outside 1..20.")]
  [InlineData(0)]
  [InlineData(21)]
  public void Given_IterationsOutOfRange_When_Validate_Then_Invalid(int iterations)
  {
    Argon2idSettings settings = new() { Iterations = iterations };

    ValidationResult result = _validator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(Argon2idSettings.Iterations) && e.ErrorCode == "InclusiveBetweenValidator");
  }

  [Theory(DisplayName = "Validate: it should fail when SaltLength is outside 16..128.")]
  [InlineData(15)]
  [InlineData(129)]
  public void Given_SaltLengthOutOfRange_When_Validate_Then_Invalid(int saltLength)
  {
    Argon2idSettings settings = new() { SaltLength = saltLength };

    ValidationResult result = _validator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(Argon2idSettings.SaltLength) && e.ErrorCode == "InclusiveBetweenValidator");
  }

  [Theory(DisplayName = "Validate: it should fail when HashLength is outside 16..128.")]
  [InlineData(15)]
  [InlineData(129)]
  public void Given_HashLengthOutOfRange_When_Validate_Then_Invalid(int hashLength)
  {
    Argon2idSettings settings = new() { HashLength = hashLength };

    ValidationResult result = _validator.Validate(settings);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(Argon2idSettings.HashLength) && e.ErrorCode == "InclusiveBetweenValidator");
  }

  [Fact(DisplayName = "Validate: it should succeed when HashLength is null.")]
  public void Given_NullHashLength_When_Validate_Then_Valid()
  {
    Argon2idSettings settings = new() { HashLength = null };

    Assert.True(_validator.Validate(settings).IsValid);
  }
}

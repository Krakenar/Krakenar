using FluentValidation;
using FluentValidation.Results;

namespace Krakenar.Infrastructure.Encryption;

[Trait(Traits.Category, Categories.Unit)]
public class EncryptionSettingsTests
{
  private readonly EncryptionSettings.Validator _validator = new();

  [Fact(DisplayName = "Validate: it should succeed for a Base64-encoded 256-bit key.")]
  public void Given_Valid256BitKey_When_Validate_Then_Success()
  {
    EncryptionSettings settings = new()
    {
      Key = Convert.ToBase64String(new byte[EncryptionSettings.KeySize])
    };

    ValidationResult result = _validator.Validate(settings);

    Assert.True(result.IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when the key is empty.")]
  public void Given_EmptyKey_When_Validate_Then_NotEmptyValidator()
  {
    EncryptionSettings settings = new() { Key = string.Empty };

    ValidationResult result = _validator.Validate(settings);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(EncryptionSettings.Key) && e.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when the key is not Base64.")]
  public void Given_InvalidBase64_When_Validate_Then_EncryptionKeyValidator()
  {
    EncryptionSettings settings = new() { Key = "not-base64!!!" };

    ValidationResult result = _validator.Validate(settings);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(EncryptionSettings.Key) && e.ErrorCode == "EncryptionKeyValidator");
  }

  [Theory(DisplayName = "Validate: it should fail when the decoded key length is not 32 bytes.")]
  [InlineData(31)]
  [InlineData(33)]
  [InlineData(16)]
  public void Given_WrongKeyLength_When_Validate_Then_EncryptionKeyValidator(int byteLength)
  {
    EncryptionSettings settings = new()
    {
      Key = Convert.ToBase64String(new byte[byteLength])
    };

    ValidationResult result = _validator.Validate(settings);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(EncryptionSettings.Key) && e.ErrorCode == "EncryptionKeyValidator");
  }

  [Fact(DisplayName = "Validate: it should fail for whitespace-only key.")]
  public void Given_WhitespaceKey_When_Validate_Then_NotEmptyValidator()
  {
    EncryptionSettings settings = new() { Key = "   " };

    ValidationResult result = _validator.Validate(settings);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(EncryptionSettings.Key) && e.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "SectionKey: it should equal Encryption.")]
  public void Given_SectionKey_When_Read_Then_Encryption()
  {
    Assert.Equal("Encryption", EncryptionSettings.SectionKey);
  }
}

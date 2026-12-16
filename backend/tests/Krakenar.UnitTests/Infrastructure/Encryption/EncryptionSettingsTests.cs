using FluentValidation;
using Microsoft.Extensions.Configuration;

namespace Krakenar.Infrastructure.Encryption;

[Trait(Traits.Category, Categories.Unit)]
public class EncryptionSettingsTests
{
  [Fact(DisplayName = "Initialize: it should bind a Base64-encoded 256-bit key from the Encryption section.")]
  public void Given_Valid256BitKey_When_Initialize_Then_KeyBound()
  {
    string key = Convert.ToBase64String(new byte[EncryptionSettings.KeySize]);
    IConfiguration configuration = CreateConfiguration(("Encryption:Key", key));

    EncryptionSettings settings = Initialize(configuration);

    Assert.Equal(key, settings.Key);
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException when the key is empty.")]
  public void Given_EmptyKey_When_Initialize_Then_NotEmptyValidator()
  {
    IConfiguration configuration = CreateConfiguration(("Encryption:Key", string.Empty));

    ValidationException exception = Assert.Throws<ValidationException>(() => Initialize(configuration));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(EncryptionSettings.Key) && e.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException when the key is not Base64.")]
  public void Given_InvalidBase64_When_Initialize_Then_EncryptionKeyValidator()
  {
    IConfiguration configuration = CreateConfiguration(("Encryption:Key", "not-base64!!!"));

    ValidationException exception = Assert.Throws<ValidationException>(() => Initialize(configuration));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(EncryptionSettings.Key) && e.ErrorCode == "EncryptionKeyValidator");
  }

  [Theory(DisplayName = "Initialize: it should throw ValidationException when the decoded key length is not 32 bytes.")]
  [InlineData(31)]
  [InlineData(33)]
  [InlineData(16)]
  public void Given_WrongKeyLength_When_Initialize_Then_EncryptionKeyValidator(int byteLength)
  {
    IConfiguration configuration = CreateConfiguration(("Encryption:Key", Convert.ToBase64String(new byte[byteLength])));

    ValidationException exception = Assert.Throws<ValidationException>(() => Initialize(configuration));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(EncryptionSettings.Key) && e.ErrorCode == "EncryptionKeyValidator");
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException for a whitespace-only key.")]
  public void Given_WhitespaceKey_When_Initialize_Then_NotEmptyValidator()
  {
    IConfiguration configuration = CreateConfiguration(("Encryption:Key", "   "));

    ValidationException exception = Assert.Throws<ValidationException>(() => Initialize(configuration));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(EncryptionSettings.Key) && e.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "Initialize: it should throw ValidationException when no configuration is provided.")]
  public void Given_NoConfiguration_When_Initialize_Then_ValidationException()
  {
    Assert.Throws<ValidationException>(() => Initialize());
  }

  [Fact(DisplayName = "Initialize: it should prefer ENCRYPTION_KEY over the Encryption section.")]
  public void Given_EncryptionKeyEnvironmentVariable_When_Initialize_Then_EnvironmentKeyUsed()
  {
    string configurationKey = Convert.ToBase64String(new byte[EncryptionSettings.KeySize]);
    string environmentKey = Convert.ToBase64String(Enumerable.Repeat((byte)1, EncryptionSettings.KeySize).ToArray());
    IConfiguration configuration = CreateConfiguration(("Encryption:Key", configurationKey));

    EncryptionSettings settings = Initialize(configuration, environmentKey);

    Assert.Equal(environmentKey, settings.Key);
  }

  private static EncryptionSettings Initialize(IConfiguration? configuration = null, string? encryptionKey = null)
  {
    string? previous = Environment.GetEnvironmentVariable("ENCRYPTION_KEY");
    try
    {
      Environment.SetEnvironmentVariable("ENCRYPTION_KEY", encryptionKey);
      return EncryptionSettings.Initialize(configuration);
    }
    finally
    {
      Environment.SetEnvironmentVariable("ENCRYPTION_KEY", previous);
    }
  }

  private static IConfiguration CreateConfiguration(params (string Key, string? Value)[] values)
    => new ConfigurationBuilder().AddInMemoryCollection(values.ToDictionary(x => x.Key, x => x.Value)).Build();
}

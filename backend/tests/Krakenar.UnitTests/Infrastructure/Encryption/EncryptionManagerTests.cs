using Microsoft.Extensions.Options;

namespace Krakenar.Infrastructure.Encryption;

[Trait(Traits.Category, Categories.Unit)]
public class EncryptionManagerTests
{
  private readonly EncryptionManager _manager;
  private readonly string _key;

  public EncryptionManagerTests()
  {
    _key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(EncryptionSettings.KeySize));
    _manager = CreateManager(_key);
  }

  [Fact(DisplayName = "Encrypt/Decrypt: it should round-trip plaintext.")]
  public void Given_Plaintext_When_EncryptThenDecrypt_Then_OriginalReturned()
  {
    string plaintext = "Secret message — café 🔐";

    string encrypted = _manager.Encrypt(plaintext);
    string decrypted = _manager.Decrypt(encrypted);

    Assert.Equal(plaintext, decrypted);
    Assert.NotEqual(plaintext, encrypted);
  }

  [Fact(DisplayName = "Encrypt: it should produce different ciphertext for the same plaintext (random nonce).")]
  public void Given_SamePlaintext_When_EncryptTwice_Then_DifferentCiphertexts()
  {
    string plaintext = "same";

    string first = _manager.Encrypt(plaintext);
    string second = _manager.Encrypt(plaintext);

    Assert.NotEqual(first, second);
    Assert.Equal(plaintext, _manager.Decrypt(first));
    Assert.Equal(plaintext, _manager.Decrypt(second));
  }

  [Fact(DisplayName = "Encrypt/Decrypt: it should round-trip an empty string.")]
  public void Given_EmptyString_When_EncryptThenDecrypt_Then_EmptyReturned()
  {
    string encrypted = _manager.Encrypt(string.Empty);

    Assert.Equal(string.Empty, _manager.Decrypt(encrypted));
  }

  [Fact(DisplayName = "Decrypt: it should throw FormatException when the value is not Base64.")]
  public void Given_InvalidBase64_When_Decrypt_Then_FormatException()
  {
    Assert.Throws<FormatException>(() => _manager.Decrypt("not-base64!!!"));
  }

  [Fact(DisplayName = "Decrypt: it should throw CryptographicException when the payload is too short.")]
  public void Given_TooShortPayload_When_Decrypt_Then_CryptographicException()
  {
    string tooShort = Convert.ToBase64String(new byte[12 + 16 - 1]);

    CryptographicException exception = Assert.Throws<CryptographicException>(() => _manager.Decrypt(tooShort));

    Assert.Contains("invalid", exception.Message, StringComparison.OrdinalIgnoreCase);
  }

  [Fact(DisplayName = "Decrypt: it should throw CryptographicException when the ciphertext is tampered.")]
  public void Given_TamperedCiphertext_When_Decrypt_Then_CryptographicException()
  {
    byte[] bytes = Convert.FromBase64String(_manager.Encrypt("hello"));
    bytes[^1] ^= 0xFF;

    Assert.ThrowsAny<CryptographicException>(() => _manager.Decrypt(Convert.ToBase64String(bytes)));
  }

  [Fact(DisplayName = "Decrypt: it should throw CryptographicException when another key was used to encrypt.")]
  public void Given_DifferentKey_When_Decrypt_Then_CryptographicException()
  {
    string encrypted = _manager.Encrypt("hello");
    EncryptionManager other = CreateManager(Convert.ToBase64String(RandomNumberGenerator.GetBytes(EncryptionSettings.KeySize)));

    Assert.ThrowsAny<CryptographicException>(() => other.Decrypt(encrypted));
  }

  [Fact(DisplayName = "Encrypt: it should throw FormatException when the configured key is not Base64.")]
  public void Given_InvalidKey_When_Encrypt_Then_FormatException()
  {
    EncryptionManager manager = CreateManager("not-a-base64-key");

    Assert.Throws<FormatException>(() => manager.Encrypt("hello"));
  }

  private static EncryptionManager CreateManager(string key)
    => new(Options.Create(new EncryptionSettings { Key = key }));
}

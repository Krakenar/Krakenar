using Krakenar.Core.Encryption;
using Microsoft.Extensions.Options;

namespace Krakenar.Infrastructure.Encryption;

public class EncryptionManager : IEncryptionManager
{
  private const int NonceSize = 12;
  private const int TagSize = 16;

  protected EncryptionSettings Settings { get; }

  public EncryptionManager(IOptions<EncryptionSettings> settings)
  {
    Settings = settings.Value;
  }

  public virtual string Decrypt(string encrypted)
  {
    byte[] bytes = Convert.FromBase64String(encrypted);
    if (bytes.Length < NonceSize + TagSize)
    {
      throw new CryptographicException("The encrypted data is invalid.");
    }

    ReadOnlySpan<byte> nonce = bytes.AsSpan(0, NonceSize);
    ReadOnlySpan<byte> tag = bytes.AsSpan(NonceSize, TagSize);
    ReadOnlySpan<byte> ciphertext = bytes.AsSpan(NonceSize + TagSize);

    byte[] plaintext = new byte[ciphertext.Length];

    using AesGcm aes = new(GetEncryptionKey(), TagSize);
    aes.Decrypt(nonce, ciphertext, tag, plaintext);

    return Encoding.UTF8.GetString(plaintext);
  }

  public virtual string Encrypt(string decrypted)
  {
    byte[] plaintext = Encoding.UTF8.GetBytes(decrypted);
    byte[] nonce = RandomNumberGenerator.GetBytes(NonceSize);
    byte[] tag = new byte[TagSize];
    byte[] ciphertext = new byte[plaintext.Length];

    using AesGcm aes = new(GetEncryptionKey(), TagSize);
    aes.Encrypt(nonce, plaintext, ciphertext, tag);

    return Convert.ToBase64String(nonce.Concat(tag).Concat(ciphertext).ToArray());
  }

  protected virtual byte[] GetEncryptionKey() => Convert.FromBase64String(Settings.Key);
}

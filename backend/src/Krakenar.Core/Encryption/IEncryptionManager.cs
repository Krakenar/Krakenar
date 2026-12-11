namespace Krakenar.Core.Encryption;

public interface IEncryptionManager
{
  string Decrypt(string encrypted);
  string Encrypt(string decrypted);
}

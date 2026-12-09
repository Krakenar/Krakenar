using Krakenar.Core.Encryption;

namespace Krakenar.Core.Tokens;

public interface ISecretManager
{
  EncryptedString Generate();
}

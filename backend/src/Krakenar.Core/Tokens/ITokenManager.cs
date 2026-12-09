namespace Krakenar.Core.Tokens;

public interface ITokenManager
{
  SigningKey GenerateKey();
}

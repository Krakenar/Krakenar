using Krakenar.Core.Passwords;

namespace Krakenar.Infrastructure.Passwords;

public interface IPasswordStrategy
{
  Password Decode(string password);
  Password Hash(string password);
}

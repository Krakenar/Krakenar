using Krakenar.Core.Passwords;

namespace Krakenar.Infrastructure.Passwords;

public interface IPasswordStrategy
{
  string Key { get; } // TODO(fpion): use keyed services!

  Password Decode(string password);
  Password Hash(string password);
}

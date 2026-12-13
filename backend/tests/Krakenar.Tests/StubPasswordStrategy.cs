using Krakenar.Core.Passwords;
using Krakenar.Infrastructure.Passwords;

namespace Krakenar;

/// <summary>Test double for <see cref="IPasswordStrategy"/> used by Infrastructure password tests.</summary>
public sealed class StubPasswordStrategy : IPasswordStrategy
{
  public string Key { get; }

  public StubPasswordStrategy(string key = "PBKDF2")
  {
    Key = key;
  }

  public Password Decode(string password)
  {
    int index = password.IndexOf(Password.Separator);
    string plaintext = index < 0 ? password : password[(index + 1)..];
    return new FakePassword(password, plaintext);
  }

  public Password Hash(string password) => new FakePassword($"{Key}{Password.Separator}{password}", password);
}